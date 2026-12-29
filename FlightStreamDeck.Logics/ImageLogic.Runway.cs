using FlightStreamDeck.Logics.Runways;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Processing;
using System;
using System.Globalization;
using System.Numerics;

namespace FlightStreamDeck.Logics;

/// <summary>
/// The runway, drawn as one wide picture that five keys share. The space between keys counts as part
/// of the picture, so lines carry on straight from one key to the next.
/// </summary>
public partial class ImageLogic
{
    private const float PITCH = 160, WIDE = PITCH * 4 + SIZE, MIDDLE = 60;
    private const float ThresholdX = PITCH * 4 + 10, FarX = 0;
    private const float WedgeHalf = 51;

    private static readonly Color Tarmac = Color.ParseHex("#46525E");

    public string GetRunwayImage(RunwayView view, string? type, int column)
    {
        var onRunway = view.Phase == RunwayPhase.OnRunway;
        string Number(double value) => value.ToString("0", CultureInfo.InvariantCulture);
        switch (type)
        {
            case "Runway":
                return GetImage("RUNWAY", view.Locked, view.Runway?.Name ?? "--", icon: "landing", hasState: true);
            case "Distance":
                return onRunway ? GetImage("LEFT FT", false, Number(Math.Round(view.Remaining / 100) * 100), icon: "nav", hasState: false)
                    : GetImage("DIST", false, view.Runway == null ? "--" : (view.Distance / RunwayEnd.FeetPerMile).ToString("0.0", CultureInfo.InvariantCulture), icon: "nav", hasState: false);
            case "Height":
                return GetImage("HEIGHT", false, view.Runway == null ? "--" : Number(Math.Round(view.Height / 10) * 10), icon: "altitude", hasState: false);
            case "Time":
                return onRunway ? GetImage("GS", false, Number(view.GroundSpeed), icon: "speed", hasState: false)
                    : GetImage("TO GO", false, view.Time is { TotalMinutes: < 60 } time ? time.ToString(@"m\:ss", CultureInfo.InvariantCulture) : "--", icon: "clock", hasState: false);
            case "Wind":
                var knots = Math.Round(Math.Abs(view.Crosswind));
                return GetImage("XWIND", false, view.Runway == null ? "--" : knots == 0 ? "0" : $"{Number(knots)} {(view.Crosswind > 0 ? "R" : "L")}", icon: "wind", hasState: false);
        }

        // A new key needs no setting: its column says which part it is
        var part = type is { Length: 5 } && type.StartsWith("Part") && type[4] is >= '1' and <= '5' ? type[4] - '1' : Math.Clamp(column, 0, 4);
        var left = part * PITCH;
        if (view.Phase == RunwayPhase.None) return cache.GetOrDraw((part, "none"), () => DrawPart(left, ctx => DrawNoRunway(ctx, left, part)));

        float x, y = MIDDLE;
        // Ten miles across when far away, five when close
        var miles = view.ToThreshold > 5 * RunwayEnd.FeetPerMile ? 10 : 5;
        if (onRunway)
        {
            x = FarX + (float)Math.Clamp(view.Along / view.Runway!.Length, 0, 1) * (WIDE - FarX * 2);
            y = MIDDLE + 12 + (float)Math.Clamp(view.Right / view.Runway.Width, -.5, .5) * 60;
        }
        else
        {
            var scale = (ThresholdX - FarX) / (miles * RunwayEnd.FeetPerMile);
            x = Math.Clamp(ThresholdX - (float)(view.ToThreshold * scale), FarX + 34, WIDE - 30);
            // The edge of the wedge is 2.5 degrees off, the same as a full needle on an ILS
            var edge = miles * RunwayEnd.FeetPerMile * Math.Tan(2.5 * Math.PI / 180);
            y = MIDDLE + (float)Math.Clamp(view.Right / edge * WedgeHalf, -54, 54);
        }

        // Keys the aircraft isn't on look the same from one moment to the next, so they come from the cache
        x = MathF.Round(x);
        var here = x > left - 42 && x < left + SIZE + 42;
        (float x, float y, float turn)? plane = here ? (x, MathF.Round(y), MathF.Round((float)view.Turn / 5) * 5) : null;
        var used = onRunway ? Math.Clamp(x - left, 0, SIZE) : 0;
        var lights = part == 4 ? view.WhiteLights : null;
        var (name, opposite) = (view.Runway!.Name, view.Runway.Opposite);
        return cache.GetOrDraw((part, onRunway, onRunway ? 0 : miles, name, opposite, plane, used, lights), () => DrawPart(left, ctx =>
        {
            if (onRunway) DrawRoll(ctx, left, name, opposite, used);
            else DrawApproach(ctx, left, name, miles, lights);
            if (plane is var (px, py, turn))
            {
                var icon = IconLibrary.Get("tbm");
                if (icon != null) ctx.Fill(filled, White, icon.Transform(Matrix3x2.CreateScale(76 / 24f) * Matrix3x2.CreateTranslation(-38, -38)
                    * Matrix3x2.CreateRotation((90 + turn) * MathF.PI / 180) * Matrix3x2.CreateTranslation(px - left, py)));
            }
        }));
    }

    private static string DrawPart(float left, Action<IImageProcessingContext> draw)
    {
        using var img = CreateTile(false);
        img.Mutate(root => root.Clip(Tile(), draw));
        return img.ToBase64PNG();
    }

    private static void Bar(IImageProcessingContext ctx, Color color, float x, float y, float width, float height)
    {
        // Most of the picture is on other keys
        if (x + width < 0 || x > SIZE) return;
        ctx.Fill(color, new RectangleF(x, y, width, height));
    }

    private static void Dashes(IImageProcessingContext ctx, Color color, float left, float from, float to, float y, float height, float dash, float step)
    {
        for (var x = from; x < to; x += step) Bar(ctx, color, x - left, y - height / 2, Math.Min(dash, to - x), height);
    }

    private static void DrawNoRunway(IImageProcessingContext ctx, float left, int part)
    {
        Dashes(ctx, Track, left, FarX, WIDE - FarX, MIDDLE, 2, 9, 17);
        if (part == 2) DrawText(ctx, "NO RUNWAY", textFamily, 26, Muted, HALF, 100);
    }

    private static void DrawApproach(IImageProcessingContext ctx, float left, string name, int miles, int? lights)
    {
        if (left < ThresholdX)
        {
            ctx.Fill(Green.WithAlpha(.16f), new Polygon(new LinearLineSegment(
                new PointF(ThresholdX - left, MIDDLE), new PointF(FarX - left, MIDDLE - WedgeHalf), new PointF(FarX - left, MIDDLE + WedgeHalf))));
        }
        Dashes(ctx, Muted, left, FarX, ThresholdX, MIDDLE, 2, 9, 17);
        for (var tick = 1; tick < 5; tick++)
        {
            var x = ThresholdX - tick * (ThresholdX - FarX) / 5 - left;
            if (x < -20 || x > SIZE + 20) continue;
            Bar(ctx, Muted, x - 1.5f, MIDDLE - 7, 3, 14);
            DrawText(ctx, (tick * miles / 5).ToString(), textFamily, 26, Muted, x, 122);
        }

        var start = ThresholdX - left;
        if (start > SIZE) return;
        Bar(ctx, White, start, MIDDLE - 26, SIZE, 52);
        Bar(ctx, Tarmac, start + 2, MIDDLE - 24, SIZE, 48);
        for (var n = 0; n < 4; n++) Bar(ctx, White, start + 7, MIDDLE - 20 + n * 10.5f, 14, 8);
        DrawText(ctx, name, textFamily, 32, White, start + 56, MIDDLE, 60);
        Dashes(ctx, White, 0, start + 94, SIZE, MIDDLE, 3, 14, 24);
        for (var n = 0; lights != null && n < 4; n++) ctx.Fill(n < lights ? White : Red, new EllipsePolygon(33 + n * 26, 116, 9.5f));
    }

    private static void DrawRoll(IImageProcessingContext ctx, float left, string name, string opposite, float used)
    {
        const float top = MIDDLE - 38, height = 100, length = WIDE - FarX * 2;
        var middle = top + height / 2;
        Bar(ctx, White, FarX - left, top, length, height);
        Bar(ctx, Tarmac, FarX + 2 - left, top + 2, length - 4, height - 4);
        Bar(ctx, Amber.WithAlpha(.28f), FarX + length * .8f - left, top + 2, length * .2f - 2, height - 4);
        for (var n = 0; n < 6; n++)
        {
            Bar(ctx, White, FarX + 8 - left, top + 8 + n * 14.5f, 18, 10);
            Bar(ctx, White, FarX + length - 26 - left, top + 8 + n * 14.5f, 18, 10);
        }
        Dashes(ctx, White, left, FarX + 96, FarX + length - 96, middle, 3, 18, 34);
        if (used > 0) Bar(ctx, Cyan, Math.Max(0, FarX + 2 - left), middle - 3, used - Math.Max(0, FarX + 2 - left), 6);
        if (left == 0) DrawText(ctx, name, textFamily, 32, White, FarX + 62, middle - 28, 56);
        if (left == PITCH * 4) DrawText(ctx, opposite, textFamily, 32, White, FarX + length - 62 - left, middle - 28, 56);
    }
}
