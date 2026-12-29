using FlightStreamDeck.Logics.Actions;
using System;
using System.Linq;

namespace FlightStreamDeck.Logics.Tests;

[TestClass]
public class IconLibraryTests
{
    [TestMethod]
    [DataRow("LANDING_LIGHTS_TOGGLE", "landing")]
    [DataRow("TOGGLE_NAV_LIGHTS", "navlight")]
    [DataRow("AP_NAV1_HOLD", "nav")]
    [DataRow("AP_MASTER", "ap")]
    [DataRow("YAW_DAMPER_TOGGLE", "yaw")]
    [DataRow("FLAPS_INCR", "flapsdown")]
    [DataRow("ANTI_ICE_TOGGLE_ENG1", "carbheat")]
    [DataRow("MobiFlight.TBM930_INERT_SEP_ON", "inertsep")]
    [DataRow("SOMETHING_ELSE", null)]
    public void GuessTest(string source, string? expected) =>
        Assert.AreEqual(expected, IconLibrary.Guess(source));

    [TestMethod]
    public void EventWinsOverVariable() =>
        Assert.AreEqual("pitot", IconLibrary.Guess("PITOT_HEAT_TOGGLE", "ELECTRICAL MASTER BATTERY"));

    [TestMethod]
    public void EveryIconDraws()
    {
        var images = new ImageLogic();
        Assert.IsTrue(IconLibrary.Names.Count() > 50);
        var blank = images.GetImage("", false);
        foreach (var name in IconLibrary.Names)
        {
            Assert.AreNotEqual(blank, images.GetImage("", false, icon: name), name);
        }
    }

    [TestMethod]
    public void OddInputsDoNotThrow()
    {
        var images = new ImageLogic();
        images.GetImage(null!, true, "123456789012345678901234567890", fontSize: 200, icon: "no such icon");
        images.GetImage("A VERY LONG HEADER INDEED", false, imageOffBytes: [1, 2, 3]);
        images.GetNavComImage(null!, true, null!, null!);
        images.GetGenericGaugeImage(null!, double.NaN, 5, 5, null, "F0");
        images.GetGenericGaugeImage("X", double.PositiveInfinity, 0, 1, null, "F0", "1");
        images.GetCustomGaugeImage("L", null!, double.NaN, 0, 10, 0, "F0", true, ["", "abc", "500:red", "-5:blue"], 0, 0, true, true, true);
        images.GetWindImage(-3000.4, 0, 5000, true);
    }

    [TestMethod]
    public void IconSettingKeepsItsName()
    {
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(new GenericToggleSettings { Icon = "gear" });
        StringAssert.Contains(json, "\"Icon\":\"gear\"");
    }
}
