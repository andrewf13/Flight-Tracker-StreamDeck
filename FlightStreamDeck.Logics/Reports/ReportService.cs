using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SharpDeck.Connectivity;
using SharpDeck.Enums;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;

namespace FlightStreamDeck.Logics.Reports;

/// <summary>
/// Sends the log to the report website, then waits for the form to be filled in on a phone.
/// There is one report at a time, and every REPORT key shows it.
/// </summary>
public class ReportService
{
    public const string Site = "https://flt-report.vercel.app";
    private const int MostPresses = 40;

    private readonly IFlightConnector flightConnector;
    private readonly RegistrationParameters registration;
    private readonly ILogger<ReportService> logger;
    private readonly HttpClient http;
    private readonly string site, logFolder;
    private readonly Queue<string> presses = new();
    private CancellationTokenSource? running;

    public ReportService(IFlightConnector flightConnector, IStreamDeckConnection streamDeck, RegistrationParameters registration, ILogger<ReportService> logger)
        : this(flightConnector, streamDeck, registration, logger, new HttpClientHandler(), Environment.GetEnvironmentVariable("FLIGHT_TRACKER_REPORT_URL") ?? Site, Path.Combine(AppContext.BaseDirectory, "logs")) { }

    public ReportService(IFlightConnector flightConnector, IStreamDeckConnection streamDeck, RegistrationParameters registration, ILogger<ReportService> logger, HttpMessageHandler handler, string site, string logFolder)
    {
        (this.flightConnector, this.registration, this.logger, this.logFolder) = (flightConnector, registration, logger, logFolder);
        this.site = site.TrimEnd('/');
        http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
        streamDeck.KeyDown += (_, e) => Remember(e);
    }

    public event EventHandler? Changed;

    public ReportState State { get; private set; } = ReportState.Ready;

    public TimeSpan AskEvery { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>The link lasts two days, but nobody looks at a code for longer than this</summary>
    public TimeSpan GiveUpAfter { get; init; } = TimeSpan.FromMinutes(15);

    private void Remember(ActionEventArgs<KeyPayload> e)
    {
        var action = e.Action.Replace("tech.flighttracker.streamdeck.", "");
        if (action == "report") return;
        string Setting(string name) => e.Payload.Settings?[name]?.ToString() ?? "";
        var details = string.Join(", ", new[] { Setting("Type"), Setting("ToggleValue"), Setting("DisplayValue") }.Where(o => o != ""));
        lock (presses)
        {
            presses.Enqueue($"{DateTime.Now:HH:mm:ss} {(Setting("Header") is { Length: > 0 } header ? header : action)} ({(details == "" ? action : details)})");
            if (presses.Count > MostPresses) presses.Dequeue();
        }
    }

    /// <returns>The address of the form, or nothing when it could not be sent</returns>
    public async Task<string?> StartAsync()
    {
        var cancel = new CancellationTokenSource();
        Interlocked.Exchange(ref running, cancel)?.Cancel();
        Show(new(ReportStage.Sending), cancel);
        try
        {
            string[] recent;
            lock (presses) recent = [.. presses];
            var payload = JsonConvert.SerializeObject(new { log = Pack(ReportText.Gather(logFolder, recent)), meta = await DescribeAsync() });
            using var response = await http.PostAsync(site + "/api/upload", new StringContent(payload, Encoding.UTF8, "application/json"), cancel.Token);
            response.EnsureSuccessStatusCode();
            var reply = JObject.Parse(await response.Content.ReadAsStringAsync(cancel.Token));
            var url = reply.Value<string>("url")!;
            Show(new(ReportStage.Waiting, url, reply["qr"]!.ToObject<string[]>()), cancel);
            _ = WaitForFormAsync(url, reply.Value<string>("status_url")!, cancel);
            return url;
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { return null; }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or IOException or UnauthorizedAccessException or ArgumentNullException or NullReferenceException)
        {
            logger.LogWarning(ex, "Cannot send the problem report");
            Show(new(ReportStage.Failed), cancel);
            return null;
        }
    }

    public void Cancel()
    {
        Interlocked.Exchange(ref running, null)?.Cancel();
        State = ReportState.Ready;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Show(ReportState state, CancellationTokenSource report)
    {
        // An answer that comes late must not replace a newer report
        if (report.IsCancellationRequested || running != report) return;
        State = state;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private async Task WaitForFormAsync(string url, string statusUrl, CancellationTokenSource report)
    {
        try
        {
            for (var left = GiveUpAfter; left > TimeSpan.Zero; left -= AskEvery)
            {
                await Task.Delay(AskEvery, report.Token);
                try
                {
                    var status = JObject.Parse(await http.GetStringAsync(statusUrl, report.Token));
                    if (status.Value<string>("status") == "submitted")
                    {
                        Show(new(ReportStage.Sent, status.Value<string>("issue_url") ?? url, Number: status.Value<int>("issue_number")), report);
                        return;
                    }
                }
                catch (Exception ex) when (ex is HttpRequestException or JsonException || ex is OperationCanceledException && !report.IsCancellationRequested)
                {
                    // The next try may work
                }
            }
            Show(ReportState.Ready, report);
        }
        catch (OperationCanceledException)
        {
            // Another report started, or this one was put away
        }
    }

    private async Task<Dictionary<string, string>> DescribeAsync()
    {
        var info = registration.Info;
        var (sim, aircraft) = await flightConnector.DescribeSimAsync();
        var device = info.Devices.FirstOrDefault(o => o.Type != DeviceType.StreamDeckMobile) ?? info.Devices.FirstOrDefault();
        return new()
        {
            ["plugin"] = info.Plugin?.Version ?? "",
            ["sim"] = sim ?? "not connected",
            ["aircraft"] = aircraft ?? "",
            // People name their decks, so only its size is sent
            ["deck"] = device?.Size is { } size ? $"{size.Columns} x {size.Rows} keys" : "",
            ["app"] = info.Application?.Version?.ToString() ?? "",
            ["windows"] = Environment.OSVersion.Version.ToString(),
        };
    }

    private static string Pack(string text)
    {
        using var packed = new MemoryStream();
        using (var gzip = new GZipStream(packed, CompressionLevel.Optimal)) gzip.Write(Encoding.UTF8.GetBytes(text));
        return Convert.ToBase64String(packed.ToArray());
    }

    /// <summary>"SimObjects\Airplanes\Asobo_C152\aircraft.cfg" becomes "Asobo C152"</summary>
    public static string? AircraftName(string? path)
    {
        var parts = (path ?? "").Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        var at = Array.FindIndex(parts, o => o.Equals("SimObjects", StringComparison.OrdinalIgnoreCase));
        var name = at >= 0 ? parts.ElementAtOrDefault(at + 2) : parts.Length > 1 ? parts[^2] : null;
        return name?.Replace('_', ' ');
    }
}
