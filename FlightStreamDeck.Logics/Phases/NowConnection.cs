using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using SharpDeck.Connectivity;
using SharpDeck.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace FlightStreamDeck.Logics.Phases;

/// <summary>
/// Makes one key on the deck stand for a different key in each phase of flight.
/// It sits between Stream Deck and the actions. Stream Deck only knows the NOW key. The actions only
/// know the key that is showing: when the phase changes, one is told it disappeared and the next that
/// it appeared. So any kind of key works here without knowing about phases.
/// </summary>
/// <remarks>Settings: { "Keys": { "Taxi": { "UUID": "…", "Settings": { … } }, … } }. A phase without a key is dark.</remarks>
public sealed class NowConnection : IStreamDeckConnection
{
    public const string UUID = "tech.flighttracker.streamdeck.now";
    /// <summary>Keys don't change under a finger, or just after one</summary>
    public const int QuietMilliseconds = 800;

    private sealed class Inner
    {
        public required string Context, UUID;
        public required JObject Settings;
    }

    private sealed class NowKey
    {
        public required string Context;
        public required ActionEventArgs<AppearancePayload> Appeared;
        public required JObject Keys;
        public required Dictionary<FlightPhase, Inner> Inners;
        public Inner? Showing;
        public bool IsPressed;
    }

    private readonly IStreamDeckConnection deck;
    private readonly PhaseTracker phases;
    private readonly IImageLogic images;
    private readonly object gate = new();
    private readonly Dictionary<string, NowKey> known = new(), shown = new();
    private long quietUntil;
    private int waiting;

    public NowConnection(IStreamDeckConnection deck, PhaseTracker phases, IImageLogic images)
    {
        (this.deck, this.phases, this.images) = (deck, phases, images);
        deck.WillAppear += (_, e) => { if (e.Action == UUID) Appear(e); else WillAppear?.Invoke(this, e); };
        deck.WillDisappear += (_, e) => { if (e.Action == UUID) Disappear(e); else WillDisappear?.Invoke(this, e); };
        deck.KeyDown += (_, e) => { if (e.Action == UUID) Press(e, true); else KeyDown?.Invoke(this, e); };
        deck.KeyUp += (_, e) => { if (e.Action == UUID) Press(e, false); else KeyUp?.Invoke(this, e); };
    }

    /// <summary>Puts this in front of the connection that SharpDeck made</summary>
    public static void Insert(IServiceCollection services)
    {
        var original = services.Last(o => o.ServiceType == typeof(IStreamDeckConnection));
        services.Remove(original);
        services.AddSingleton<IStreamDeckConnection>(o => new NowConnection((IStreamDeckConnection)original.ImplementationFactory!(o), o.GetRequiredService<PhaseTracker>(), o.GetRequiredService<IImageLogic>()));
    }

    private void Appear(ActionEventArgs<AppearancePayload> e)
    {
        bool isFirst;
        lock (gate)
        {
            var keys = e.Payload.Settings?["Keys"] as JObject ?? [];
            // Kept when a page comes back, so the actions behind it are used again
            if (!known.TryGetValue(e.Context, out var key) || !JToken.DeepEquals(key.Keys, keys))
            {
                known[e.Context] = key = new() { Context = e.Context, Appeared = e, Keys = keys, Inners = Read(e.Context, keys) };
            }
            (key.Appeared, key.Showing, key.IsPressed) = (e, null, false);
            isFirst = shown.Count == 0;
            shown[e.Context] = key;
        }
        if (isFirst) phases.Watch(OnChanged);
        lock (gate) if (shown.TryGetValue(e.Context, out var key)) Show(key, isNew: true);
    }

    private void Disappear(ActionEventArgs<AppearancePayload> e)
    {
        lock (gate)
        {
            if (!shown.Remove(e.Context, out var key)) return;
            if (key.Showing is { } inner) WillDisappear?.Invoke(this, As(inner, key));
            key.Showing = null;
            if (shown.Count > 0) return;
        }
        phases.Unwatch(OnChanged);
    }

    private static Dictionary<FlightPhase, Inner> Read(string context, JObject keys)
    {
        var inners = new Dictionary<FlightPhase, Inner>();
        foreach (var (name, value) in keys)
        {
            if (!Enum.TryParse<FlightPhase>(name, out var phase) || value?["UUID"]?.ToString() is not { Length: > 0 } uuid || uuid == UUID) continue;
            var settings = value["Settings"] as JObject ?? [];
            // The same key in two phases is one key, which carries on when the phase changes
            var same = inners.Values.FirstOrDefault(o => o.UUID == uuid && JToken.DeepEquals(o.Settings, settings));
            inners[phase] = same ?? new() { Context = $"{context}|{phase}", UUID = uuid, Settings = (JObject)settings.DeepClone() };
        }
        return inners;
    }

    private void Press(ActionEventArgs<KeyPayload> e, bool isDown)
    {
        lock (gate)
        {
            quietUntil = Environment.TickCount64 + QuietMilliseconds;
            if (!shown.TryGetValue(e.Context, out var key)) return;
            key.IsPressed = isDown;
            if (key.Showing is not { } inner) return;
            (isDown ? KeyDown : KeyUp)?.Invoke(this, new()
            {
                Action = inner.UUID, Context = inner.Context, Device = e.Device, Event = e.Event,
                Payload = new() { Settings = inner.Settings, Coordinates = e.Payload.Coordinates, Controller = e.Payload.Controller, State = e.Payload.State, UserDesiredState = e.Payload.UserDesiredState, IsInMultiAction = e.Payload.IsInMultiAction }
            });
        }
    }

    private async void OnChanged(object? sender, EventArgs e)
    {
        // One waiter is enough. It looks at the phase when it is done waiting.
        if (Interlocked.Exchange(ref waiting, 1) == 1) return;
        while (true)
        {
            int wait;
            lock (gate)
            {
                wait = shown.Values.Any(o => o.IsPressed) ? 100 : (int)Math.Max(0, quietUntil - Environment.TickCount64);
                if (wait == 0)
                {
                    Volatile.Write(ref waiting, 0);
                    foreach (var key in shown.Values) Show(key, isNew: false);
                    return;
                }
            }
            await Task.Delay(wait);
        }
    }

    private void Show(NowKey key, bool isNew)
    {
        var next = key.Inners.GetValueOrDefault(phases.Phase);
        if (next == key.Showing && !isNew) return;
        var previous = key.Showing;
        key.Showing = next;
        if (previous != null) WillDisappear?.Invoke(this, As(previous, key));
        if (next != null) WillAppear?.Invoke(this, As(next, key));
        else _ = deck.SetImageAsync(key.Context, images.GetEmptyImage());
    }

    private static ActionEventArgs<AppearancePayload> As(Inner inner, NowKey key)
    {
        var payload = key.Appeared.Payload;
        return new()
        {
            Action = inner.UUID, Context = inner.Context, Device = key.Appeared.Device, Event = key.Appeared.Event,
            Payload = new() { Settings = inner.Settings, Coordinates = payload.Coordinates, Controller = payload.Controller, State = payload.State, IsInMultiAction = payload.IsInMultiAction }
        };
    }

    /// <summary>The key on the deck for this action, or nothing when it is behind a NOW key and not showing</summary>
    private string? OnDeck(string context)
    {
        var bar = context.IndexOf('|');
        if (bar < 0) return context;
        lock (gate) return shown.TryGetValue(context[..bar], out var key) && key.Showing?.Context == context ? key.Context : null;
    }

    private Task Send(string context, Func<string, Task> send) => OnDeck(context) is { } key ? send(key) : Task.CompletedTask;

    public Task SetImageAsync(string context, string image = "", TargetType target = TargetType.Both, int? state = null, CancellationToken cancellationToken = default) => Send(context, o => deck.SetImageAsync(o, image, target, state, cancellationToken));
    public Task SetTitleAsync(string context, string title = "", TargetType target = TargetType.Both, int? state = null, CancellationToken cancellationToken = default) => Send(context, o => deck.SetTitleAsync(o, title, target, state, cancellationToken));
    public Task SetStateAsync(string context, int state = 0, CancellationToken cancellationToken = default) => Send(context, o => deck.SetStateAsync(o, state, cancellationToken));
    public Task SetFeedbackAsync(string context, object feedback, CancellationToken cancellationToken = default) => Send(context, o => deck.SetFeedbackAsync(o, feedback, cancellationToken));
    public Task ShowAlertAsync(string context, CancellationToken cancellationToken = default) => Send(context, o => deck.ShowAlertAsync(o, cancellationToken));
    public Task ShowOkAsync(string context, CancellationToken cancellationToken = default) => Send(context, o => deck.ShowOkAsync(o, cancellationToken));

    // What a key behind a NOW key would save belongs to the NOW key, and must not replace its settings
    public Task SetSettingsAsync(string context, object settings, CancellationToken cancellationToken = default) => context.Contains('|') ? Task.CompletedTask : deck.SetSettingsAsync(context, settings, cancellationToken);
    public Task GetSettingsAsync(string context, CancellationToken cancellationToken = default) => context.Contains('|') ? Task.CompletedTask : deck.GetSettingsAsync(context, cancellationToken);
    public Task SendToPropertyInspectorAsync(string context, string action, object payload, CancellationToken cancellationToken = default) => context.Contains('|') ? Task.CompletedTask : deck.SendToPropertyInspectorAsync(context, action, payload, cancellationToken);

    public Task GetGlobalSettingsAsync(CancellationToken cancellationToken = default) => deck.GetGlobalSettingsAsync(cancellationToken);
    public Task<T> GetGlobalSettingsAsync<T>(CancellationToken cancellationToken = default) where T : class => deck.GetGlobalSettingsAsync<T>(cancellationToken);
    public Task SetGlobalSettingsAsync(object settings, CancellationToken cancellationToken = default) => deck.SetGlobalSettingsAsync(settings, cancellationToken);
    public Task LogMessageAsync(string msg, CancellationToken cancellationToken = default) => deck.LogMessageAsync(msg, cancellationToken);
    public Task OpenUrlAsync(string url, CancellationToken cancellationToken = default) => deck.OpenUrlAsync(url, cancellationToken);
    public Task SwitchToProfileAsync(string context, string device, string profile = "", CancellationToken cancellationToken = default) => deck.SwitchToProfileAsync(context.Split('|')[0], device, profile, cancellationToken);

    public event EventHandler<ActionEventArgs<AppearancePayload>>? WillAppear;
    public event EventHandler<ActionEventArgs<AppearancePayload>>? WillDisappear;
    public event EventHandler<ActionEventArgs<KeyPayload>>? KeyDown;
    public event EventHandler<ActionEventArgs<KeyPayload>>? KeyUp;

    public event EventHandler Registered { add => deck.Registered += value; remove => deck.Registered -= value; }
    public event EventHandler<StreamDeckEventArgs<ApplicationPayload>> ApplicationDidLaunch { add => deck.ApplicationDidLaunch += value; remove => deck.ApplicationDidLaunch -= value; }
    public event EventHandler<StreamDeckEventArgs<ApplicationPayload>> ApplicationDidTerminate { add => deck.ApplicationDidTerminate += value; remove => deck.ApplicationDidTerminate -= value; }
    public event EventHandler<DeviceConnectEventArgs> DeviceDidConnect { add => deck.DeviceDidConnect += value; remove => deck.DeviceDidConnect -= value; }
    public event EventHandler<DeviceEventArgs> DeviceDidDisconnect { add => deck.DeviceDidDisconnect += value; remove => deck.DeviceDidDisconnect -= value; }
    public event EventHandler<ActionEventArgs<DialPayload>> DialDown { add => deck.DialDown += value; remove => deck.DialDown -= value; }
    public event EventHandler<ActionEventArgs<DialPayload>> DialUp { add => deck.DialUp += value; remove => deck.DialUp -= value; }
    public event EventHandler<ActionEventArgs<DialRotatePayload>> DialRotate { add => deck.DialRotate += value; remove => deck.DialRotate -= value; }
    public event EventHandler<StreamDeckEventArgs<SettingsPayload>> DidReceiveGlobalSettings { add => deck.DidReceiveGlobalSettings += value; remove => deck.DidReceiveGlobalSettings -= value; }
    public event EventHandler<ActionEventArgs<ActionPayload>> DidReceiveSettings { add => deck.DidReceiveSettings += value; remove => deck.DidReceiveSettings -= value; }
    public event EventHandler<ActionEventArgs> PropertyInspectorDidAppear { add => deck.PropertyInspectorDidAppear += value; remove => deck.PropertyInspectorDidAppear -= value; }
    public event EventHandler<ActionEventArgs> PropertyInspectorDidDisappear { add => deck.PropertyInspectorDidDisappear += value; remove => deck.PropertyInspectorDidDisappear -= value; }
    public event EventHandler<ActionEventArgs<JObject>> SendToPlugin { add => deck.SendToPlugin += value; remove => deck.SendToPlugin -= value; }
    public event EventHandler<StreamDeckEventArgs> SystemDidWakeUp { add => deck.SystemDidWakeUp += value; remove => deck.SystemDidWakeUp -= value; }
    public event EventHandler<ActionEventArgs<TitlePayload>> TitleParametersDidChange { add => deck.TitleParametersDidChange += value; remove => deck.TitleParametersDidChange -= value; }
    public event EventHandler<ActionEventArgs<TouchTapPayload>> TouchTap { add => deck.TouchTap += value; remove => deck.TouchTap -= value; }

    public void Dispose() => deck.Dispose();
}
