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
public enum SIMCONNECT_DATATYPE { INVALID, INT32, INT64, FLOAT32, FLOAT64, STRING32, STRING256, INITPOSITION }
public enum SIMCONNECT_PERIOD { NEVER, ONCE, VISUAL_FRAME, SIM_FRAME, SECOND }
[Flags] public enum SIMCONNECT_DATA_REQUEST_FLAG { DEFAULT, CHANGED, TAGGED }
public enum SIMCONNECT_SIMOBJECT_TYPE { USER }
public enum SIMCONNECT_DATA_SET_FLAG { DEFAULT }
public enum SIMCONNECT_EXCEPTION { NONE, ERROR, SIZE_MISMATCH, UNRECOGNIZED_ID, UNOPENED, VERSION_MISMATCH, TOO_MANY_GROUPS, NAME_UNRECOGNIZED }

public class SIMCONNECT_RECV { }
public class SIMCONNECT_RECV_OPEN : SIMCONNECT_RECV { public string szApplicationName = "Pretend Simulator"; public uint dwApplicationVersionMajor = 1, dwApplicationVersionMinor = 2, dwApplicationBuildMajor = 3; }
public class SIMCONNECT_RECV_EXCEPTION : SIMCONNECT_RECV { public uint dwException, dwSendID; }
public class SIMCONNECT_RECV_SYSTEM_STATE : SIMCONNECT_RECV { public uint dwRequestID; public string szString = ""; }
public class SIMCONNECT_RECV_SIMOBJECT_DATA : SIMCONNECT_RECV { public uint dwRequestID, dwDefineCount; public object[] dwData = []; }
public class SIMCONNECT_RECV_SIMOBJECT_DATA_BYTYPE : SIMCONNECT_RECV_SIMOBJECT_DATA { }

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct SIMCONNECT_DATA_INITPOSITION { public double Latitude, Longitude, Altitude, Pitch, Bank, Heading; public uint OnGround, Airspeed; }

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
    public delegate void RecvSimobjectDataEventHandler(SimConnect sender, SIMCONNECT_RECV_SIMOBJECT_DATA data);
    public event RecvSimobjectDataEventHandler? OnRecvSimobjectData;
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
    private Action? everyFrame;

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
                everyFrame?.Invoke();
            }
        }) { IsBackground = true }.Start();
    }

    private void Send(Action deliver) { toClient.Enqueue(deliver); Posted.Add((int)message); }

    public void ReceiveMessage() { while (toClient.TryDequeue(out var deliver)) deliver(); }

    public void RequestSystemState(Enum request, string state) => toSim.Enqueue(() =>
        Send(() => OnRecvSystemState?.Invoke(this, new() { dwRequestID = Convert.ToUInt32(request), szString = @"SimObjects\Airplanes\Asobo_C152\aircraft.CFG" })));

    public void MapClientEventToSimEvent(Enum id, string name) { Fake_Sent(); toSim.Enqueue(() => events[Convert.ToUInt32(id)] = name); }

    public void TransmitClientEvent(uint target, Enum id, uint data, Enum group, SIMCONNECT_EVENT_FLAG flags) => toSim.Enqueue(() =>
    {
        if (!events.TryGetValue(Convert.ToUInt32(id), out var name)) return;
        if (name.StartsWith("FREEZE_") || name == "PAUSE_SET")
        {
            Console.WriteLine($"SIM {name} {data}");
            // Let go, it flies by itself again
            if (data == 0) foreach (var key in state.Keys.Where(o => o.StartsWith("PLANE ")).ToList()) state.Remove(key);
            return;
        }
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

    public void RegisterDataDefineStruct<T>(Enum id) where T : struct => toSim.Enqueue(() => readers[Convert.ToUInt32(id)] = bytes =>
    {
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try { return Marshal.PtrToStructure<T>(pin.AddrOfPinnedObject()); } finally { pin.Free(); }
    });

    public void RequestDataOnSimObjectType(Enum request, Enum definition, uint radius, SIMCONNECT_SIMOBJECT_TYPE type)
    {
        Interlocked.Increment(ref Requests);
        toSim.Enqueue(() =>
        {
            if (Answer(request, definition) is { } o) Send(() => OnRecvSimobjectDataBytype?.Invoke(this, new() { dwRequestID = o.dwRequestID, dwDefineCount = o.dwDefineCount, dwData = o.dwData }));
        });
    }

    public void RequestDataOnSimObject(Enum request, Enum definition, uint target, SIMCONNECT_PERIOD period, SIMCONNECT_DATA_REQUEST_FLAG flags, uint origin, uint interval, uint limit) =>
        toSim.Enqueue(() => everyFrame = () =>
        {
            if (Answer(request, definition) is { } o) Send(() => OnRecvSimobjectData?.Invoke(this, o));
        });

    private SIMCONNECT_RECV_SIMOBJECT_DATA? Answer(Enum request, Enum definition)
    {
        var key = Convert.ToUInt32(definition);
        if (!definitions.TryGetValue(key, out var list)) return null;
        var bytes = new byte[2048];
        var at = 0;
        foreach (var (name, kind) in list)
        {
            if (kind is SIMCONNECT_DATATYPE.STRING32 or SIMCONNECT_DATATYPE.STRING256)
            {
                System.Text.Encoding.ASCII.GetBytes("Cessna 152").CopyTo(bytes, at);
                at += kind == SIMCONNECT_DATATYPE.STRING32 ? 32 : 256;
                continue;
            }
            var value = Read(name);
            if (kind == SIMCONNECT_DATATYPE.INT32) { BitConverter.TryWriteBytes(bytes.AsSpan(at), (int)value); at += 4; }
            else { BitConverter.TryWriteBytes(bytes.AsSpan(at), value); at += 8; }
        }
        return new() { dwRequestID = Convert.ToUInt32(request), dwDefineCount = (uint)list.Count, dwData = [readers[key](bytes)] };
    }

    public void SetDataOnSimObject(Enum definition, uint target, SIMCONNECT_DATA_SET_FLAG flags, object data)
    {
        var bytes = ToBytes(data);
        toSim.Enqueue(() =>
        {
            var at = 0;
            foreach (var (name, kind) in definitions[Convert.ToUInt32(definition)])
            {
                if (kind != SIMCONNECT_DATATYPE.FLOAT64) continue;
                state[name] = BitConverter.ToDouble(bytes, at);
                at += 8;
            }
        });
    }

    private static byte[] ToBytes(object data)
    {
        var bytes = new byte[Marshal.SizeOf(data)];
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try { Marshal.StructureToPtr(data, pin.AddrOfPinnedObject(), false); } finally { pin.Free(); }
        return bytes;
    }

    // BENCH_FLIGHT=1 flies a short hop from and to runway 21 at Perth, sped up: it skips along between the parts
    private static readonly bool isFlight = Environment.GetEnvironmentVariable("BENCH_FLIGHT") == "1";

    private double? Fly(string name)
    {
        const double latitude = -31.928592, longitude = 115.96847, heading = 193.882;
        var t = clock.Elapsed.TotalSeconds;
        // Feet past the threshold, feet to the right of the centreline, feet up, degrees off the runway, knots, feet a minute
        var (along, right, height, turn, speed, climb) = t switch
        {
            < 8 => (-200.0, 900.0, 0.0, 90.0, 0.0, 0.0), < 14 => (-200, 900, 0, 90, 10, 0), < 20 => (300, 0, 0, 0, 5, 0), < 24 => (300 + (t - 20) * 100, 0, 0, 0, 60, 0),
            < 42 => (700 + (t - 24) * 130, 0, (t - 24) * 60, 0, 90, 600), < 78 => (30000, 40000, 3000, 180, 110, 0), < 98 => (30000, 40000, 2500, 180, 110, -800),
            < 111 => ((t - 111) * 1800, 0, (111 - t) * 95, 0, 80, -600), _ => (1500 + (t - 111) * 60, 0, 0, 0, 35, 0)
        };
        var (sin, cos) = Math.SinCos(heading * Math.PI / 180);
        return name switch
        {
            "GENERAL ENG COMBUSTION:1" => t < 4 ? 0 : 1, "SIM ON GROUND" => height == 0 ? 1 : 0, "GROUND VELOCITY" => speed, "VERTICAL SPEED" => climb,
            "PLANE ALT ABOVE GROUND" => height, "PLANE ALTITUDE" => height + 60, "PLANE HEADING DEGREES TRUE" or "PLANE HEADING DEGREES MAGNETIC" => heading + turn,
            "PLANE LATITUDE" => latitude + (along * cos - right * sin) / 364567, "PLANE LONGITUDE" => longitude + (along * sin + right * cos) / 364567 / Math.Cos(latitude * Math.PI / 180), _ => null
        };
    }

    private double Read(string name)
    {
        if (isFlight && Fly(name) is { } flown) return flown;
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
