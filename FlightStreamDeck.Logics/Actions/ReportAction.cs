using FlightStreamDeck.Logics.Reports;
using System;

namespace FlightStreamDeck.Logics.Actions;

/// <summary>
/// Press to send the log and show a QR code for the form. Hold to open the form on this PC.
/// Press again to put the code away.
/// </summary>
[StreamDeckAction("tech.flighttracker.streamdeck.report")]
public class ReportAction : BaseAction
{
    private readonly ReportService reports;
    private readonly IImageLogic imageLogic;

    public ReportAction(ReportService reports, IImageLogic imageLogic)
    {
        this.reports = reports;
        this.imageLogic = imageLogic;
        LongKeyPressInterval = TimeSpan.FromMilliseconds(600);
    }

    protected override async Task OnWillAppear(ActionEventArgs<AppearancePayload> args)
    {
        await base.OnWillAppear(args);
        reports.Changed += OnChanged;
        await UpdateImageAsync();
    }

    protected override Task OnWillDisappear(ActionEventArgs<AppearancePayload> args)
    {
        reports.Changed -= OnChanged;
        return Task.CompletedTask;
    }

    protected override async Task OnKeyPress(ActionEventArgs<KeyPayload> args)
    {
        if (reports.State.Stage is ReportStage.Ready or ReportStage.Failed) await reports.StartAsync();
        else reports.Cancel();
    }

    protected override async Task OnKeyLongPress(ActionEventArgs<KeyPayload> args)
    {
        var url = reports.State.Stage switch
        {
            ReportStage.Ready or ReportStage.Failed => await reports.StartAsync(),
            _ => reports.State.Url
        };
        if (url != null && StreamDeck != null) await StreamDeck.OpenUrlAsync(url);
    }

    private async void OnChanged(object? sender, EventArgs e)
    {
        if (StreamDeck != null) await UpdateImageAsync();
    }

    private Task UpdateImageAsync() => SetImageSafeAsync(imageLogic.GetReportImage(reports.State));
}
