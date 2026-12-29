using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using System;
using System.IO;

namespace FlightStreamDeck.Logics;

public static class ImageExtensions
{
    // A key is 144x144 and goes to Stream Deck on the same PC, so time matters more than size.
    // Drawn keys are flat colours, which come out smaller without a filter anyway.
    private static readonly PngEncoder encoder = new()
    {
        CompressionLevel = PngCompressionLevel.BestSpeed,
        FilterMethod = PngFilterMethod.None,
        ColorType = PngColorType.Rgb,
        SkipMetadata = true
    };

    public static string ToBase64PNG(this Image image)
    {
        using var memoryStream = new MemoryStream();
        image.Save(memoryStream, encoder);
        var base64 = Convert.ToBase64String(memoryStream.GetBuffer(), 0, (int)memoryStream.Length);

        return "data:image/png;base64, " + base64;
    }
}
