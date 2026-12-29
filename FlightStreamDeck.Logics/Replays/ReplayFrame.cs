using System;

namespace FlightStreamDeck.Logics.Replays;

/// <summary>Where the aircraft was at one moment, and the parts of it you can see move. Angles are in degrees.</summary>
public readonly record struct ReplayFrame(
    double Latitude, double Longitude, double Altitude, double Pitch, double Bank, double Heading,
    bool IsOnGround = false, double VerticalSpeed = 0, double Airspeed = 0, double Flaps = 0, double Gear = 1, double Spoilers = 0, double Camera = 2)
{
    /// <summary>In the menus the sim says the aircraft is at nought, nought</summary>
    public bool IsNowhere => Math.Abs(Latitude) < 0.01 && Math.Abs(Longitude) < 0.01;

    /// <summary>Part of the way to the next frame. Switches change at the next one, not between.</summary>
    public ReplayFrame Towards(ReplayFrame next, double part) => this with
    {
        Latitude = Latitude + (next.Latitude - Latitude) * part,
        Longitude = Longitude + Turn(Longitude, next.Longitude) * part,
        Altitude = Altitude + (next.Altitude - Altitude) * part,
        Pitch = Pitch + Turn(Pitch, next.Pitch) * part,
        Bank = Bank + Turn(Bank, next.Bank) * part,
        Heading = (Heading + Turn(Heading, next.Heading) * part + 360) % 360
    };

    /// <summary>The short way round, so north doesn't make it spin</summary>
    private static double Turn(double from, double to) => ((to - from) % 360 + 540) % 360 - 180;

    /// <summary>Feet over the ground. Good enough for telling a flight from a jump to another airport.</summary>
    public double DistanceTo(ReplayFrame other)
    {
        const double feetPerDegree = 364_567;
        var north = (other.Latitude - Latitude) * feetPerDegree;
        var east = Turn(Longitude, other.Longitude) * feetPerDegree * Math.Cos(Latitude * Math.PI / 180);
        return Math.Sqrt(north * north + east * east);
    }
}

public enum ReplayKind { Takeoff, Landing, Moment }

/// <param name="Mark">When the wheels left or touched the ground, in seconds from the start. The end, for one the pilot saved.</param>
/// <param name="Rate">How hard the landing was, in feet per minute</param>
public record ReplayClip(ReplayKind Kind, DateTime When, (double Time, ReplayFrame Frame)[] Frames, double Mark, double? Rate = null)
{
    public double Length => Frames.Length == 0 ? 0 : Frames[^1].Time;

    public ReplayFrame At(double time)
    {
        var (low, high) = (0, Frames.Length - 1);
        if (time <= 0) return Frames[0].Frame;
        if (time >= Length) return Frames[high].Frame;
        while (high - low > 1)
        {
            var middle = (low + high) / 2;
            if (Frames[middle].Time <= time) low = middle;
            else high = middle;
        }
        var (from, to) = (Frames[low], Frames[high]);
        return from.Frame.Towards(to.Frame, (time - from.Time) / (to.Time - from.Time));
    }
}
