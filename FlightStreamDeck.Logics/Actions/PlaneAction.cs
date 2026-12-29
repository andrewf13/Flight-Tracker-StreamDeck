using FlightStreamDeck.Logics.Planes;
using SharpDeck.Enums;
using System;
using System.Linq;
using System.Threading;

namespace FlightStreamDeck.Logics.Actions;

/// <summary>
/// Shows the aircraft in the sim. Press to open its ready-made pages, hold to go to the quick start page.
/// Stream Deck asks before it adds an aircraft's pages the first time.
/// </summary>
[StreamDeckAction("tech.flighttracker.streamdeck.plane")]
public class PlaneAction : BaseAction
{
    /// <summary>How often to look for a new aircraft while the key is showing</summary>
    private static readonly TimeSpan LookEvery = TimeSpan.FromSeconds(4);

    private readonly ILogger<PlaneAction> logger;
    private readonly IFlightConnector flightConnector;
    private readonly IImageLogic imageLogic;
    private readonly RegistrationParameters registrationParameters;
    private CancellationTokenSource? looking;
    private string? name;
    private Plane? plane;

    public PlaneAction(ILogger<PlaneAction> logger, IFlightConnector flightConnector, IImageLogic imageLogic, RegistrationParameters registrationParameters)
    {
        this.logger = logger;
        this.flightConnector = flightConnector;
        this.imageLogic = imageLogic;
        this.registrationParameters = registrationParameters;
        LongKeyPressInterval = TimeSpan.FromMilliseconds(600);
    }

    protected override async Task OnWillAppear(ActionEventArgs<AppearancePayload> args)
    {
        await base.OnWillAppear(args);
        var cancel = new CancellationTokenSource();
        Interlocked.Exchange(ref looking, cancel)?.Cancel();
        await UpdateImageAsync();
        _ = KeepLookingAsync(cancel.Token);
    }

    protected override Task OnWillDisappear(ActionEventArgs<AppearancePayload> args)
    {
        Interlocked.Exchange(ref looking, null)?.Cancel();
        return Task.CompletedTask;
    }

    protected override async Task OnKeyPress(ActionEventArgs<KeyPayload> args)
    {
        await LookAsync();
        await OpenAsync(args.Device, plane?.Profile ?? PlaneList.Home);
    }

    protected override Task OnKeyLongPress(ActionEventArgs<KeyPayload> args) => OpenAsync(args.Device, PlaneList.Home);

    private async Task OpenAsync(string device, string profile)
    {
        // The pages are laid out for 15 keys, and Stream Deck won't open them on anything else
        if (registrationParameters.Info.Devices.FirstOrDefault(o => o.Id == device) is { Type: not DeviceType.StreamDeck })
        {
            await ShowAlertAsync();
            return;
        }
        logger.LogInformation("Open {profile}", profile);
        await StreamDeck.SwitchToProfileAsync(registrationParameters.PluginUUID, device, profile);
    }

    private async Task KeepLookingAsync(CancellationToken cancel)
    {
        try
        {
            while (true)
            {
                await LookAsync();
                cancel.ThrowIfCancellationRequested();
                await UpdateImageAsync();
                await Task.Delay(LookEvery, cancel);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Cannot look for the aircraft");
        }
    }

    private async Task LookAsync()
    {
        // No answer means the sim is busy or closed, so keep what was there
        if (await flightConnector.DescribeAircraftAsync() is not { Length: > 0 } found || found == name) return;
        name = found;
        plane = PlaneList.Find(found);
        logger.LogInformation("The aircraft is {name}. Its pages are {pages}", found, plane?.File ?? "not known");
    }

    private Task UpdateImageAsync() => SetImageSafeAsync(imageLogic.GetPlaneImage(plane?.Label, name != null));
}
