using System;
using System.Collections.Generic;
using System.Linq;

namespace FlightStreamDeck.Logics.Runways;

public enum RunwayPhase { None, Approach, OnRunway }

/// <summary>Where the aircraft is, seen from one runway. Distances are in feet.</summary>
/// <param name="ToThreshold">Along the centreline to the landing threshold. Negative once past it.</param>
/// <param name="Along">From the start of the tarmac</param>
/// <param name="Right">Right of the centreline</param>
/// <param name="Crosswind">Knots, positive from the right</param>
/// <param name="Turn">Which way the nose points, compared with the runway</param>
public record RunwayView(RunwayPhase Phase, RunwayEnd? Runway, bool Locked, double ToThreshold, double Along, double Right, double Height, double GroundSpeed, double Crosswind, double Turn)
{
    public static readonly RunwayView Nothing = new(RunwayPhase.None, null, false, 0, 0, 0, 0, 0, 0, 0);

    public double Remaining => Runway == null ? 0 : Math.Clamp(Runway.Length - Along, 0, Runway.Length);

    public double Distance => Math.Sqrt(ToThreshold * ToThreshold + Right * Right);

    /// <summary>Until the threshold, or nothing when it is behind you or you are hardly moving</summary>
    public TimeSpan? Time => Phase == RunwayPhase.Approach && ToThreshold > 0 && GroundSpeed > 25
        ? TimeSpan.FromHours(Distance / RunwayEnd.FeetPerMile / GroundSpeed) : null;

    /// <summary>White lights out of four, as a PAPI beside the runway would show</summary>
    public int? WhiteLights
    {
        get
        {
            if (Phase != RunwayPhase.Approach || ToThreshold < 0) return null;
            // The lights stand beside the touchdown point, about 1000 ft in
            var angle = Math.Atan2(Height, ToThreshold + 1000) * 180 / Math.PI;
            return angle > 3.5 ? 4 : angle > 3 + 1 / 6d ? 3 : angle > 3 - 1 / 6d ? 2 : angle > 2.5 ? 1 : 0;
        }
    }
}

/// <summary>Works out which runway the pilot means, and where the aircraft is from it.</summary>
public class RunwayTracker
{
    private const double KnotsPerFootPerSecond = 0.592484, Reach = 10 * RunwayEnd.FeetPerMile;

    private readonly IFlightConnector? flightConnector;
    private readonly Lazy<RunwayMap> map;
    private readonly object gate = new();
    private RunwayEnd? current, locked;
    private AircraftStatus? last;
    private int watchers;

    public RunwayTracker(IFlightConnector flightConnector) : this(RunwayMap.Load) => this.flightConnector = flightConnector;

    public RunwayTracker(Func<RunwayMap> load) => map = new(load);

    public event EventHandler? Updated;

    /// <summary>What the view was worked out from</summary>
    public AircraftStatus? Status => last;

    public RunwayView View { get; private set; } = RunwayView.Nothing;

    /// <summary>The sim is only asked where the aircraft is while a runway key is showing</summary>
    public void Watch(EventHandler handler)
    {
        lock (gate)
        {
            Updated += handler;
            if (watchers++ > 0 || flightConnector == null) return;
            flightConnector.AircraftStatusUpdated += OnStatus;
        }
        if (flightConnector.RecentStatus is { } recent) Update(recent);
    }

    public void Unwatch(EventHandler handler)
    {
        lock (gate)
        {
            Updated -= handler;
            if (--watchers == 0 && flightConnector != null) flightConnector.AircraftStatusUpdated -= OnStatus;
        }
    }

    private void OnStatus(object? sender, AircraftStatusUpdatedEventArgs e) => Update(e.AircraftStatus);

    public void Update(AircraftStatus status)
    {
        lock (gate)
        {
            last = status;
            // In the menus the sim says the aircraft is at nought, nought
            if (Math.Abs(status.Latitude) < 0.01 && Math.Abs(status.Longitude) < 0.01) (current, locked, View) = (null, null, RunwayView.Nothing);
            else
            {
                if (locked != null && Math.Abs(See(locked, status).ToThreshold) > 3 * Reach) locked = null;
                current = locked ?? Choose(status);
                View = current == null ? RunwayView.Nothing : See(current, status);
            }
        }
        Updated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Picks the next runway nearby and stays on it. After the last one, goes back to choosing by itself.</summary>
    public void Next()
    {
        lock (gate)
        {
            if (last == null) return;
            var near = map.Value.Near(last.Latitude, last.Longitude).Where(o => See(o, last).Distance < Reach + o.Length)
                .OrderBy(o => o.Airport != current?.Airport && current != null).ThenBy(o => Math.Round(See(o, last).Distance / Reach * 4)).ThenBy(o => o.Airport).ThenBy(o => o.Name).ToList();
            locked = near.ElementAtOrDefault(locked == null ? 0 : near.IndexOf(locked) + 1);
        }
        Update(last);
    }

    public void Automatic()
    {
        lock (gate)
        {
            locked = null;
            if (last == null) return;
        }
        Update(last);
    }

    private RunwayEnd? Choose(AircraftStatus status)
    {
        RunwayEnd? best = null;
        var lowest = double.MaxValue;
        foreach (var end in map.Value.Near(status.Latitude, status.Longitude))
        {
            if (Score(end, status) is not { } score) continue;
            // Two runways can be nearly as likely. Stay with the one already showing.
            if (end == current) score -= 8;
            if (score < lowest) (best, lowest) = (end, score);
        }
        return best;
    }

    /// <summary>How unlikely this runway is, or nothing if it can't be the one</summary>
    private static double? Score(RunwayEnd end, AircraftStatus status)
    {
        var turn = Math.Abs(Turn(end, status));
        var (along, right) = end.Locate(status.Latitude, status.Longitude);
        if (IsOver(end, along, right) && IsLow(status)) return turn <= 90 ? turn - 1000 : null;
        if (status.IsOnGround) return null;

        var ahead = end.Displaced - along;
        if (ahead < 0 || ahead > Reach || turn > 50) return null;
        var angle = Math.Atan2(Math.Abs(right), ahead + 1500) * 180 / Math.PI;
        return angle > 25 ? null : turn + angle * 2 + ahead / RunwayEnd.FeetPerMile * 3;
    }

    private RunwayView See(RunwayEnd end, AircraftStatus status)
    {
        var (along, right) = end.Locate(status.Latitude, status.Longitude);
        var wind = status.WindVelocity * KnotsPerFootPerSecond;
        return new(
            IsOver(end, along, right) && IsLow(status) ? RunwayPhase.OnRunway : RunwayPhase.Approach, end, locked == end,
            end.Displaced - along, along, right,
            status.IsOnGround ? 0 : end.Elevation is { } ground ? status.Altitude - ground : status.AltitudeAboveGround,
            status.GroundSpeed, wind * Math.Sin((status.WindDirection - end.Heading) * Math.PI / 180), Turn(end, status));
    }

    private static bool IsLow(AircraftStatus status) => status.IsOnGround || status.AltitudeAboveGround < 100;

    private static bool IsOver(RunwayEnd end, double along, double right) => along > -150 && along < end.Length + 150 && Math.Abs(right) < end.Width / 2 + 75;

    private static double Turn(RunwayEnd end, AircraftStatus status) => ((status.TrueHeading - end.Heading) % 360 + 540) % 360 - 180;
}
