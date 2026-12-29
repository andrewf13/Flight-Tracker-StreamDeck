using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net.Sockets;
using System.Net.WebSockets;

namespace FlightStreamDeck.Logics.Actions;

public abstract class BaseAction<TSettings>(RegistrationParameters registrationParameters) : StreamDeckAction<TSettings> where TSettings : class
{
    protected readonly RegistrationParameters registrationParameters = registrationParameters;

    protected TSettings? settings = null;

    protected IdentifiableDeviceInfo? device;

    protected override async Task OnWillAppear(ActionEventArgs<AppearancePayload> args)
    {
        await base.OnWillAppear(args);

        lastImage = null;
        device = registrationParameters.Info.Devices.FirstOrDefault(o => o.Id == args.Device);
    }

    public abstract Task InitializeSettingsAsync(TSettings? settings);

    public async Task RefreshSettingsAsync()
    {
        if (settings != null)
        {
            await SetSettingsAsync(settings);
            await SendToPropertyInspectorAsync(new
            {
                Action = "refresh",
                Settings = settings
            });
            await InitializeSettingsAsync(settings);
        }
    }

    private string? lastImage = null;

    public async Task SetImageSafeAsync(string base64Image)
    {
        // Values such as altitude change many times a second by less than the key shows.
        // Skip those, so Stream Deck only gets a picture that looks different.
        if (base64Image == lastImage) return;

        lastImage = base64Image;
        try
        {
            await SetImageAsync(base64Image);
        }
        catch (SocketException)
        {
            // It never arrived, so do not skip the next one
            lastImage = null;
        }
        catch (WebSocketException)
        {
            lastImage = null;
        }
        catch (ObjectDisposedException)
        {
            // Ignore
        }
    }

    public async Task SetFeedbackSafeAsync(object feedback)
    {
        try
        {
            await SetFeedbackAsync(feedback);
        }
        catch (SocketException)
        {
            // Ignore as we can't really do anything here
        }
        catch (WebSocketException)
        {
            // Ignore as we can't really do anything here
        }
        catch (ObjectDisposedException)
        {
            // Ignore
        }
    }

    /// <summary>
    /// Gets the stack responsible for monitoring dial interactions; this is used to determine if the press was a long-press.
    /// </summary>
    private ConcurrentStack<ActionEventArgs<DialPayload>> DialPressStack { get; } = new();

    protected virtual Task OnDialShortPress(ActionEventArgs<DialPayload> args) => Task.CompletedTask;

    protected virtual Task OnDialLongPress(ActionEventArgs<DialPayload> args) => Task.CompletedTask;

    protected override Task OnDialDown(ActionEventArgs<DialPayload> args)
    {
        DialPressStack.Push(args);
        if (LongKeyPressInterval > TimeSpan.Zero)
        {
            Task.Run(async delegate
            {
                await Task.Delay(LongKeyPressInterval);
                TryHandleDialPress(OnDialLongPress);
            });
        }
        return Task.CompletedTask;
    }

    protected override Task OnDialUp(ActionEventArgs<DialPayload> args)
    {
        TryHandleDialPress(OnDialShortPress);
        return Task.CompletedTask;
    }

    private void TryHandleDialPress(Func<ActionEventArgs<DialPayload>, Task> handler)
    {
        if (DialPressStack.TryPop(out var result))
        {
            handler(result);
        }
    }
}

public abstract class BaseAction : StreamDeckAction
{
    private string? lastImage = null;

    protected override Task OnWillAppear(ActionEventArgs<AppearancePayload> args)
    {
        lastImage = null;
        return base.OnWillAppear(args);
    }

    public async Task SetImageSafeAsync(string? base64Image)
    {
        if (base64Image != null && base64Image == lastImage) return;
        lastImage = base64Image;
        try
        {
            await SetImageAsync(base64Image);
        }
        catch (SocketException)
        {
            // Ignore as we can't really do anything here
        }
        catch (WebSocketException)
        {
            // Ignore as we can't really do anything here
        }
        catch (ObjectDisposedException)
        {
            // Ignore
        }
    }
}
