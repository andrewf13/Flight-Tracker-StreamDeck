using FlightStreamDeck.Logics.Phases;
using System;

namespace FlightStreamDeck.Logics.Actions;

/// <summary>Shows the phase of flight that NOW keys follow. Press for the next one, hold to go back to automatic.</summary>
[StreamDeckAction("tech.flighttracker.streamdeck.phase")]
public class PhaseAction : BaseAction
{
    private readonly PhaseTracker phases;
    private readonly IImageLogic imageLogic;

    public PhaseAction(PhaseTracker phases, IImageLogic imageLogic)
    {
        this.phases = phases;
        this.imageLogic = imageLogic;
        LongKeyPressInterval = TimeSpan.FromMilliseconds(600);
    }

    protected override async Task OnWillAppear(ActionEventArgs<AppearancePayload> args)
    {
        await base.OnWillAppear(args);
        phases.Watch(OnChanged);
        await UpdateImageAsync();
    }

    protected override Task OnWillDisappear(ActionEventArgs<AppearancePayload> args)
    {
        phases.Unwatch(OnChanged);
        return Task.CompletedTask;
    }

    protected override Task OnKeyPress(ActionEventArgs<KeyPayload> args)
    {
        phases.Next();
        return Task.CompletedTask;
    }

    protected override Task OnKeyLongPress(ActionEventArgs<KeyPayload> args)
    {
        phases.Automatic();
        return Task.CompletedTask;
    }

    private async void OnChanged(object? sender, EventArgs e)
    {
        if (StreamDeck != null) await UpdateImageAsync();
    }

    private Task UpdateImageAsync() => SetImageSafeAsync(imageLogic.GetPhaseImage(phases.Phase, phases.IsChosen));
}
