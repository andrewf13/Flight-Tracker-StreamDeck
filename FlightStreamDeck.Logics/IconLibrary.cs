using SixLabors.ImageSharp.Drawing;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Path = SixLabors.ImageSharp.Drawing.Path;

namespace FlightStreamDeck.Logics;

/// <summary>
/// Vector icons (24x24 SVG paths) embedded in the assembly, plus the rules that pick one
/// for a button from the SimConnect event and variables it already uses.
/// </summary>
public static class IconLibrary
{
    public const string None = "none";

    private static readonly Lazy<IReadOnlyDictionary<string, IPath>> icons = new(Load);

    public static IEnumerable<string> Names => icons.Value.Keys;

    public static IPath? Get(string? name) => name != null && icons.Value.TryGetValue(name, out var path) ? path : null;

    // First match wins, so specific names come before general ones.
    private static readonly (string icon, string[] keywords)[] rules =
    [
        ("inertsep", ["INERT"]),
        ("carbheat", ["CARB HEAT", "CARB", "ANTI ICE TOGGLE ENG", "GENERAL ENG ANTI ICE"]),
        ("windshield", ["WINDSHIELD"]),
        ("pitot", ["PITOT"]),
        ("deice", ["DEICE", "DE ICE", "ANTI ICE", "ICING"]),
        ("static", ["ALTERNATE STATIC"]),
        ("landing", ["LANDING LIGHT", "LIGHT LANDING"]),
        ("taxi", ["TAXI LIGHT", "LIGHT TAXI"]),
        ("beacon", ["BEACON"]),
        ("strobe", ["STROBE"]),
        ("navlight", ["NAV LIGHT", "LIGHT NAV"]),
        ("panel", ["PANEL LIGHT", "LIGHT PANEL", "GLARESHIELD"]),
        ("cabin", ["CABIN LIGHT", "LIGHT CABIN"]),
        ("wing", ["WING LIGHT", "LIGHT WING"]),
        ("logo", ["LOGO"]),
        ("light", ["LIGHT RECOGNITION", "RECOGNITION LIGHT", "ALL LIGHTS"]),
        ("yaw", ["YAW DAMPER"]),
        ("fd", ["FLIGHT DIRECTOR"]),
        ("flc", ["FLIGHT LEVEL CHANGE"]),
        ("vnav", ["VNAV"]),
        ("level", ["WING LEVELER"]),
        ("approach", ["AP APR", "APPROACH HOLD", "GLIDESLOPE", "AP LOC", "BACKCOURSE", "AP BC"]),
        ("heading", ["HEADING BUG", "HEADING LOCK", "HEADING HOLD", "AP HDG", "HEADING DEGREES", "HEADING INDICATOR"]),
        ("altitude", ["AP ALT", "ALTITUDE LOCK", "ALTITUDE HOLD", "INDICATED ALTITUDE", "PLANE ALTITUDE"]),
        ("vs", ["AP VS", "PANEL VS", "VERTICAL HOLD", "VERTICAL SPEED"]),
        ("speed", ["AP SPD", "PANEL SPEED", "AIRSPEED", "MACH"]),
        ("nav", ["AP NAV", "AUTOPILOT NAV", "GPS DRIVES", "TOGGLE GPS"]),
        ("ap", ["AP MASTER", "AUTOPILOT"]),
        ("avionics", ["AVIONICS"]),
        ("alternator", ["ALTERNATOR", "GENERATOR"]),
        ("battery", ["BATTERY"]),
        ("magneto", ["MAGNETO"]),
        ("ignition", ["IGNITION"]),
        ("starter", ["STARTER", "ENGINE AUTO"]),
        ("fuelpump", ["FUEL PUMP"]),
        ("fuel", ["FUEL"]),
        ("mixture", ["MIXTURE"]),
        ("propeller", ["PROP "]),
        ("brake", ["PARKING BRAKE", "BRAKE"]),
        ("gear", ["GEAR"]),
        ("flapsup", ["FLAPS DECR", "FLAPS UP"]),
        ("flapsdown", ["FLAPS INCR", "FLAPS DOWN"]),
        ("flaps", ["FLAPS"]),
        ("trimup", ["TRIM UP"]),
        ("trimdown", ["TRIM DN", "TRIM DOWN"]),
        ("trim", ["TRIM"]),
        ("spoiler", ["SPOILER"]),
        ("baro", ["BAROMETRIC", "KOHLSMAN"]),
        ("ident", ["IDENT"]),
        ("transponder", ["XPNDR", "TRANSPONDER"]),
        ("clock", ["ZULU TIME", "LOCAL TIME"]),
        ("pause", ["PAUSE"]),
        ("rateup", ["SIM RATE INCR"]),
        ("ratedown", ["SIM RATE DECR"]),
        ("simrate", ["SIM RATE", "SIMULATION RATE"]),
        ("warning", ["MASTER WARNING"]),
        ("caution", ["MASTER CAUTION"]),
        ("pushback", ["PUSHBACK"]),
        ("door", ["DOOR", "EXIT"]),
        ("radio", ["RADIO", "COM STBY", "FREQUENCY"]),
    ];

    /// <summary>
    /// Picks an icon from the event first, then the variables. The event says what the key does,
    /// so it wins when the two disagree.
    /// </summary>
    public static string? Guess(params string?[] sources)
    {
        foreach (var source in sources)
        {
            if (string.IsNullOrWhiteSpace(source)) continue;
            var text = source.ToUpperInvariant().Replace('_', ' ').Replace('.', ' ');
            foreach (var (icon, keywords) in rules)
            {
                if (keywords.Any(text.Contains)) return icon;
            }
        }
        return null;
    }

    private static IReadOnlyDictionary<string, IPath> Load()
    {
        using var stream = Open("icons.json");
        var source = JsonSerializer.Deserialize<Dictionary<string, string>>(stream)!;
        var result = new Dictionary<string, IPath>();
        foreach (var (name, data) in source)
        {
            if (Path.TryParseSvgPath(data, out var path)) result[name] = path;
        }
        return result;
    }

    internal static Stream Open(string resource) =>
        typeof(IconLibrary).Assembly.GetManifestResourceStream(resource)
        ?? throw new FileNotFoundException("Embedded resource is missing.", resource);
}
