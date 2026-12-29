namespace FlightStreamDeck.Logics;

public partial class ImageLogic
{
    /// <summary>The aircraft whose pages this key opens. OTHER is one without pages of its own.</summary>
    public string GetPlaneImage(string? label, bool isKnown) =>
        GetImage("MY PLANE", false, label ?? (isKnown ? "OTHER" : null), icon: "plane", hasState: false);
}
