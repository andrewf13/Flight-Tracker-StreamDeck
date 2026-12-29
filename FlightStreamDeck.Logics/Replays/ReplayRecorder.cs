using System;
using System.Collections.Generic;
using System.Linq;

namespace FlightStreamDeck.Logics.Replays;

/// <summary>
/// Remembers the last few minutes of flying, and cuts out each takeoff and landing.
/// Its clock only runs while the aircraft can move, so a pause leaves no gap.
/// </summary>
public class ReplayRecorder
{
    public const double KeepSeconds = 300, SaveSeconds = 60;
    private const double Step = 0.045, BeforeTakeoff = 20, AfterTakeoff = 35, BeforeLanding = 40, AfterLanding = 20;
    private const int KeepClips = 12;

    private readonly Queue<(double Time, ReplayFrame Frame)> recent = new();
    private readonly List<ReplayClip> clips = [];
    private (double Time, ReplayFrame Frame)? last;
    private double clock;
    private double? lifted;
    private bool isTakeoffSaved;
    private DateTime lastSeen;
    private (ReplayKind Kind, double Mark, double End, double? Rate, DateTime When)? pending;

    public event EventHandler? Saved;

    /// <summary>Newest last</summary>
    public IReadOnlyList<ReplayClip> Clips => clips;

    /// <summary>The newest of its kind. One that is still being recorded is cut off here.</summary>
    public ReplayClip? Latest(ReplayKind kind)
    {
        if (pending?.Kind == kind) Finish();
        return clips.LastOrDefault(o => o.Kind == kind);
    }

    public ReplayClip? SaveNow(DateTime now)
    {
        if (last is not { } end || clock < 1) return null;
        return Cut(ReplayKind.Moment, clock - SaveSeconds, end.Time, end.Time, null, now);
    }

    /// <summary>The aircraft was moved, so what comes next doesn't follow from this</summary>
    public void Break()
    {
        if (pending != null) Finish();
        recent.Clear();
        last = null;
        lifted = null;
        clock = 0;
    }

    public void Add(ReplayFrame frame, DateTime now)
    {
        if (frame.IsNowhere)
        {
            if (last != null) Break();
            return;
        }
        var passed = Math.Clamp((now - lastSeen).TotalSeconds, 0, 0.5);
        if (last is not { } before)
        {
            lastSeen = now;
            Keep(frame);
            return;
        }
        if (passed < Step && frame.IsOnGround == before.Frame.IsOnGround) return;
        lastSeen = now;
        // Nothing hangs still in the air, so the sim is paused
        if (!frame.IsOnGround && Same(frame, before.Frame)) return;
        // Faster than anything flies: a new flight, or slewing
        if (before.Frame.DistanceTo(frame) > 3000 * Math.Max(passed, Step) + 500)
        {
            Break();
            lastSeen = now;
            Keep(frame);
            return;
        }

        clock += Math.Max(passed, 0.001);
        var isLift = before.Frame.IsOnGround && !frame.IsOnGround;
        var isTouch = !before.Frame.IsOnGround && frame.IsOnGround;
        Keep(frame);
        if (isLift) (lifted, isTakeoffSaved) = (clock, false);
        if (isTouch)
        {
            // Bounces belong to the first touch, and a hop on the runway isn't a flight
            if (clock - (lifted ?? recent.First().Time) > 12) Begin(ReplayKind.Landing, clock, AfterLanding, TouchRate(), now);
            lifted = null;
        }
        // Off the ground and staying off
        if (!frame.IsOnGround && !isTakeoffSaved && clock - lifted > 6)
        {
            Begin(ReplayKind.Takeoff, lifted.Value, AfterTakeoff, null, now);
            isTakeoffSaved = true;
        }
        if (pending is { } waiting && clock >= waiting.End) Finish();
    }

    private void Keep(ReplayFrame frame)
    {
        last = (clock, frame);
        recent.Enqueue(last.Value);
        while (recent.Count > 0 && recent.Peek().Time < clock - KeepSeconds) recent.Dequeue();
    }

    private static bool Same(ReplayFrame a, ReplayFrame b) => (a.Latitude, a.Longitude, a.Altitude, a.Pitch, a.Bank) == (b.Latitude, b.Longitude, b.Altitude, b.Pitch, b.Bank);

    /// <summary>The sim's own rate is already nought once the wheels are down, so use the moment before</summary>
    private double? TouchRate()
    {
        var falling = recent.Where(o => !o.Frame.IsOnGround && o.Time > clock - 0.4).Select(o => o.Frame.VerticalSpeed).ToArray();
        return falling.Length == 0 ? null : Math.Round(falling.Average());
    }

    private void Begin(ReplayKind kind, double mark, double after, double? rate, DateTime now)
    {
        if (pending != null) Finish();
        pending = (kind, mark, mark + after, rate, now);
    }

    private void Finish()
    {
        if (pending is not { } o) return;
        pending = null;
        Cut(o.Kind, o.Mark - (o.Kind == ReplayKind.Takeoff ? BeforeTakeoff : BeforeLanding), o.End, o.Mark, o.Rate, o.When);
    }

    private ReplayClip? Cut(ReplayKind kind, double from, double to, double mark, double? rate, DateTime when)
    {
        var frames = recent.Where(o => o.Time >= from && o.Time <= to).ToArray();
        if (frames.Length < 2) return null;
        var start = frames[0].Time;
        var clip = new ReplayClip(kind, when, Array.ConvertAll(frames, o => (o.Time - start, o.Frame)), mark - start, rate);
        clips.Add(clip);
        // Each kind has room of its own, so a session of circuits doesn't push out what the pilot saved
        if (clips.Count(o => o.Kind == kind) > KeepClips) clips.Remove(clips.First(o => o.Kind == kind));
        Saved?.Invoke(this, EventArgs.Empty);
        return clip;
    }
}
