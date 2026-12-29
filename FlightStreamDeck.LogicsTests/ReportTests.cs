using FlightStreamDeck.Logics;
using FlightStreamDeck.Logics.Reports;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using SharpDeck.Connectivity;
using SharpDeck.Events.Received;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace FlightStreamDeck.LogicsTests;

[TestClass]
public class ReportTests
{
    private sealed class PretendSite : HttpMessageHandler
    {
        public string? Status = "pending", Sent;
        public bool IsDown;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (IsDown) throw new HttpRequestException("no network");
            if (request.Method == HttpMethod.Get) return Reply($$"""{"status":"{{Status}}","issue_number":12,"issue_url":"https://github.example/12"}""");
            Sent = await request.Content!.ReadAsStringAsync(token);
            return Reply("""{"url":"https://site/r/abc","status_url":"https://site/api/status?id=abc","qr":["10","01"]}""");
        }

        private static HttpResponseMessage Reply(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json) };
    }

    private readonly PretendSite site = new();
    private readonly Mock<IStreamDeckConnection> deck = new();
    private readonly string folder = Directory.CreateTempSubdirectory("logs").FullName;

    private ReportService Create(double giveUpSeconds = 10)
    {
        var sim = new Mock<IFlightConnector>();
        sim.Setup(o => o.DescribeSimAsync()).ReturnsAsync(("Sim 1.2.3", "Asobo C152"));
        var info = new RegistrationInfo { Devices = [new() { Name = "Sam's deck", Size = new() { Columns = 5, Rows = 3 } }], Plugin = new() { Version = "0.58" } };
        return new(sim.Object, deck.Object, new RegistrationParameters(["exe", "-port", "1", "-pluginUUID", "x", "-registerEvent", "x", "-info", Newtonsoft.Json.JsonConvert.SerializeObject(info)]), NullLogger<ReportService>.Instance, site, "https://site/", folder)
        { AskEvery = TimeSpan.FromMilliseconds(20), GiveUpAfter = TimeSpan.FromSeconds(giveUpSeconds) };
    }

    private static async Task Until(Func<bool> done)
    {
        for (var n = 0; n < 200 && !done(); n++) await Task.Delay(20);
        Assert.IsTrue(done(), "it never happened");
    }

    [TestMethod]
    public async Task SendsTheLogThenShowsTheIssueNumber()
    {
        File.WriteAllText(Path.Combine(folder, "flight20261229.log"), "2026-12-29 20:40:02.123 +08:00 [WRN] Event \"NOPE\" is invalid!");
        var service = Create();
        deck.Raise(o => o.KeyDown += null, null!, new ActionEventArgs<KeyPayload> { Action = "tech.flighttracker.streamdeck.generic.toggle", Payload = new() { Settings = JObject.Parse("""{"Header":"LANDING","ToggleValue":"LANDING_LIGHTS_TOGGLE"}""") } });

        Assert.AreEqual("https://site/r/abc", await service.StartAsync());
        Assert.AreEqual(ReportStage.Waiting, service.State.Stage);
        CollectionAssert.AreEqual(new[] { "10", "01" }, service.State.Code!.ToArray());

        var sent = JObject.Parse(site.Sent!);
        Assert.AreEqual("Asobo C152", (string?)sent["meta"]!["aircraft"]);
        Assert.AreEqual("5 x 3 keys", (string?)sent["meta"]!["deck"]);
        Assert.IsFalse(site.Sent!.Contains("Sam's deck"));
        using var log = new StreamReader(new GZipStream(new MemoryStream(Convert.FromBase64String((string)sent["log"]!)), CompressionMode.Decompress), Encoding.UTF8);
        var text = log.ReadToEnd();
        StringAssert.StartsWith(text, "===== last keys pressed =====\n");
        StringAssert.Contains(text, "LANDING (LANDING_LIGHTS_TOGGLE)");
        StringAssert.Contains(text, "Event \"NOPE\" is invalid!");

        site.Status = "submitted";
        await Until(() => service.State.Stage == ReportStage.Sent);
        Assert.AreEqual(12, service.State.Number);
        Assert.AreEqual("https://github.example/12", service.State.Url);
    }

    [TestMethod]
    public async Task SaysWhenItCannotSend()
    {
        var service = Create();
        site.IsDown = true;
        Assert.IsNull(await service.StartAsync());
        Assert.AreEqual(ReportStage.Failed, service.State.Stage);
        site.IsDown = false;
        Assert.IsNotNull(await service.StartAsync());
    }

    [TestMethod]
    public async Task PutsTheCodeAway()
    {
        var service = Create();
        await service.StartAsync();
        service.Cancel();
        site.Status = "submitted";
        await Task.Delay(100);
        Assert.AreEqual(ReportStage.Ready, service.State.Stage);

        site.Status = "pending";
        service = Create(giveUpSeconds: .1);
        await service.StartAsync();
        await Until(() => service.State.Stage == ReportStage.Ready);
    }

    [TestMethod]
    public void TakesOutWhoAndWhereYouAre()
    {
        var clean = ReportText.Clean("""
            Cannot load C:\Users\Sam Smith\AppData\x.png and c:/users/sam/y.png
            Receive flight plan C:\Plans\Perth to Broome.pln
            sam@example.com 192.168.1.20 on SAMS-PC, version 1.4.20.0
            Samson is not Sam
            """, "sam", "SAMS-PC");
        foreach (var secret in new[] { "Smith", "Perth", "example.com", "1.20 on", "SAMS-PC", "users/sam" }) Assert.IsFalse(clean.Contains(secret), secret + " in " + clean);
        StringAssert.Contains(clean, @"C:\Users\<user>\AppData\x.png");
        StringAssert.Contains(clean, "Samson is not <user>");
    }

    [TestMethod]
    public void SendsOnlyTheEndOfALongLog()
    {
        File.WriteAllText(Path.Combine(folder, "a.log"), "first line\n" + string.Concat(Enumerable.Repeat("a line that fills the file\n", 40000)) + "last line\n");
        var text = ReportText.Gather(folder, []);
        Assert.IsTrue(text.Length < ReportText.MostBytes + 200);
        Assert.IsFalse(text.Contains("first line"));
        StringAssert.Contains(text, "last line");
    }

    [DataTestMethod]
    [DataRow(@"SimObjects\Airplanes\Asobo_C152\aircraft.CFG", "Asobo C152")]
    [DataRow(@"SimObjects/Airplanes/FlyByWire_A380_842/presets/x/config/aircraft.cfg", "FlyByWire A380 842")]
    [DataRow(@"Asobo_TBM930\aircraft.cfg", "Asobo TBM930")]
    [DataRow("", null)]
    public void NamesTheAircraft(string path, string? name) => Assert.AreEqual(name, ReportService.AircraftName(path));

    [TestMethod]
    public void DrawsEveryStage()
    {
        var images = new ImageLogic();
        var code = Enumerable.Repeat(new string('1', 25), 25).ToArray();
        ReportState[] all = [ReportState.Ready, new(ReportStage.Sending), new(ReportStage.Waiting, "a", code), new(ReportStage.Sent, "a", Number: 12), new(ReportStage.Failed)];
        Assert.AreEqual(all.Length, all.Select(images.GetReportImage).Distinct().Count());
    }
}
