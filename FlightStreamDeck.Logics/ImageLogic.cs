using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Memory;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;

namespace FlightStreamDeck.Logics;

public interface IImageLogic
{
    string GetImage(string text, bool active, string? value = null, int? fontSize = null, string? imageOnFilePath = null, byte[]? imageOnBytes = null, string? imageOffFilePath = null, byte[]? imageOffBytes = null, bool highResolution = false, string? icon = null, bool hasState = true);
    string GetAdjustImage(string text, bool increase);
    string GetNumberImage(int number);
    string GetNavComImage(string type, bool dependant, string value1, string value2, bool showMainOnly = false, string? imageOnFilePath = null, byte[]? imageOnBytes = null, bool highResolution = false);
    public string GetHorizonImage(double pitchInDegrees, double rollInDegrees);
    public string GetGenericGaugeImage(string text, double value, double min, double max, int? fontSize, string valueFormat, string? subValueText = null);
    public string GetCustomGaugeImage(string textTop, string textBottom, double valueTop, double valueBottom, double min, double max, string valueFormat, bool horizontal, string[] chartSplits, int chartWidth, float chevronSize, bool absoluteValueText, bool hideHeaderTop, bool hideHeaderBottom);
    public string GetWindImage(double windDirectionInDegrees, double windVelocity, double headingInDegrees, bool relative);
    string GetRunwayImage(Runways.RunwayView view, string? type, int column);
    string GetReportImage(Reports.ReportState state);
    string GetReplayImage(Replays.ReplayKey key, ReplayStatus status, string? header = null);
    string GetPlaneImage(string? label, bool isKnown);
    string GetPhaseImage(Phases.FlightPhase phase, bool isChosen);
    string GetEmptyImage();
}

/// <summary>
/// Draws every key at 144x144. Stream Deck scales that down for 72x72 keys, which gives smoother
/// edges than drawing at 72 directly.
/// Colours follow glass cockpit habits: green is active, cyan is a selected value, white is a
/// reading, amber is caution and red is a limit.
/// </summary>
public partial class ImageLogic : IImageLogic
{
    private const int SIZE = 144;
    private const float HALF = SIZE / 2f;
    private const float MAX_TEXT = SIZE - 16;

    private static readonly Color TileTop = Color.ParseHex("#1E2731");
    private static readonly Color TileBottom = Color.ParseHex("#10161D");
    private static readonly Color ActiveTop = Color.ParseHex("#14503A");
    private static readonly Color ActiveBottom = Color.ParseHex("#0A2B20");
    private static readonly Color AlertTop = Color.ParseHex("#5A4210");
    private static readonly Color AlertBottom = Color.ParseHex("#2E2108");
    private static readonly Color Track = Color.ParseHex("#33414F");
    private static readonly Color Muted = Color.ParseHex("#9DB0C2");
    private static readonly Color White = Color.ParseHex("#F2F6FA");
    private static readonly Color Green = Color.ParseHex("#4BE38F");
    private static readonly Color Cyan = Color.ParseHex("#55D6F2");
    private static readonly Color Amber = Color.ParseHex("#FFC24A");
    private static readonly Color Red = Color.ParseHex("#FF5F57");

    /// <summary>Things you should notice when they are on, so they light amber and not green.</summary>
    private static readonly string[] alertIcons = ["brake", "warning", "caution", "starter", "pause", "cover", "chock", "live"];

    private static readonly FontFamily textFamily;

    /// <summary>
    /// Finished pictures by everything that affects how they look. Readings change many times a second
    /// by less than a key shows, and pages are opened again and again, so most requests end here.
    /// </summary>
    private readonly ImageCache cache = new(256);

    static ImageLogic()
    {
        // A key needs 80 KB while it is drawn. The default would hold on to far more than that.
        Configuration.Default.MemoryAllocator = MemoryAllocator.Create(new MemoryAllocatorOptions { MaximumPoolSizeMegabytes = 8 });

        var fonts = new FontCollection();
        using var text = IconLibrary.Open("B612-Bold.ttf");
        textFamily = fonts.Add(text);
    }

    /// <summary>
    /// NOTE: either filePath or bytes should be set at the same time
    /// </summary>
    /// <returns>Base64 image data</returns>
    public string GetImage(string text, bool active, string? value = null,
        int? fontSize = null,
        string? imageOnFilePath = null, byte[]? imageOnBytes = null,
        string? imageOffFilePath = null, byte[]? imageOffBytes = null,
        bool highResolution = false, string? icon = null, bool hasState = true)
    {
        var customBytes = active ? imageOnBytes : imageOffBytes;
        var customPath = active ? imageOnFilePath : imageOffFilePath;
        return cache.GetOrDraw((text, active, value, fontSize, CustomImageKey(customBytes, customPath), icon, hasState), () =>
            DrawImage(text, active, value, fontSize, customPath, customBytes, icon, hasState));
    }

    private string DrawImage(string text, bool active, string? value, int? fontSize, string? customPath, byte[]? customBytes, string? icon, bool hasState)
    {
        // Custom images keep their original layout, because they were made to sit behind it.
        using var custom = LoadCustomImage(customBytes, customPath);
        if (custom != null)
        {
            custom.Mutate(ctx =>
            {
                ctx.Resize(SIZE, SIZE);
                DrawText(ctx, text, textFamily, 30, White, HALF, 48);
                DrawText(ctx, value, textFamily, (fontSize ?? 15) * 2, active ? Amber : White, HALF, 112);
            });
            return custom.ToBase64PNG();
        }

        if (!hasState && string.IsNullOrEmpty(value) && (icon == "plus" || icon == "minus"))
        {
            return GetAdjustImage(text, icon == "plus");
        }

        var alert = active && icon != null && alertIcons.Contains(icon);
        var accent = alert ? Amber : Green;
        var shape = IconLibrary.Get(icon);
        var hasText = !string.IsNullOrWhiteSpace(text);

        using var img = CreateTile(active, alert);
        img.Mutate(ctx =>
        {
            if (!string.IsNullOrEmpty(value))
            {
                if (shape != null && hasText)
                {
                    // Small icon beside the header, centred as a pair
                    const float iconSize = 28, gap = 6;
                    var font = Fit(text, textFamily, 26, MAX_TEXT - iconSize - gap);
                    var width = TextMeasurer.MeasureAdvance(text, new TextOptions(font)).Width;
                    var left = HALF - (iconSize + gap + width) / 2;
                    DrawIcon(ctx, shape, iconSize, active ? accent : Muted, left + iconSize / 2, 34);
                    DrawText(ctx, text, textFamily, font.Size, active ? accent : White, left + iconSize + gap + width / 2, 34);
                }
                else if (shape != null)
                {
                    DrawIcon(ctx, shape, 40, active ? accent : Muted, HALF, 34);
                }
                else
                {
                    DrawText(ctx, text, textFamily, 28, active ? accent : White, HALF, 34);
                }
                DrawText(ctx, value, textFamily, fontSize * 2 ?? 46, hasState ? Cyan : White, HALF, 82);
            }
            else if (shape != null)
            {
                DrawIcon(ctx, shape, hasText ? 62 : 80, active ? accent : Muted, HALF, hasText ? 47 : 64);
                DrawText(ctx, text, textFamily, 27, active ? accent : White, HALF, 98);
            }
            else
            {
                DrawText(ctx, text, textFamily, 42, active ? accent : White, HALF, 66);
            }

            if (hasState)
            {
                ctx.Fill(active ? accent : Track, Pill(HALF - 24, 122, 48, 7));
            }
        });

        return img.ToBase64PNG();
    }

    /// <summary>Key that raises or lowers a value, e.g. HDG +</summary>
    public string GetAdjustImage(string text, bool increase) => cache.GetOrDraw((text, increase), () => DrawAdjustImage(text, increase));

    private static string DrawAdjustImage(string text, bool increase)
    {
        using var img = CreateTile(false);
        img.Mutate(ctx =>
        {
            var hasText = !string.IsNullOrWhiteSpace(text);
            DrawText(ctx, text, textFamily, 27, Muted, HALF, 36);
            DrawIcon(ctx, IconLibrary.Get(increase ? "plus" : "minus"), 82, White, HALF, hasText ? 88 : HALF);
        });
        return img.ToBase64PNG();
    }

    /// <returns>Base64 image data</returns>
    public string GetNumberImage(int number) => cache.GetOrDraw(number, () => DrawNumberImage(number));

    private static string DrawNumberImage(int number)
    {
        using var img = CreateTile(false);
        img.Mutate(ctx => DrawText(ctx, number.ToString(), textFamily, 76, White, HALF, HALF));
        return img.ToBase64PNG();
    }

    public string GetNavComImage(
        string type, bool dependant, string value1, string value2, bool showMainOnly = false,
        string? imageFilePath = null, byte[]? imageBytes = null,
        bool highResolution = false) =>
        cache.GetOrDraw((type, dependant, value1, value2, showMainOnly, CustomImageKey(imageBytes, imageFilePath)), () =>
            DrawNavComImage(type, dependant, value1, value2, showMainOnly, imageFilePath, imageBytes));

    private static string DrawNavComImage(string type, bool dependant, string value1, string value2, bool showMainOnly, string? imageFilePath, byte[]? imageBytes)
    {
        using var custom = LoadCustomImage(imageBytes, imageFilePath);
        using var img = custom ?? CreateTile(false);

        img.Mutate(ctx =>
        {
            if (custom != null) ctx.Resize(SIZE, SIZE);

            DrawText(ctx, type, textFamily, 25, dependant ? White : Muted, HALF, 28);

            var single = showMainOnly || string.IsNullOrWhiteSpace(value1) || string.IsNullOrWhiteSpace(value2);
            if (single)
            {
                // Transponder, or the entry shown while typing on the numpad
                var value = string.IsNullOrWhiteSpace(value1) ? value2 : value1;
                DrawText(ctx, value, textFamily, 46, dependant ? (string.IsNullOrWhiteSpace(value1) ? Cyan : Green) : Muted, HALF, 84);
            }
            else
            {
                DrawText(ctx, value1, textFamily, 34, dependant ? Green : Muted, HALF, 66);
                ctx.Fill(Track, new RectangleF(20, 87, SIZE - 40, 2));
                DrawText(ctx, value2, textFamily, 30, dependant ? Cyan : Muted, HALF, 110);
            }
        });

        return img.ToBase64PNG();
    }

    public string GetHorizonImage(double pitchInDegrees, double rollInDegrees)
    {
        // A quarter of a degree of pitch is one pixel, and so is half a degree of roll at the edge of the key
        var pitch = Math.Round(pitchInDegrees * 4) / 4;
        var roll = Math.Round(rollInDegrees * 2) / 2;
        return cache.GetOrDraw((pitch, roll), () => DrawHorizonImage(pitch, roll));
    }

    private static string DrawHorizonImage(double pitchInDegrees, double rollInDegrees)
    {
        const float pixelsPerDegree = 4;
        // Positive pitch is nose down in SimConnect, which moves the horizon up.
        // Keep a sliver of ground or sky in view at extreme attitudes.
        var offset = (float)Math.Clamp(-pitchInDegrees * pixelsPerDegree, -HALF + 14, HALF - 14);
        var ladder = (float)(-pitchInDegrees * pixelsPerDegree);
        var roll = Matrix3x2.CreateRotation((float)(rollInDegrees % 360 * Math.PI / 180), new Vector2(HALF, HALF));

        using var img = new Image<Rgba32>(SIZE, SIZE, Color.Black);
        img.Mutate(root => root.Clip(Tile(), ctx =>
        {
            ctx.Fill(Color.ParseHex("#2F8FD8"));
            ctx.Fill(Color.ParseHex("#7A4E2B"), new RectangularPolygon(-SIZE, HALF + offset, SIZE * 3, SIZE * 3).Transform(roll));
            ctx.Fill(White, new RectangularPolygon(-SIZE, HALF + offset - 1.5f, SIZE * 3, 3).Transform(roll));

            for (var degrees = -30; degrees <= 30; degrees += 5)
            {
                var y = HALF + ladder - degrees * pixelsPerDegree;
                if (degrees == 0 || Math.Abs(y - HALF) > 50) continue;
                var width = degrees % 10 == 0 ? 44 : 22;
                ctx.Fill(White.WithAlpha(0.85f), new RectangularPolygon(HALF - width / 2f, y - 1, width, 2.5f).Transform(roll));
            }

            // Roll pointer against a fixed mark
            ctx.Fill(White, new Polygon(new LinearLineSegment(new PointF(HALF, 22), new PointF(HALF - 8, 35), new PointF(HALF + 8, 35))).Transform(roll));
            ctx.Fill(Amber, new Polygon(new LinearLineSegment(new PointF(HALF, 20), new PointF(HALF - 8, 7), new PointF(HALF + 8, 7))));

            // Aircraft symbol
            ctx.Fill(Color.Black, Pill(16, HALF - 5.5f, 42, 11));
            ctx.Fill(Color.Black, Pill(SIZE - 58, HALF - 5.5f, 42, 11));
            ctx.Fill(Color.Black, new EllipsePolygon(HALF, HALF, 8));
            ctx.Fill(Amber, Pill(18, HALF - 3.5f, 38, 7));
            ctx.Fill(Amber, Pill(SIZE - 56, HALF - 3.5f, 38, 7));
            ctx.Fill(Amber, new EllipsePolygon(HALF, HALF, 6));
        }));

        return img.ToBase64PNG();
    }

    public string GetWindImage(double windDirectionInDegrees, double windVelocity, double headingInDegrees, bool relative)
    {
        var direction = ((int)Math.Round(windDirectionInDegrees) % 360 + 360) % 360;
        // Two degrees moves the tip of the arrow by one pixel
        var angle = Math.Round((relative ? windDirectionInDegrees - headingInDegrees : windDirectionInDegrees) / 2) * 2;
        var speed = Convert.ToInt32(windVelocity).ToString();
        return cache.GetOrDraw((direction, angle, speed, relative), () => DrawWindImage(direction, angle, speed, relative));
    }

    private static string DrawWindImage(int direction, double angle, string speed, bool relative)
    {
        using var img = CreateTile(false);
        img.Mutate(ctx =>
        {
            // Text down the left, so it never sits under the arrow
            DrawText(ctx, speed, textFamily, 46, White, 38, 40, 54);
            DrawText(ctx, "KT", textFamily, 22, Muted, 40, 74);
            DrawText(ctx, direction.ToString("000") + "°", textFamily, 30, Cyan, 44, 112, 76);

            var centre = new Vector2(104, 52);
            ctx.Draw(Track, 4, new EllipsePolygon(centre.X, centre.Y, 30));
            // Points the way the wind is blowing: a north wind points down
            var arrow = new Polygon(new LinearLineSegment(
                new PointF(centre.X, centre.Y + 26), new PointF(centre.X - 16, centre.Y - 20),
                new PointF(centre.X, centre.Y - 10), new PointF(centre.X + 16, centre.Y - 20)));
            ctx.Fill(Cyan, arrow.Transform(Matrix3x2.CreateRotation((float)(angle * Math.PI / 180), centre)));

            if (relative)
            {
                DrawIcon(ctx, IconLibrary.Get("c152"), 26, Muted, 108, 112);
            }
            else
            {
                DrawText(ctx, "N", textFamily, 22, Muted, 108, 112);
            }
        });

        return img.ToBase64PNG();
    }

    public string GetGenericGaugeImage(string text, double value, double min, double max, int? fontSize, string valueFormat, string? subValueText = null)
    {
        var range = max - min;
        if (range <= 0) range = 1;
        var ratio = (float)Math.Clamp((value - min) / range, 0, 1);
        if (float.IsNaN(ratio)) ratio = 0;
        var over = value > max;

        // The arc is about 264 pixels long, so finer steps than that cannot be seen
        ratio = MathF.Round(ratio * 264) / 264;
        var valueText = value.ToString(valueFormat);
        return cache.GetOrDraw((text, valueText, ratio, over, fontSize, subValueText), () => DrawGaugeImage(text, valueText, ratio, over, fontSize, subValueText));
    }

    private static string DrawGaugeImage(string text, string valueText, float ratio, bool over, int? fontSize, string? subValueText)
    {
        const float start = 135, sweep = 270, radius = 56;

        using var img = CreateTile(false);
        img.Mutate(ctx =>
        {
            DrawArc(ctx, Track, radius, start, sweep);
            if (ratio > 0.004f) DrawArc(ctx, over ? Red : Cyan, radius, start, sweep * ratio);

            var hasSub = !string.IsNullOrWhiteSpace(subValueText);
            DrawText(ctx, valueText, textFamily, fontSize * 2 ?? 42, over ? Red : White, HALF, hasSub ? 58 : 70, 88);
            if (hasSub) DrawText(ctx, subValueText, textFamily, 24, Muted, HALF, 88, 74);
            DrawText(ctx, text, textFamily, 25, Muted, HALF, 122, 76);
        });

        return img.ToBase64PNG();
    }

    public string GetCustomGaugeImage(string textTop, string textBottom, double valueTop, double valueBottom, double min, double max, string valueFormat, bool horizontal, string[] splitGauge, int chartWidth, float chevronSize, bool displayAbsoluteValue, bool hideHeaderTop, bool hideHeaderBottom)
    {
        if (max < min)
        {
            // Swap max and min
            (min, max) = (max, min);
        }

        var range = max - min;
        range = range == 0 ? 1 : range;

        // The bar is 112 pixels long, so a pointer has that many places to be
        double Place(double value) => Math.Round(Math.Clamp((value - min) / range, 0, 1) * 112);
        string Text(double value) => (displayAbsoluteValue ? Math.Abs(value) : value).ToString(valueFormat);
        var look = (textTop, textBottom, Text(valueTop), Text(valueBottom), Place(valueTop), Place(valueBottom), InRange(valueTop), InRange(valueBottom));
        return cache.GetOrDraw((look, horizontal, string.Join(',', splitGauge), chartWidth, chevronSize, hideHeaderTop, hideHeaderBottom), Draw);

        bool InRange(double value) => value >= min && value <= max;

        string Draw()
        {
        using var img = CreateTile(false);
        img.Mutate(ctx =>
        {
            const float left = 16, width = SIZE - left * 2;
            var height = Math.Clamp(chartWidth, 4, 20);

            //0 = critical : Red
            //1 = warning : Yellow
            //2 = nominal : Green
            Color[] colors = [Red, Amber, Green];
            var x = left;
            var colorSentinel = 0;

            ctx.Fill(Track, new RectangleF(left, HALF - height / 2f, width, height));
            foreach (var pct in splitGauge)
            {
                var split = pct.Split(':');
                if (!float.TryParse(split[0], out var percent)) continue;

                Color? color = null;
                if (split.Length > 1 && split[1] != string.Empty)
                {
                    color = GetNamedColor(split[1]);
                }
                else if (colorSentinel < colors.Length)
                {
                    color = colors[colorSentinel++];
                }

                var step = Math.Min(percent / 100f * width, left + width - x);
                if (step <= 0) continue;
                if (color != null) ctx.Fill(color.Value, new RectangleF(x, HALF - height / 2f, step, height));
                x += step;
            }

            DrawPointer(ctx, true, textTop, valueTop, hideHeaderTop);
            DrawPointer(ctx, false, textBottom, valueBottom, hideHeaderBottom);

            void DrawPointer(IImageProcessingContext ctx, bool top, string label, double value, bool hideHeader)
            {
                if (string.IsNullOrEmpty(label)) return;
                var inRange = InRange(value);
                if (hideHeader && !inRange) return;

                var ratio = (float)Math.Clamp((value - min) / range, 0, 1);
                if (float.IsNaN(ratio)) ratio = 0;
                var px = left + ratio * width;
                var direction = top ? -1 : 1;
                var tip = HALF + direction * (height / 2f - 2);
                var size = 7 + Math.Clamp(chevronSize, 1, 6);
                ctx.Fill(White, new Polygon(new LinearLineSegment(
                    new PointF(px, tip),
                    new PointF(px - size, tip + direction * size * 1.6f),
                    new PointF(px + size, tip + direction * size * 1.6f))));

                var y = HALF + direction * 48;
                var text = Text(value);
                if (string.IsNullOrWhiteSpace(label))
                {
                    DrawText(ctx, text, textFamily, 32, inRange ? White : Red, HALF, y);
                }
                else
                {
                    DrawText(ctx, label.Trim(), textFamily, 25, Muted, 32, y, 36);
                    DrawText(ctx, text, textFamily, 32, inRange ? White : Red, 92, y, 78);
                }
            }

            if (!horizontal) ctx.Rotate(-90);
        });

        return img.ToBase64PNG();
        }
    }

    #region Drawing

    private static readonly DrawingOptions filled = new() { ShapeOptions = new ShapeOptions { IntersectionRule = IntersectionRule.NonZero } };

    private static IPath Tile() => RoundedRectangle(2, 2, SIZE - 4, SIZE - 4, 22);

    private static readonly Image<Rgba32> offTile = DrawTile(false, false), onTile = DrawTile(true, false), alertTile = DrawTile(true, true);

    private static Image<Rgba32> CreateTile(bool active, bool alert = false) => (!active ? offTile : alert ? alertTile : onTile).Clone();

    private static Image<Rgba32> DrawTile(bool active, bool alert)
    {
        var img = new Image<Rgba32>(SIZE, SIZE, Color.Black);
        var top = !active ? TileTop : alert ? AlertTop : ActiveTop;
        var bottom = !active ? TileBottom : alert ? AlertBottom : ActiveBottom;
        var brush = new LinearGradientBrush(new PointF(0, 0), new PointF(0, SIZE), GradientRepetitionMode.None,
            new ColorStop(0, top), new ColorStop(1, bottom));
        img.Mutate(ctx => ctx.Fill(brush, Tile()));
        return img;
    }

    private static IPath Pill(float x, float y, float width, float height) => RoundedRectangle(x, y, width, height, height / 2);

    private static IPath RoundedRectangle(float x, float y, float width, float height, float radius)
    {
        var builder = new PathBuilder();
        builder.AddArc(new PointF(x + radius, y + radius), radius, radius, 0, 180, 90);
        builder.AddArc(new PointF(x + width - radius, y + radius), radius, radius, 0, 270, 90);
        builder.AddArc(new PointF(x + width - radius, y + height - radius), radius, radius, 0, 0, 90);
        builder.AddArc(new PointF(x + radius, y + height - radius), radius, radius, 0, 90, 90);
        builder.CloseFigure();
        return builder.Build();
    }

    private static void DrawArc(IImageProcessingContext ctx, Color color, float radius, float start, float sweep)
    {
        var arc = new PathBuilder().AddArc(new PointF(HALF, HALF), radius, radius, 0, start, sweep).Build();
        ctx.Draw(new SolidPen(new PenOptions(color, 11) { EndCapStyle = EndCapStyle.Round }), arc);
    }

    private static void DrawIcon(IImageProcessingContext ctx, IPath? icon, float size, Color color, float x, float y)
    {
        if (icon == null) return;
        var matrix = Matrix3x2.CreateScale(size / 24f) * Matrix3x2.CreateTranslation(x - size / 2, y - size / 2);
        ctx.Fill(filled, color, icon.Transform(matrix));
    }

    /// <summary>Largest font up to the given size that keeps the text inside the width</summary>
    private static Font Fit(string text, FontFamily family, float size, float maxWidth)
    {
        var font = family.CreateFont(size, FontStyle.Bold);
        var width = TextMeasurer.MeasureAdvance(text, new TextOptions(font)).Width;
        return width <= maxWidth ? font : family.CreateFont(size * maxWidth / width, FontStyle.Bold);
    }

    private static void DrawText(IImageProcessingContext ctx, string? text, FontFamily family, float size, Color color, float x, float y, float maxWidth = MAX_TEXT)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var font = Fit(text, family, size, maxWidth);
        // Filling the outlines gives the same letters as DrawText in less than half the time
        ctx.Fill(filled, color, TextBuilder.GenerateGlyphs(text, new TextOptions(font)
        {
            Origin = new PointF(x, y),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        }));
    }

    private static Color GetNamedColor(string name)
    {
        switch (name.Trim().ToLowerInvariant())
        {
            case "red": return Red;
            case "yellow": return Amber;
            case "green": return Green;
            default:
                var color = System.Drawing.Color.FromName(name.Trim());
                return Color.FromRgb(color.R, color.G, color.B);
        }
    }

    /// <summary>Changes when the picture does, including when a linked file is saved again</summary>
    private static string? CustomImageKey(byte[]? imageBytes, string? imageFilePath)
    {
        if (imageBytes != null && imageBytes.Length > 0) return Convert.ToHexString(SHA1.HashData(imageBytes));
        if (string.IsNullOrEmpty(imageFilePath) || !File.Exists(imageFilePath)) return null;
        return imageFilePath + File.GetLastWriteTimeUtc(imageFilePath).Ticks;
    }

    private static Image? LoadCustomImage(byte[]? imageBytes, string? imageFilePath)
    {
        try
        {
            if (imageBytes != null && imageBytes.Length > 0) return Image.Load(imageBytes);
            if (!string.IsNullOrEmpty(imageFilePath) && File.Exists(imageFilePath)) return Image.Load(imageFilePath);
        }
        catch (ImageFormatException)
        {
            // Let it fall through to the drawn button
        }
        return null;
    }

    #endregion
}
