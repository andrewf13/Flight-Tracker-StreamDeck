using FlightStreamDeck.Logics.Actions;
using FlightStreamDeck.Logics.Planes;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace FlightStreamDeck.Logics.Tests;

[TestClass]
public class PlaneTests
{
    [DataTestMethod]
    [DataRow("Asobo C152 | Cessna 152 | TT:ATCCOM.ATC_NAME CESSNA.0.text | TT:ATCCOM.AC_MODEL C152.0.text", "Cessna-152")]
    [DataRow("Asobo C152 Aerobat | Cessna 152 Aerobat", "Cessna-152-Aerobat")]
    [DataRow("Asobo TBM930 | TBM 930 Asobo", "Daher-TBM-930")]
    [DataRow("microsoft-tbm930 | Daher TBM 930", "Daher-TBM-930")]
    [DataRow("Asobo A320 NEO | Airbus A320 Neo Asobo", "Airbus-A320neo")]
    [DataRow("FlyByWire A320 NEO | Airbus A320 Neo FlyByWire", "Airbus-A32NX-FlyByWire")]
    [DataRow("FNX 320 IAE | FenixA320 IAE Qantas | A320", "Airbus-A319-A320-and-A321-Fenix")]
    [DataRow("FlyByWire A380 842 | Airbus A380-842 FlyByWire", "Airbus-A380X-FlyByWire")]
    [DataRow("inibuilds-aircraft-a350 | A350-900 iniBuilds", "Airbus-A350-iniBuilds")]
    [DataRow("PMDG 737-800 | PMDG 737-800 Virgin Australia", "Boeing-737-PMDG")]
    [DataRow("Asobo B737 MAX | Boeing 737 Max 8", "Boeing-737-MAX-8")]
    [DataRow("Asobo B747 8i | Boeing 747-8i Asobo", "Boeing-747-8i")]
    [DataRow("Asobo B787 10 | Boeing 787-10 Singapore Airlines", "Boeing-787-10-Dreamliner")]
    [DataRow("Headwind A330neo | Airbus A330-900neo", "Airbus-A330-900neo-Headwind")]
    [DataRow("Asobo Savage Shock Ultra | Zlin Savage Shock Ultra", "Zlin-Savage-Shock-Ultra")]
    [DataRow("ATR 72-600 | A72F", "ATR-72-600")]
    [DataRow("Latécoère 631", "Latecoere-631")]
    [DataRow("A2A Aerostar 600 | PA-60 Aerostar", null)]
    [DataRow("Something AC1520", null)]
    [DataRow("", null)]
    [DataRow(null, null)]
    public void FindsThePagesForAnAircraft(string text, string file) => Assert.AreEqual(file, PlaneList.Find(text)?.File);

    [TestMethod]
    public void EveryPlaneFindsItself()
    {
        foreach (var plane in PlaneList.All)
        {
            Assert.IsTrue(plane.Label.Length <= 10, plane.Label);
            foreach (var match in plane.Match) Assert.AreEqual(plane, PlaneList.Find(match.Replace('+', ' ')), match);
        }
    }

    [TestMethod]
    public void EveryPlaneComesWithThePlugin()
    {
        var root = Path.GetFullPath(Path.Combine(Here(), "../.."));
        var manifest = JObject.Parse(File.ReadAllText(Path.Combine(root, "FlightStreamDeck.AddOn/manifest.json")));
        var profiles = manifest["Profiles"].Where(o => o.Value<string>("Name").StartsWith(PlaneList.Folder)).ToList();
        CollectionAssert.AreEquivalent(PlaneList.All.Select(o => o.Profile).Append(PlaneList.Home).ToList(), profiles.Select(o => o.Value<string>("Name")).ToList());
        foreach (var profile in profiles)
        {
            var name = profile.Value<string>("Name");
            Assert.IsTrue(File.Exists(Path.Combine(root, "docs/profiles", Path.GetFileName(name) + ".streamDeckProfile")), name);
            // More than one would ask the user more than one question when the plugin is installed
            Assert.AreEqual(name == PlaneList.Home, profile.Value<bool>("AutoInstall"), name);
        }

        static string Here([CallerFilePath] string path = "") => path;
    }
}
