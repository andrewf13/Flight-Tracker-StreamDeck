using FlightStreamDeck.Logics.Runways;
using Newtonsoft.Json.Linq;
using System;

namespace FlightStreamDeck.Logics.Actions;

public class RunwaySettings
{
    /// <summary>Part1 to Part5 of the picture, or one reading: Runway, Distance, Height, Time or Wind</summary>
    public string? Type { get; set; }
}

[StreamDeckAction("tech.flighttracker.streamdeck.runway")]
public class RunwayAction : BaseAction<RunwaySettings>
{
    private readonly RunwayTracker tracker;
    private readonly IImageLogic imageLogic;
    private int column;

    public RunwayAction(RunwayTracker tracker, IImageLogic imageLogic, RegistrationParameters registrationParameters) : base(registrationParameters)
    {
        this.tracker = tracker;
        this.imageLogic = imageLogic;
        LongKeyPressInterval = TimeSpan.FromMilliseconds(600);
    }

    protected override async Task OnWillAppear(ActionEventArgs<AppearancePayload> args)
    {
        await base.OnWillAppear(args);
        column = args.Payload.Coordinates?.Column ?? 0;
        await InitializeSettingsAsync(args.Payload.GetSettings<RunwaySettings>());
        tracker.Watch(OnUpdated);
    }

    protected override Task OnWillDisappear(ActionEventArgs<AppearancePayload> args)
    {
        tracker.Unwatch(OnUpdated);
        return Task.CompletedTask;
    }

    protected override Task OnSendToPlugin(ActionEventArgs<JObject> args) => InitializeSettingsAsync(args.Payload.ToObject<RunwaySettings>());

    public override Task InitializeSettingsAsync(RunwaySettings? settings)
    {
        this.settings = settings;
        return UpdateImageAsync();
    }

    protected override Task OnKeyPress(ActionEventArgs<KeyPayload> args)
    {
        tracker.Next();
        return Task.CompletedTask;
    }

    protected override Task OnKeyLongPress(ActionEventArgs<KeyPayload> args)
    {
        tracker.Automatic();
        return Task.CompletedTask;
    }

    private async void OnUpdated(object? sender, EventArgs e)
    {
        if (StreamDeck != null) await UpdateImageAsync();
    }

    private Task UpdateImageAsync() => SetImageSafeAsync(imageLogic.GetRunwayImage(tracker.View, settings?.Type, column));
}
