using FlightStreamDeck.Logics.Runways;
using System;
using System.Collections.Generic;

namespace FlightStreamDeck.Logics.Phases;

/// <summary>The names are what the keys show and what profiles use, so changing one breaks profiles</summary>
public enum FlightPhase { Parked, Taxi, Takeoff, Climb, Cruise, Descent, Final, Landed }

/// <summary>Works out which part of the flight this is, from how the aircraft moves and the runway ahead.</summary>
public class PhaseTracker
{
    private const double ClimbRate = 300, LevelRate = 200, SmoothSeconds = 8;
    private static readonly SimVarRegistration Engine = new("GENERAL ENG COMBUSTION:1", "Bool");

    private readonly RunwayTracker? runways;
    private readonly IFlightConnector? flightConnector;
    private readonly object gate = new();
    private int watchers;

    private FlightPhase? automatic, chosen;
    private bool? isRunning;
    private bool wasInAir;
    private double rate;
    private DateTime last, landed;
    private FlightPhase candidate;
    private DateTime candidateSince;

    public PhaseTracker(RunwayTracker runways, IFlightConnector flightConnector) => (this.runways, this.flightConnector) = (runways, flightConnector);

    /// <summary>Without a sim, for tests</summary>
    public PhaseTracker() { }

    public event EventHandler? Changed;

    public FlightPhase Phase => chosen ?? automatic ?? FlightPhase.Parked;

    /// <summary>The pilot picked it, so it stays until they say otherwise</summary>
    public bool IsChosen => chosen != null;

    public void Watch(EventHandler handler)
    {
        lock (gate)
        {
            Changed += handler;
            if (watchers++ > 0 || runways == null || flightConnector == null) return;
        }
        flightConnector.GenericValuesUpdated += OnValues;
        flightConnector.RegisterSimValues([Engine]);
        ReadEngine(flightConnector.RecentValues);
        runways.Watch(OnMoved);
    }

    public void Unwatch(EventHandler handler)
    {
        lock (gate)
        {
            Changed -= handler;
            if (--watchers > 0 || runways == null || flightConnector == null) return;
        }
        runways.Unwatch(OnMoved);
        flightConnector.GenericValuesUpdated -= OnValues;
        flightConnector.DeRegisterSimValues([Engine]);
    }

    public void Next() => Choose((FlightPhase)(((int)Phase + 1) % Enum.GetValues<FlightPhase>().Length));

    public void Automatic() => Choose(null);

    private void Choose(FlightPhase? phase)
    {
        chosen = phase;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnValues(object? sender, ToggleValueUpdatedEventArgs e) => ReadEngine(e.GenericValueStatus);

    private void ReadEngine(IReadOnlyDictionary<SimVarRegistration, double> values)
    {
        if (values.TryGetValue(Engine, out var value)) isRunning = value != 0;
    }

    private void OnMoved(object? sender, EventArgs e)
    {
        if (flightConnector?.IsHeld == true)
        {
            // A replay is on. The flight is still in the phase it was.
            lock (gate) last = DateTime.UtcNow;
            return;
        }
        if (runways?.Status is { } status) Update(status, runways.View, isRunning, DateTime.UtcNow);
    }

    public void Update(AircraftStatus status, RunwayView runway, bool? isEngineRunning, DateTime now)
    {
        // In the menus the sim says the aircraft is at nought, nought
        if (Math.Abs(status.Latitude) < 0.01 && Math.Abs(status.Longitude) < 0.01) return;

        var before = Phase;
        lock (gate)
        {
            var seconds = (now - last).TotalSeconds;
            last = now;
            // After a gap, such as another page or a new flight, start again from what can be seen now
            if (automatic == null || seconds is < 0 or > 15) (automatic, rate) = (First(status, runway, isEngineRunning), status.VerticalSpeed);
            else
            {
                rate += (status.VerticalSpeed - rate) * Math.Min(1, seconds / SmoothSeconds);
                automatic = status.IsOnGround ? OnGround(automatic.Value, status, runway, isEngineRunning, now) : InAir(automatic.Value, status, runway, now);
            }
        }
        if (Phase != before) Changed?.Invoke(this, EventArgs.Empty);
    }

    private static FlightPhase First(AircraftStatus status, RunwayView runway, bool? isRunning)
    {
        if (status.IsOnGround) return IsLinedUp(runway) && isRunning != false ? FlightPhase.Takeoff : isRunning == false && status.GroundSpeed < 3 ? FlightPhase.Parked : FlightPhase.Taxi;
        if (IsLanding(status, runway, status.VerticalSpeed)) return FlightPhase.Final;
        if (status.AltitudeAboveGround < 500 && status.VerticalSpeed > 0) return FlightPhase.Takeoff;
        return ByRate(status.VerticalSpeed) ?? FlightPhase.Cruise;
    }

    private FlightPhase OnGround(FlightPhase phase, AircraftStatus status, RunwayView runway, bool? isRunning, DateTime now)
    {
        if (phase is FlightPhase.Climb or FlightPhase.Cruise or FlightPhase.Descent or FlightPhase.Final || phase == FlightPhase.Takeoff && wasInAir)
        {
            (landed, wasInAir) = (now, false);
            return FlightPhase.Landed;
        }
        if (isRunning == false && status.GroundSpeed < 3) return FlightPhase.Parked;
        if (phase == FlightPhase.Landed)
        {
            // Time to clean up after landing, before it becomes an ordinary taxi
            var since = now - landed;
            return since.TotalSeconds > 180 || since.TotalSeconds > 60 && runway.Phase != RunwayPhase.OnRunway ? FlightPhase.Taxi : phase;
        }
        if (phase == FlightPhase.Parked && status.GroundSpeed < 3) return phase;
        if (IsLinedUp(runway)) return FlightPhase.Takeoff;
        // Without a known runway, only speed says so
        if (status.GroundSpeed > 40) return FlightPhase.Takeoff;
        return phase == FlightPhase.Takeoff && status.GroundSpeed > 25 ? phase : FlightPhase.Taxi;
    }

    private FlightPhase InAir(FlightPhase phase, AircraftStatus status, RunwayView runway, DateTime now)
    {
        wasInAir = true;
        if (phase is FlightPhase.Parked or FlightPhase.Taxi or FlightPhase.Landed) phase = FlightPhase.Takeoff;
        if (phase == FlightPhase.Takeoff && status.AltitudeAboveGround < 500 && rate > -ClimbRate) return phase;

        if (IsLanding(status, runway, rate)) return FlightPhase.Final;
        // Bumps and flares on the way in are not a go-around, but a steady climb is
        var next = ByRate(rate) ?? phase;
        if (phase == FlightPhase.Final) return rate > ClimbRate ? FlightPhase.Climb : Lasts(FlightPhase.Descent, 10, now) ? FlightPhase.Descent : phase;
        if (phase == FlightPhase.Takeoff) return FlightPhase.Climb;
        if (next == phase)
        {
            candidate = phase;
            return phase;
        }
        return Lasts(next, next == FlightPhase.Cruise ? 25 : 10, now) ? next : phase;
    }

    /// <summary>Whether this has looked like the next phase for long enough</summary>
    private bool Lasts(FlightPhase next, double seconds, DateTime now)
    {
        if (candidate != next) (candidate, candidateSince) = (next, now);
        return (now - candidateSince).TotalSeconds >= seconds;
    }

    private static FlightPhase? ByRate(double rate) =>
        rate > ClimbRate ? FlightPhase.Climb : rate < -ClimbRate ? FlightPhase.Descent : Math.Abs(rate) < LevelRate ? FlightPhase.Cruise : null;

    private static bool IsLinedUp(RunwayView runway) => runway.Phase == RunwayPhase.OnRunway && Math.Abs(runway.Turn) < 20;

    private static bool IsLanding(AircraftStatus status, RunwayView runway, double rate)
    {
        if (runway.Phase == RunwayPhase.OnRunway) return rate < ClimbRate && status.AltitudeAboveGround < 200;
        if (runway.Phase != RunwayPhase.Approach || runway.ToThreshold < -1000 || Math.Abs(runway.Turn) > 40 || rate > ClimbRate) return false;
        var miles = runway.Distance / RunwayEnd.FeetPerMile;
        // Close and low is enough. Further out it also has to be coming down, or cruising past a runway would count.
        return miles < 3 && runway.Height < 1300 || miles < 9 && runway.Height < 600 + miles * 420 && rate < -LevelRate;
    }
}
