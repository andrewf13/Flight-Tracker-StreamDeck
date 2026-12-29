using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Microsoft.FlightSimulator.SimConnect;

// A pretend simulator with the same managed surface the plugin uses. It runs at 30 frames a second,
// handles events and answers data requests on frame boundaries, and moves the readings the way a
// cruising aircraft does: always a little, usually by less than a key can show.

public enum SIMCONNECT_TEXT_TYPE { PRINT_BLACK }
[Flags] public enum SIMCONNECT_EVENT_FLAG { DEFAULT, GROUPID_IS_PRIORITY = 16 }
public enum SIMCONNECT_DATATYPE { INVALID, INT32, INT64, FLOAT32, FLOAT64 }
public enum SIMCONNECT_SIMOBJECT_TYPE { USER }
public enum SIMCONNECT_DATA_SET_FLAG { DEFAULT }
public enum SIMCONNECT_EXCEPTION { NONE, ERROR, SIZE_MISMATCH, UNRECOGNIZED_ID, UNOPENED, VERSION_MISMATCH, TOO_MANY_GROUPS, NAME_UNRECOGNIZED }

public class SIMCONNECT_RECV { }
public class SIMCONNECT_RECV_OPEN : SIMCONNECT_RECV { }
public class SIMCONNECT_RECV_EXCEPTION : SIMCONNECT_RECV { public uint dwException, dwSendID; }
public class SIMCONNECT_RECV_SYSTEM_STATE : SIMCONNECT_RECV { public uint dwRequestID; public string szString = ""; }
public class SIMCONNECT_RECV_SIMOBJECT_DATA_BYTYPE : SIMCONNECT_RECV { public uint dwRequestID, dwDefineCount; public object[] dwData = []; }

public class SimConnect : IDisposable
{
    public const uint SIMCONNECT_OBJECT_ID_USER = 0, SIMCONNECT_UNUSED = uint.MaxValue;
    public static readonly BlockingCollection<int> Posted = new();
    public static int Requests;
    [DllImport("SimConnect.dll")] private static extern uint Fake_Sent();

    public delegate void RecvOpenEventHandler(SimConnect sender, SIMCONNECT_RECV_OPEN data);
    public delegate void RecvQuitEventHandler(SimConnect sender, SIMCONNECT_RECV data);
    public delegate void RecvExceptionEventHandler(SimConnect sender, SIMCONNECT_RECV_EXCEPTION data);
    public delegate void RecvSystemStateEventHandler(SimConnect sender, SIMCONNECT_RECV_SYSTEM_STATE data);
    public delegate void RecvSimobjectDataBytypeEventHandler(SimConnect sender, SIMCONNECT_RECV_SIMOBJECT_DATA_BYTYPE data);
    public event RecvOpenEventHandler? OnRecvOpen;
    public event RecvQuitEventHandler? OnRecvQuit;
    public event RecvExceptionEventHandler? OnRecvException;
    public event RecvSystemStateEventHandler? OnRecvSystemState;
    public event RecvSimobjectDataBytypeEventHandler? OnRecvSimobjectDataBytype;

#pragma warning disable CS0414
    private readonly IntPtr hSimConnect = 1;
#pragma warning restore
    private readonly uint message;
    private readonly ConcurrentQueue<Action> toSim = new(), toClient = new();
    private readonly Dictionary<uint, List<(string name, SIMCONNECT_DATATYPE type)>> definitions = new();
    private readonly Dictionary<uint, Func<byte[], object>> readers = new();
    private readonly Dictionary<uint, string> events = new();
    private readonly Dictionary<string, double> state = new() { ["LIGHT NAV"] = 1, ["LIGHT STROBE"] = 1, ["ELECTRICAL MASTER BATTERY"] = 1, ["GENERAL ENG GENERATOR SWITCH:1"] = 1, ["FUEL TANK SELECTOR:1"] = 2, ["AUTOPILOT MASTER"] = 1 };
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private volatile bool open = true;

    public SimConnect(string name, IntPtr hWnd, uint userEvent, WaitHandle? handle, uint config)
    {
        message = userEvent;
        Send(() => OnRecvOpen?.Invoke(this, new()));
        new Thread(() =>
        {
            for (var frame = 0L; open; frame++)
            {
                var due = (frame + 1) * 1000 / 30 - clock.ElapsedMilliseconds;
                if (due > 0) Thread.Sleep((int)due);
                for (var n = toSim.Count; n > 0 && toSim.TryDequeue(out var work); n--) work();
            }
        }) { IsBackground = true }.Start();
    }

    private void Send(Action deliver) { toClient.Enqueue(deliver); Posted.Add((int)message); }

    public void ReceiveMessage() { while (toClient.TryDequeue(out var deliver)) deliver(); }

    public void MapClientEventToSimEvent(Enum id, string name) { Fake_Sent(); toSim.Enqueue(() => events[Convert.ToUInt32(id)] = name); }

    public void TransmitClientEvent(uint target, Enum id, uint data, Enum group, SIMCONNECT_EVENT_FLAG flags) => toSim.Enqueue(() =>
    {
        if (!events.TryGetValue(Convert.ToUInt32(id), out var name)) return;
        var variable = name switch
        {
            "LANDING_LIGHTS_TOGGLE" => "LIGHT LANDING", "TOGGLE_TAXI_LIGHTS" => "LIGHT TAXI", "TOGGLE_CABIN_LIGHTS" => "LIGHT CABIN",
            "PANEL_LIGHTS_TOGGLE" => "LIGHT PANEL", "TOGGLE_WING_LIGHTS" => "LIGHT WING", "AP_PANEL_HEADING_HOLD" => "AUTOPILOT HEADING LOCK", _ => name
        };
        state[variable] = state.GetValueOrDefault(variable) == 0 ? 1 : 0;
    });

    public void AddToDataDefinition(Enum id, string name, string unit, SIMCONNECT_DATATYPE type, float epsilon, uint datum)
    {
        var packet = Fake_Sent();
        toSim.Enqueue(() => Define(id, name, type, packet));
    }

    private void Define(Enum id, string name, SIMCONNECT_DATATYPE type, uint packet)
    {
        if (name.StartsWith("NO SUCH"))
        {
            Send(() => OnRecvException?.Invoke(this, new() { dwException = (uint)SIMCONNECT_EXCEPTION.NAME_UNRECOGNIZED, dwSendID = packet }));
            return;
        }
        var key = Convert.ToUInt32(id);
        if (!definitions.TryGetValue(key, out var list)) definitions[key] = list = [];
        list.Add((name, type));
    }

    public void ClearDataDefinition(Enum id) => toSim.Enqueue(() => definitions.Remove(Convert.ToUInt32(id)));

    public void RegisterDataDefineStruct<T>(Enum id) where T : struct => toSim.Enqueue(() => readers[Convert.ToUInt32(id)] = bytes => Unsafe.ReadUnaligned<T>(ref bytes[0]));

    public void RequestDataOnSimObjectType(Enum request, Enum definition, uint radius, SIMCONNECT_SIMOBJECT_TYPE type)
    {
        Interlocked.Increment(ref Requests);
        toSim.Enqueue(() =>
        {
            var key = Convert.ToUInt32(definition);
            if (!definitions.TryGetValue(key, out var list)) return;
            var bytes = new byte[2048];
            var at = 0;
            foreach (var (name, kind) in list)
            {
                var value = Read(name);
                if (kind == SIMCONNECT_DATATYPE.INT32) { BitConverter.TryWriteBytes(bytes.AsSpan(at), (int)value); at += 4; }
                else { BitConverter.TryWriteBytes(bytes.AsSpan(at), value); at += 8; }
            }
            var data = new SIMCONNECT_RECV_SIMOBJECT_DATA_BYTYPE { dwRequestID = Convert.ToUInt32(request), dwDefineCount = (uint)list.Count, dwData = [readers[key](bytes)] };
            Send(() => OnRecvSimobjectDataBytype?.Invoke(this, data));
        });
    }

    public void SetDataOnSimObject(Enum definition, uint target, SIMCONNECT_DATA_SET_FLAG flags, object data)
    {
        var bytes = ToBytes(data);
        toSim.Enqueue(() => state[definitions[Convert.ToUInt32(definition)][0].name] = BitConverter.ToDouble(bytes));
    }

    private static byte[] ToBytes(object data)
    {
        var bytes = new byte[Marshal.SizeOf(data)];
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try { Marshal.StructureToPtr(data, pin.AddrOfPinnedObject(), false); } finally { pin.Free(); }
        return bytes;
    }

    private double Read(string name)
    {
        if (state.TryGetValue(name, out var fixedValue)) return fixedValue;
        var t = clock.Elapsed.TotalSeconds;
        double Drift(double middle, double swing, double period) => middle + swing * Math.Sin(t * 2 * Math.PI / period) + swing * 0.02 * Math.Sin(t * 9);
        return name switch
        {
            "PLANE BANK DEGREES" => Drift(0, 2, 11), "PLANE PITCH DEGREES" => Drift(-2, 0.6, 7),
            "AIRSPEED INDICATED" => Drift(228, 1.5, 13), "INDICATED ALTITUDE" => Drift(6500, 8, 17), "VERTICAL SPEED" => Drift(0, 40, 8),
            "PLANE HEADING DEGREES MAGNETIC" or "PLANE HEADING DEGREES TRUE" => Drift(275, 1.2, 12),
            "AMBIENT WIND DIRECTION" => Drift(230, 1, 30), "AMBIENT WIND VELOCITY" => Drift(14, 0.6, 21),
            "ZULU TIME" => 75600 + t, "SIMULATION RATE" => 1,
            "TURB ENG MAX TORQUE PERCENT:1" => Drift(88, 0.4, 6), "TURB ENG ITT:1" => Drift(742, 2, 9), "TURB ENG CORRECTED N1:1" => Drift(98.4, 0.1, 10),
            "PROP RPM:1" => Drift(1998, 1.5, 5), "ENG FUEL FLOW GPH:1" => Drift(57, 0.4, 8), "ENG OIL PRESSURE:1" => Drift(118, 0.5, 14), "ENG OIL TEMPERATURE:1" => Drift(82, 0.2, 40),
            "FUEL LEFT QUANTITY" => 121 - t / 130, "FUEL RIGHT QUANTITY" => 118 - t / 130,
            "AUTOPILOT HEADING LOCK DIR" => 275, "AUTOPILOT ALTITUDE LOCK VAR" => 6500, _ => 0
        };
    }

    public void Text(SIMCONNECT_TEXT_TYPE type, float seconds, Enum id, string text) { }

    public void Dispose() => open = false;
}
