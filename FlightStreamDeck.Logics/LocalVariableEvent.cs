using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace FlightStreamDeck.Logics;

/// <summary>
/// A cockpit switch that has no event, only a local variable. Written in an event field as:
/// <list type="bullet">
/// <item><c>L:NAME</c> flips it between 0 and 1</item>
/// <item><c>L:NAME=2</c> sets it</item>
/// <item><c>L:NAME=0,1,2</c> steps through the list and starts again at the end</item>
/// <item><c>L:NAME!</c> presses and lets go: 1, then 0</item>
/// <item><c>L:NAME+1</c> and <c>L:NAME-1</c> turn a knob by that much</item>
/// <item><c>L:NAME++</c> presses and lets go of a button that counts: one more, then one more again</item>
/// </list>
/// The sim's own settable variables work the same way with <c>A:</c>, such as <c>A:CAMERA STATE=2,3</c>.
/// They can have a unit: <c>A:CHASE CAMERA ZOOM,percent+5</c>.
/// </summary>
public class LocalVariableEvent
{
    /// <summary>How long a push button stays in, in milliseconds. Aircraft code looks at it once a frame.</summary>
    public const int PushMilliseconds = 200;

    private readonly double[] values;
    private readonly double step;

    public SimVarRegistration Variable { get; }
    public bool IsPush { get; }

    /// <summary>Whether the next value is worked out from the current one, as with a knob</summary>
    public bool IsStep => step != 0;

    /// <summary>Whether the next value depends on the current one</summary>
    public bool NeedsCurrentValue => IsStep || (!IsPush && values.Length > 1);

    private LocalVariableEvent(SimVarRegistration variable, double[] values, bool isPush, double step = 0)
    {
        Variable = variable;
        this.values = values;
        IsPush = isPush;
        this.step = step;
    }

    private static readonly Regex StepPattern = new(@"^([LA]:.*?[^+\-\s]\s*)(\+\+|[+-]\d+(?:\.\d+)?)$", RegexOptions.Compiled);

    public static bool IsVariable([NotNullWhen(true)] string? text) =>
        text?.TrimStart() is { } start && (start.StartsWith("L:", StringComparison.OrdinalIgnoreCase) || start.StartsWith("A:", StringComparison.OrdinalIgnoreCase));

    /// <summary>One key can do several things, with <c>;</c> between them</summary>
    public static string[] Split(string? text) => (text ?? "").Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>L: variables keep their prefix. The sim takes its own without one, and with a unit.</summary>
    private static SimVarRegistration GetVariable(string name)
    {
        if (name[0] == 'L') return new(name, "number");
        var parts = name[2..].Split(',', 2, StringSplitOptions.TrimEntries);
        return new(parts[0].ToUpperInvariant(), parts.Length == 2 && parts[1] != "" ? parts[1] : "number");
    }

    public static bool TryParse(string? text, [NotNullWhen(true)] out LocalVariableEvent? result)
    {
        result = null;
        text = text?.Trim();
        if (!IsVariable(text)) return false;

        var parts = text.Split('=', 2);
        var name = $"{char.ToUpperInvariant(text[0])}:{parts[0][2..].Trim()}";
        var isPush = parts.Length == 1 && name.EndsWith('!');
        if (isPush) name = name[..^1].TrimEnd();
        if (name.Length == 2) return false;

        if (parts.Length == 1 && !isPush && StepPattern.Match(name) is { Success: true } match)
        {
            var isCount = match.Groups[2].Value == "++";
            var step = isCount ? 1 : double.Parse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture);
            if (step == 0) return false;
            result = new LocalVariableEvent(GetVariable(match.Groups[1].Value.TrimEnd()), [], isCount, step);
            return true;
        }

        double[] values = [0, 1];
        if (parts.Length == 2)
        {
            var list = parts[1].Split(',');
            values = new double[list.Length];
            for (var i = 0; i < list.Length; i++)
            {
                if (!double.TryParse(list[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i])) return false;
            }
        }

        result = new LocalVariableEvent(GetVariable(name), values, isPush);
        return true;
    }

    /// <returns>What to write when the button is let go, after <paramref name="pressed"/> was written</returns>
    public double GetReleased(double pressed) => IsStep ? pressed + step : 0;

    /// <returns>The value to write, or null if it depends on the current value and that is not known yet</returns>
    public double? GetNext(double? current)
    {
        if (IsStep) return current + step;
        if (IsPush) return 1;
        if (values.Length == 1) return values[0];
        if (current == null) return null;

        // A plain switch: anything that isn't off counts as on
        if (values is [0, 1]) return current.Value == 0 ? 1 : 0;

        var index = Array.FindIndex(values, value => Math.Abs(value - current.Value) < 0.001);
        return values[(index + 1) % values.Length];
    }
}
