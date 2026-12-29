using FlightStreamDeck.Logics.Replays;
using System.Globalization;

namespace FlightStreamDeck.Logics;

/// <summary>What the replay keys show</summary>
/// <param name="Kind">What is on now, or nothing while the pilot is flying</param>
/// <param name="Rate">The newest landing, in feet per minute</param>
public record ReplayStatus(ReplayKind? Kind = null, bool IsPlaying = false, double Time = 0, double Length = 0, double Speed = 1, bool IsDirecting = true, int Number = 0, int Count = 0, bool HasTakeoff = false, bool HasLanding = false, double? Rate = null);

public partial class ImageLogic
{
    public string GetReplayImage(ReplayKey key, ReplayStatus status, string? header = null)
    {
        var isOn = status.Kind != null;
        string Plain(string text, string icon) => GetImage(text, false, icon: icon, hasState: false);
        return key switch
        {
            ReplayKey.Takeoff => GetImage("TAKEOFF", status.Kind == ReplayKind.Takeoff, status.HasTakeoff ? null : "NONE", icon: "flc", hasState: status.Kind == ReplayKind.Takeoff),
            // The number pilots look for first
            ReplayKey.Landing => GetImage(string.IsNullOrWhiteSpace(header) ? "LANDING" : header, status.Kind == ReplayKind.Landing, status.HasLanding ? status.Rate?.ToString("0", CultureInfo.InvariantCulture) : "NONE", icon: "land", hasState: status.Kind == ReplayKind.Landing),
            ReplayKey.Save => Plain("SAVE 1 MIN", "star"),
            ReplayKey.Clips => GetImage("CLIPS", false, status.Count == 0 ? "NONE" : status.Number > 0 ? $"{status.Number} OF {status.Count}" : $"{status.Count}", icon: "film", hasState: false),
            ReplayKey.Rewind => Plain("5 SEC", "rewind"),
            ReplayKey.Forward => Plain("5 SEC", "forward"),
            ReplayKey.Play => status.IsPlaying ? Plain("PAUSE", "pause") : Plain("PLAY", "play"),
            ReplayKey.Speed => GetImage("SPEED", false, status.Speed.ToString("0.##", CultureInfo.InvariantCulture) + "x", icon: "simrate", hasState: false),
            ReplayKey.Live => GetImage(isOn ? "GO LIVE" : "LIVE", isOn, icon: "live"),
            ReplayKey.Director => GetImage("AUTO CAM", status.IsDirecting, icon: "film"),
            ReplayKey.Cockpit => Plain("COCKPIT", "panel"),
            ReplayKey.Angles => Plain("ANGLES", "camera"),
            ReplayKey.Wing => Plain("WING", "wing"),
            _ => GetGenericGaugeImage("TIME", System.Math.Floor(status.Time), 0, isOn ? status.Length : 1, null, "F0")
        };
    }
}
