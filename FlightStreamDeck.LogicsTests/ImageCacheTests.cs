namespace FlightStreamDeck.Logics.Tests;

[TestClass]
public class ImageCacheTests
{
    [TestMethod]
    public void DrawsOnceForTheSameLook()
    {
        var images = new ImageLogic();
        Assert.AreSame(images.GetImage("ALT", false, "6500"), images.GetImage("ALT", false, "6500"));
        Assert.AreNotEqual(images.GetImage("ALT", false, "6500"), images.GetImage("ALT", false, "6501"));
        Assert.AreNotEqual(images.GetImage("ALT", false, "6500"), images.GetImage("ALT", true, "6500"));
    }

    [TestMethod]
    public void GaugeRedrawsOnlyWhenItWouldLookDifferent()
    {
        var images = new ImageLogic();
        Assert.AreSame(images.GetGenericGaugeImage("TRQ", 88.001, 0, 100, null, "F0"), images.GetGenericGaugeImage("TRQ", 88.002, 0, 100, null, "F0"));
        Assert.AreNotEqual(images.GetGenericGaugeImage("TRQ", 88, 0, 100, null, "F0"), images.GetGenericGaugeImage("TRQ", 89, 0, 100, null, "F0"));
    }

    [TestMethod]
    public void ForgetsTheOldestPicture()
    {
        var cache = new ImageCache(2);
        string Draw(int n) => cache.GetOrDraw(n, () => n.ToString());
        Draw(1); Draw(2); Draw(1); Draw(3);
        Assert.AreEqual(3, cache.Misses);
        Draw(1);
        Assert.AreEqual(3, cache.Misses, "1 was used more recently than 2");
        Draw(2);
        Assert.AreEqual(4, cache.Misses);
    }
}
