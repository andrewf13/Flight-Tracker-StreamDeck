using FlightStreamDeck.Logics.Reports;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System.Collections.Generic;

namespace FlightStreamDeck.Logics;

public partial class ImageLogic
{
    public string GetReportImage(ReportState state) => state.Stage switch
    {
        ReportStage.Sending => GetImage("SENDING", false, "...", icon: "bug", hasState: false),
        ReportStage.Waiting when state.Code is { Count: > 0 } code => cache.GetOrDraw(state.Url!, () => DrawCode(code)),
        ReportStage.Sent => GetImage("SENT", true, $"#{state.Number}", icon: "bug"),
        ReportStage.Failed => GetImage("TRY AGAIN", true, icon: "warning"),
        _ => GetImage("REPORT", false, icon: "bug", hasState: false)
    };

    /// <summary>
    /// A QR code. Its squares are an even number of pixels, so they stay sharp when Stream Deck halves
    /// the picture for a 72 pixel key. The white border is what lets a phone find it.
    /// </summary>
    private static string DrawCode(IReadOnlyList<string> code)
    {
        var square = SIZE / (code.Count + 6) / 2 * 2;
        var start = (SIZE - square * code.Count) / 2;
        using var img = new Image<Rgba32>(SIZE, SIZE, Color.White);
        img.ProcessPixelRows(rows =>
        {
            for (var y = 0; y < square * code.Count; y++)
            {
                var row = rows.GetRowSpan(start + y);
                for (var x = 0; x < square * code.Count; x++) if (code[y / square][x / square] == '1') row[start + x] = Color.Black;
            }
        });
        return img.ToBase64PNG();
    }
}
