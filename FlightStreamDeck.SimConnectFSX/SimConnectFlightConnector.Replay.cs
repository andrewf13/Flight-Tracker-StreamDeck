using FlightStreamDeck.Logics.Replays;
using Microsoft.Extensions.Logging;
using Microsoft.FlightSimulator.SimConnect;
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace FlightStreamDeck.SimConnectFSX;

/// <summary>Following the aircraft frame by frame, and moving it for a replay.</summary>
public partial class SimConnectFlightConnector
{
    /// <summary>
    /// Is there while a replay holds the aircraft. If the plugin stops in the middle, the next start finds it and lets go,
    /// or the aircraft would stay frozen for the rest of the flight.
    /// </summary>
    private static readonly string heldFile = Path.Combine(Path.GetTempPath(), "flight-tracker-replay");

    private enum FREEZE { POSITION = 500, ALTITUDE, ATTITUDE, PAUSE, GEAR }

    public event EventHandler<ReplayFrame>? Moved;

    public bool IsHeld { get; private set; }

    private void RegisterReplay(SimConnect simconnect)
    {
        void Add(DEFINITIONS definition, string variable, string unit) =>
            simconnect.AddToDataDefinition(definition, variable, unit, SIMCONNECT_DATATYPE.FLOAT64, 0.0f, SimConnect.SIMCONNECT_UNUSED);

        foreach (var definition in new[] { DEFINITIONS.Place, DEFINITIONS.Frame })
        {
            Add(definition, "PLANE LATITUDE", "degrees");
            Add(definition, "PLANE LONGITUDE", "degrees");
            Add(definition, "PLANE ALTITUDE", "feet");
            Add(definition, "PLANE PITCH DEGREES", "degrees");
            Add(definition, "PLANE BANK DEGREES", "degrees");
            Add(definition, "PLANE HEADING DEGREES TRUE", "degrees");
        }
        Add(DEFINITIONS.Frame, "SIM ON GROUND", "bool");
        Add(DEFINITIONS.Frame, "VERTICAL SPEED", "feet per minute");
        Add(DEFINITIONS.Frame, "AIRSPEED TRUE", "knots");
        Add(DEFINITIONS.Frame, "FLAPS HANDLE INDEX", "number");
        Add(DEFINITIONS.Frame, "GEAR HANDLE POSITION", "bool");
        Add(DEFINITIONS.Frame, "SPOILERS HANDLE POSITION", "percent over 100");
        Add(DEFINITIONS.Frame, "CAMERA STATE", "number");
        simconnect.RegisterDataDefineStruct<PlaceStruct>(DEFINITIONS.Place);
        simconnect.RegisterDataDefineStruct<FrameStruct>(DEFINITIONS.Frame);
        simconnect.AddToDataDefinition(DEFINITIONS.Resume, "Initial Position", null, SIMCONNECT_DATATYPE.INITPOSITION, 0.0f, SimConnect.SIMCONNECT_UNUSED);
        simconnect.RegisterDataDefineStruct<SIMCONNECT_DATA_INITPOSITION>(DEFINITIONS.Resume);

        simconnect.MapClientEventToSimEvent(FREEZE.POSITION, "FREEZE_LATITUDE_LONGITUDE_SET");
        simconnect.MapClientEventToSimEvent(FREEZE.ALTITUDE, "FREEZE_ALTITUDE_SET");
        simconnect.MapClientEventToSimEvent(FREEZE.ATTITUDE, "FREEZE_ATTITUDE_SET");
        simconnect.MapClientEventToSimEvent(FREEZE.PAUSE, "PAUSE_SET");
        simconnect.MapClientEventToSimEvent(FREEZE.GEAR, "GEAR_SET");

        simconnect.OnRecvSimobjectData += Simconnect_OnRecvSimobjectData;
        IsHeld = false;
    }

    /// <summary>Once the sim answers: it sends every frame it draws, so a replay moves as smoothly as the sim does</summary>
    private void StartFollowing(SimConnect simconnect)
    {
        if (File.Exists(heldFile)) Freeze(simconnect, false);
        simconnect.RequestDataOnSimObject(DATA_REQUESTS.FRAME, DEFINITIONS.Frame, SimConnect.SIMCONNECT_OBJECT_ID_USER, SIMCONNECT_PERIOD.VISUAL_FRAME, SIMCONNECT_DATA_REQUEST_FLAG.DEFAULT, 0, 0, 0);
    }

    private void Simconnect_OnRecvSimobjectData(SimConnect sender, SIMCONNECT_RECV_SIMOBJECT_DATA data)
    {
        if (data.dwRequestID != (uint)DATA_REQUESTS.FRAME || data.dwData[0] is not FrameStruct o) return;
        Moved?.Invoke(this, new(o.Place.Latitude, o.Place.Longitude, o.Place.Altitude, o.Place.Pitch, o.Place.Bank, o.Place.Heading,
            o.IsOnGround != 0, o.VerticalSpeed, o.Airspeed, o.Flaps, o.Gear, o.Spoilers, o.Camera));
    }

    public bool HoldAircraft() => Move(sim => Freeze(sim, true));

    public bool PlaceAircraft(ReplayFrame frame) => Move(sim => sim.SetDataOnSimObject(DEFINITIONS.Place, SimConnect.SIMCONNECT_OBJECT_ID_USER, SIMCONNECT_DATA_SET_FLAG.DEFAULT,
        new PlaceStruct { Latitude = frame.Latitude, Longitude = frame.Longitude, Altitude = frame.Altitude, Pitch = frame.Pitch, Bank = frame.Bank, Heading = frame.Heading }));

    public bool SetGear(bool isDown) => Move(sim => sim.TransmitClientEvent(SimConnect.SIMCONNECT_OBJECT_ID_USER, FREEZE.GEAR, isDown ? 1u : 0u, GROUPID.MAX, SIMCONNECT_EVENT_FLAG.GROUPID_IS_PRIORITY));

    public bool ReleaseAircraft(ReplayFrame? place) => Move(sim =>
    {
        if (place is { IsOnGround: false } frame)
        {
            // Frozen, it has lost its speed. This gives it back.
            sim.SetDataOnSimObject(DEFINITIONS.Resume, SimConnect.SIMCONNECT_OBJECT_ID_USER, SIMCONNECT_DATA_SET_FLAG.DEFAULT, new SIMCONNECT_DATA_INITPOSITION
            {
                Latitude = frame.Latitude, Longitude = frame.Longitude, Altitude = frame.Altitude, Pitch = frame.Pitch, Bank = frame.Bank, Heading = frame.Heading,
                OnGround = 0, Airspeed = (uint)Math.Max(0, frame.Airspeed)
            });
            // Nobody has their hands on the controls yet
            sim.TransmitClientEvent(SimConnect.SIMCONNECT_OBJECT_ID_USER, FREEZE.PAUSE, 1, GROUPID.MAX, SIMCONNECT_EVENT_FLAG.GROUPID_IS_PRIORITY);
        }
        Freeze(sim, false);
    });

    private void Freeze(SimConnect simconnect, bool isHeld)
    {
        foreach (var each in new[] { FREEZE.POSITION, FREEZE.ALTITUDE, FREEZE.ATTITUDE })
        {
            simconnect.TransmitClientEvent(SimConnect.SIMCONNECT_OBJECT_ID_USER, each, isHeld ? 1u : 0u, GROUPID.MAX, SIMCONNECT_EVENT_FLAG.GROUPID_IS_PRIORITY);
        }
        IsHeld = isHeld;
        try
        {
            if (isHeld) File.WriteAllText(heldFile, "");
            else File.Delete(heldFile);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Cannot note that the aircraft is held");
        }
    }

    private bool Move(Action<SimConnect> action)
    {
        if (simconnect is not { } sim) return false;
        try
        {
            action(sim);
            return true;
        }
        catch (COMException ex)
        {
            logger.LogWarning(ex, "Cannot move the aircraft");
            if (ex.Message == "0xC00000B0") RecoverFromError(ex);
            return false;
        }
    }
}
