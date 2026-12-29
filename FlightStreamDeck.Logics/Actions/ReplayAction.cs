using FlightStreamDeck.Logics.Replays;
using Newtonsoft.Json.Linq;
using System;

namespace FlightStreamDeck.Logics.Actions;

public class ReplaySettings
{
    public string? Type { get; set; }
    public string? Header { get; set; }
}

/// <summary>One key of the replay page. Watch a takeoff or landing again, from any side, without stopping the flight.</summary>
[StreamDeckAction("tech.flighttracker.streamdeck.replay")]
public class ReplayAction(ReplayService replays, IImageLogic imageLogic, RegistrationParameters registrationParameters) : BaseAction<ReplaySettings>(registrationParameters)
{
    private const double SkipSeconds = 5;
    private ReplayKey type;

    protected override async Task OnWillAppear(ActionEventArgs<AppearancePayload> args)
    {
        await base.OnWillAppear(args);
        await InitializeSettingsAsync(args.Payload.GetSettings<ReplaySettings>());
        replays.Changed -= OnChanged;
        replays.Changed += OnChanged;
    }

    protected override Task OnWillDisappear(ActionEventArgs<AppearancePayload> args)
    {
        replays.Changed -= OnChanged;
        return Task.CompletedTask;
    }

    protected override Task OnSendToPlugin(ActionEventArgs<JObject> args) => InitializeSettingsAsync(args.Payload.ToObject<ReplaySettings>());

    public override Task InitializeSettingsAsync(ReplaySettings? settings)
    {
        this.settings = settings;
        type = Enum.TryParse<ReplayKey>(settings?.Type, out var parsed) ? parsed : ReplayKey.Landing;
        return UpdateImageAsync();
    }

    protected override async Task OnKeyDown(ActionEventArgs<KeyPayload> args)
    {
        if (!Press()) await ShowAlertAsync();
        // Nothing else on the key changes, so say it worked
        else if (type == ReplayKey.Save) await ShowOkAsync();
    }

    /// <returns>Whether there was anything to do</returns>
    private bool Press()
    {
        switch (type)
        {
            case ReplayKey.Takeoff: return replays.Watch(ReplayKind.Takeoff);
            case ReplayKey.Landing: return replays.Watch(ReplayKind.Landing);
            case ReplayKey.Save: return replays.Save();
            case ReplayKey.Clips: return replays.WatchNext();
            case ReplayKey.Rewind: return replays.Skip(-SkipSeconds);
            case ReplayKey.Forward: return replays.Skip(SkipSeconds);
            case ReplayKey.Play: return replays.PlayOrPause();
            case ReplayKey.Live: return replays.GoLive();
            case ReplayKey.Speed: replays.NextSpeed(); break;
            case ReplayKey.Director: replays.SwitchDirecting(); break;
            case ReplayKey.Cockpit: replays.Look(ReplayView.Cockpit); break;
            case ReplayKey.Angles: replays.Look(ReplayView.Angles); break;
            case ReplayKey.Wing: replays.Look(ReplayView.Wing); break;
        }
        return true;
    }

    private async void OnChanged(object? sender, EventArgs e)
    {
        if (StreamDeck != null) await UpdateImageAsync();
    }

    private Task UpdateImageAsync() => SetImageSafeAsync(imageLogic.GetReplayImage(type, replays.Status, settings?.Header));
}
