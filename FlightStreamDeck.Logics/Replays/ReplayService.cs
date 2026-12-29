using System;
using System.Collections.Generic;
using System.Linq;

namespace FlightStreamDeck.Logics.Replays;

public enum ReplayView { Cockpit, Angles, Wing }

/// <summary>
/// Plays a clip by holding the sim's aircraft still and moving it along the recording, once for each picture the sim draws.
/// The real flight waits where it was, and carries on from there afterwards.
/// </summary>
public class ReplayService
{
    private static readonly double[] speeds = [1, 0.5, 0.25, 2];
    private static readonly SimVarRegistration Flaps = new("FLAPS HANDLE INDEX", "number"), Spoilers = new("SPOILERS HANDLE POSITION", "percent over 100"),
        CameraState = new("CAMERA STATE", "number"), CameraSubstate = new("CAMERA SUBSTATE", "number"), ViewType = new("CAMERA VIEW TYPE AND INDEX:0", "number"), ViewIndex = new("CAMERA VIEW TYPE AND INDEX:1", "number");
    private const int Angles = 8;
    private const double ShotSeconds = 7, SlowBefore = 1.5, SlowAfter = 1, SlowSpeed = 0.35;
    private const double SettleSeconds = 0.5, AwaySeconds = 2, AwayFeet = 5000;

    private readonly ILogger<ReplayService> logger;
    private readonly IFlightConnector flightConnector;
    private readonly ReplayRecorder recorder = new();
    private readonly Func<DateTime> clock;
    private readonly object gate = new();

    private ReplayFrame live, shown;
    private DateTime last, lastTold, settled;
    private DateTime? away;
    private int speed, angle, shot;

    public ReplayService(ILogger<ReplayService> logger, IFlightConnector flightConnector) : this(logger, flightConnector, () => DateTime.UtcNow) { }

    public ReplayService(ILogger<ReplayService> logger, IFlightConnector flightConnector, Func<DateTime> clock)
    {
        this.logger = logger;
        this.flightConnector = flightConnector;
        this.clock = clock;
        recorder.Saved += (_, _) => logger.LogInformation("Saved a {kind} of {length:0} seconds", recorder.Clips[^1].Kind, recorder.Clips[^1].Length);
        flightConnector.Moved += OnMoved;
        flightConnector.Closed += (_, _) =>
        {
            lock (gate)
            {
                Clip = null;
                recorder.Break();
            }
            Tell();
        };
    }

    public event EventHandler? Changed;

    /// <summary>What is on now. Nothing means the pilot is flying.</summary>
    public ReplayClip? Clip { get; private set; }
    public bool IsPlaying { get; private set; }
    public double Time { get; private set; }
    public double Speed => speeds[speed];
    /// <summary>Changes the camera by itself, and slows down for the touchdown</summary>
    public bool IsDirecting { get; private set; } = true;

    public int Count { get { lock (gate) return recorder.Clips.Count; } }
    public int Number { get { lock (gate) return Clip == null ? 0 : recorder.Clips.ToList().IndexOf(Clip) + 1; } }
    public ReplayClip? Newest(ReplayKind kind) { lock (gate) return recorder.Clips.LastOrDefault(o => o.Kind == kind); }

    public ReplayStatus Status
    {
        get
        {
            lock (gate)
            {
                var landing = Newest(ReplayKind.Landing);
                return new(Clip?.Kind, IsPlaying, Time, Clip?.Length ?? 0, Speed, IsDirecting, Number, Count, Newest(ReplayKind.Takeoff) != null, landing != null, landing?.Rate);
            }
        }
    }

    /// <summary>Starts the newest takeoff or landing. The same key again goes back to flying.</summary>
    public bool Watch(ReplayKind kind)
    {
        lock (gate)
        {
            if (Clip?.Kind == kind) return GoLive();
            return Start(Clip == null ? recorder.Latest(kind) : recorder.Clips.LastOrDefault(o => o.Kind == kind));
        }
    }

    /// <summary>From the newest back to the oldest</summary>
    public bool WatchNext()
    {
        lock (gate)
        {
            var clips = recorder.Clips;
            if (clips.Count == 0) return false;
            var at = Clip == null ? clips.Count : clips.ToList().IndexOf(Clip);
            return Start(clips[(at - 1 + clips.Count) % clips.Count]);
        }
    }

    /// <summary>Keeps the last minute</summary>
    public bool Save()
    {
        lock (gate)
        {
            if (Clip != null || recorder.SaveNow(clock()) == null) return false;
        }
        Tell();
        return true;
    }

    public bool PlayOrPause()
    {
        lock (gate)
        {
            if (Clip == null) return WatchNext();
            if (!IsPlaying && Time >= Clip.Length) Time = 0;
            IsPlaying = !IsPlaying;
            last = clock();
        }
        Tell();
        return true;
    }

    public bool Skip(double seconds)
    {
        lock (gate)
        {
            if (Clip == null) return false;
            Time = Math.Clamp(Time + seconds, 0, Clip.Length);
            Show();
        }
        Tell();
        return true;
    }

    public void NextSpeed()
    {
        speed = (speed + 1) % speeds.Length;
        Tell();
    }

    public void SwitchDirecting()
    {
        lock (gate)
        {
            IsDirecting = !IsDirecting;
            shot = -1;
        }
        Tell();
    }

    public void Look(ReplayView view)
    {
        lock (gate)
        {
            if (Clip != null) IsDirecting = false;
        }
        if (view == ReplayView.Cockpit) flightConnector.SetSimValue(CameraState, 2);
        else if (view == ReplayView.Wing) flightConnector.SetSimValue(CameraState, 4);
        else ShowAngle(angle = (angle + 1) % Angles);
        Tell();
    }

    public bool GoLive()
    {
        lock (gate)
        {
            if (Clip == null) return false;
            Clip = null;
            IsPlaying = false;
            ShowParts(live, all: true);
            flightConnector.SetSimValue(CameraState, live.Camera);
            flightConnector.PlaceAircraft(live);
            flightConnector.ReleaseAircraft(live);
            settled = clock().AddSeconds(SettleSeconds);
            recorder.Break();
            logger.LogInformation("Back to the flight");
        }
        Tell();
        return true;
    }

    private bool Start(ReplayClip? clip)
    {
        if (clip == null) return false;
        if (Clip == null)
        {
            if (live.IsNowhere || !flightConnector.HoldAircraft()) return false;
            shown = live;
            recorder.Break();
        }
        logger.LogInformation("Play a {kind} from {when:HH:mm:ss}", clip.Kind, clip.When);
        (Clip, Time, IsPlaying, last, shot, away) = (clip, 0, true, clock(), -1, null);
        Show();
        Tell();
        return true;
    }

    private void OnMoved(object? sender, ReplayFrame frame)
    {
        var tell = false;
        lock (gate)
        {
            var now = clock();
            if (Clip == null)
            {
                // The sim may still report the replay for a few frames. That is not where the pilot was.
                if (now < settled) return;
                live = frame;
                var count = recorder.Clips.Count;
                recorder.Add(frame, now);
                tell = recorder.Clips.Count != count;
            }
            else if (IsTakenAway(frame, now))
            {
                Clip = null;
                IsPlaying = false;
                flightConnector.ReleaseAircraft(null);
                logger.LogInformation("The replay ended because the flight did");
                tell = true;
            }
            else if (IsPlaying)
            {
                var passed = Math.Clamp((now - last).TotalSeconds, 0, 0.25);
                last = now;
                Time = Math.Min(Clip.Length, Time + passed * CurrentSpeed(Clip));
                if (Time >= Clip.Length) IsPlaying = false;
                Show();
                tell = !IsPlaying || (now - lastTold).TotalSeconds > 0.25;
            }
        }
        if (tell) Tell();
    }

    /// <summary>The pilot went to the menus or began another flight. The place to go back to is gone.</summary>
    private bool IsTakenAway(ReplayFrame frame, DateTime now)
    {
        if (frame.IsNowhere) return true;
        if (frame.DistanceTo(shown) < AwayFeet) away = null;
        else away ??= now;
        return away is { } since && (now - since).TotalSeconds > AwaySeconds;
    }

    private double CurrentSpeed(ReplayClip clip) =>
        IsDirecting && speed == 0 && clip.Kind == ReplayKind.Landing && Time > clip.Mark - SlowBefore && Time < clip.Mark + SlowAfter ? SlowSpeed : Speed;

    private void Show()
    {
        var frame = Clip!.At(Time);
        flightConnector.PlaceAircraft(frame);
        ShowParts(frame);
        if (IsDirecting) Direct(Clip);
    }

    /// <summary>Only what changed, because these are switches in the cockpit and not just pictures</summary>
    private void ShowParts(ReplayFrame frame, bool all = false)
    {
        if (all || frame.Flaps != shown.Flaps) flightConnector.SetSimValue(Flaps, frame.Flaps);
        // Gear takes seconds to come down again. A flight that waits on the ground needs it down the moment it goes on.
        if (live.IsOnGround) frame = frame with { Gear = live.Gear };
        if (frame.Gear != shown.Gear) flightConnector.SetGear(frame.Gear > 0.5);
        if (all || Math.Abs(frame.Spoilers - shown.Spoilers) > 0.02) flightConnector.SetSimValue(Spoilers, frame.Spoilers);
        else frame = frame with { Spoilers = shown.Spoilers };
        shown = frame;
    }

    /// <summary>Outside, around, and one look from the cockpit. The shot holds through the touchdown.</summary>
    private void Direct(ReplayClip clip)
    {
        var time = clip.Kind != ReplayKind.Moment && Math.Abs(Time - clip.Mark) < 4 ? Math.Max(0, clip.Mark - 4) : Time;
        var next = (int)(time / ShotSeconds);
        if (next == shot) return;
        shot = next;
        if (next % 4 == 2) flightConnector.SetSimValue(CameraState, 2);
        else ShowAngle(angle = (next - next / 4) % Angles);
    }

    private void ShowAngle(int index)
    {
        flightConnector.SetSimValue(CameraState, 3);
        flightConnector.SetSimValue(CameraSubstate, 3);
        flightConnector.SetSimValue(ViewType, 4);
        flightConnector.SetSimValue(ViewIndex, index);
    }

    private void Tell()
    {
        lastTold = clock();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
