using FlightStreamDeck.Logics.Phases;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace FlightStreamDeck.Logics;

public partial class ImageLogic
{
    /// <summary>The bar at the bottom is lit when the pilot picked the phase</summary>
    public string GetPhaseImage(FlightPhase phase, bool isChosen) => GetImage(isChosen ? "SET" : "NOW", isChosen, phase.ToString().ToUpperInvariant(), icon: "clock");

    /// <summary>A NOW key with nothing to do in this phase</summary>
    public string GetEmptyImage() => cache.GetOrDraw("empty", () =>
    {
        using var img = new Image<Rgba32>(SIZE, SIZE, Color.Black);
        return img.ToBase64PNG();
    });
}
