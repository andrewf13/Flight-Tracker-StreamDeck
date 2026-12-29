using FlightStreamDeck.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Timers;

namespace FlightStreamDeck.Logics.Actions;

/// <summary>
/// Note: We need to fix the JSON property names to avoid conversion to camel case
/// </summary>
public class GenericToggleSettings
{
    [JsonProperty(nameof(Header))]
    public string Header { get; set; }

    [JsonProperty(nameof(ToggleValue))]
    public string ToggleValue { get; set; }
    [JsonProperty(nameof(ToggleValueData))]
    public string ToggleValueData { get; set; }

    [JsonProperty(nameof(HoldValue))]
    public string HoldValue { get; set; }
    [JsonProperty(nameof(HoldValueData))]
    public string HoldValueData { get; set; }
    [JsonProperty(nameof(HoldValueRepeat))]
    public bool HoldValueRepeat { get; set; }
    [JsonProperty(nameof(HoldValueSuppressToggle))]
    public bool HoldValueSuppressToggle { get; set; }

    [JsonProperty(nameof(FeedbackValue))]
    public string FeedbackValue { get; set; }
    [JsonProperty(nameof(DisplayValue))]
    public string DisplayValue { get; set; }
    [JsonProperty(nameof(DisplayValueUnit))]
    public string DisplayValueUnit { get; set; }
    [JsonProperty(nameof(DisplayValuePrecision))]
    public string DisplayValuePrecision { get; set; }
    [JsonProperty(nameof(ImageOn))]
    public string ImageOn { get; set; }
    [JsonProperty(nameof(ImageOn_base64))]
    public string? ImageOn_base64 { get; set; }
    [JsonProperty(nameof(ImageOff))]
    public string ImageOff { get; set; }
    [JsonProperty(nameof(ImageOff_base64))]
    public string? ImageOff_base64 { get; set; }
    [JsonProperty(nameof(FontSize))]
    public string? FontSize { get; set; }
    /// <summary>Name from IconLibrary. Empty picks one from the event and variables, "none" hides it.</summary>
    [JsonProperty(nameof(Icon))]
    public string? Icon { get; set; }
}

[StreamDeckAction("tech.flighttracker.streamdeck.generic.toggle")]
public class GenericToggleAction : BaseAction<GenericToggleSettings>, EmbedLinkLogic.IAction
{
    /// <summary>A held key repeats after the first interval, then at the second, in milliseconds</summary>
    private const int HoldDelay = 400, HoldRepeat = 150;

    private readonly ILogger<GenericToggleAction> logger;
    private readonly IFlightConnector flightConnector;
    private readonly IImageLogic imageLogic;
    private readonly IEvaluator evaluator;
    private readonly IEventRegistrar eventRegistrar;
    private readonly IEventDispatcher eventDispatcher;
    private readonly SimVarManager simVarManager;
    private readonly EmbedLinkLogic embedLinkLogic;
    private Timer? timer = null;

    private string? toggleEvent = null;
    private SimVarRegistration[] toggleEventLocalVariables = [];
    private uint? toggleEventDataUInt = null;
    private SimVarRegistration? toggleEventDataVariable = null;
    private double? toggleEventDataVariableValue = null;

    private string? holdEvent = null;
    private SimVarRegistration[] holdEventLocalVariables = [];
    private uint? holdEventDataUInt = null;
    private SimVarRegistration? holdEventDataVariable = null;
    private double? holdEventDataVariableValue = null;

    private IEnumerable<SimVarRegistration> feedbackVariables = new List<SimVarRegistration>();
    private IExpression? expression;
    private SimVarRegistration? displayVariable = null;

    private int? customDecimals = null;

    private double? currentValue = null;
    private string? currentValueTime = null;
    private bool currentStatus = false;

    private bool holdEventTriggerred = false;

    // Worked out once when the settings change, not on every picture
    private string? icon = null;
    private int? fontSize = null;
    private byte[]? imageOnBytes = null;
    private byte[]? imageOffBytes = null;

    private SimVarRegistration[] registeredVariables = [];

    public GenericToggleAction(
        ILogger<GenericToggleAction> logger,
        IFlightConnector flightConnector,
        IImageLogic imageLogic,
        IEvaluator evaluator,
        IEventRegistrar eventRegistrar,
        IEventDispatcher eventDispatcher,
        SimVarManager simVarManager,
        RegistrationParameters registrationParameters) : base(registrationParameters)
    {
        this.logger = logger;
        this.flightConnector = flightConnector;
        this.imageLogic = imageLogic;
        this.evaluator = evaluator;
        this.eventRegistrar = eventRegistrar;
        this.eventDispatcher = eventDispatcher;
        this.simVarManager = simVarManager;
        this.embedLinkLogic = new EmbedLinkLogic(this);
    }

    protected override async Task OnWillAppear(ActionEventArgs<AppearancePayload> args)
    {
        await base.OnWillAppear(args);

        var settings = args.Payload.GetSettings<GenericToggleSettings>();
        await InitializeSettingsAsync(settings);
        ReadValues(flightConnector.RecentValues);

        flightConnector.GenericValuesUpdated += FlightConnector_GenericValuesUpdated;

        await UpdateImage();
    }

    public override Task InitializeSettingsAsync(GenericToggleSettings? settings)
    {
        this.settings = settings;
        if (settings == null) return Task.CompletedTask;

        var newToggleEvent = settings.ToggleValue;
        (var newToggleEventDataUInt, var newToggleEventDataVariable) = GetUIntOrVariable(settings.ToggleValueData);
        var newToggleEventLocalVariables = GetLocalVariables(settings.ToggleValue);
        var newHoldEventLocalVariables = GetLocalVariables(settings.HoldValue);
        var newHoldEvent = settings.HoldValue;
        (var newHoldEventDataUInt, var newHoldEventDataVariable) = GetUIntOrVariable(settings.HoldValueData);

        (var newFeedbackVariables, var newExpression) = evaluator.Parse(settings.FeedbackValue);
        var newDisplayValue = simVarManager.GetRegistration(settings.DisplayValue, settings.DisplayValueUnit);

        customDecimals = int.TryParse(settings.DisplayValuePrecision, out int decimals) ? decimals : null;
        fontSize = int.TryParse(settings.FontSize, out var size) ? size : null;
        icon = string.IsNullOrWhiteSpace(settings.Icon)
            ? IconLibrary.Guess(settings.ToggleValue, settings.FeedbackValue, settings.DisplayValue, settings.HoldValue)
            : settings.Icon;
        LoadEmbeddedImages(settings);

        if (!newFeedbackVariables.SequenceEqual(feedbackVariables)
            || newDisplayValue != displayVariable
            || newToggleEventDataVariable != toggleEventDataVariable
            || newHoldEventDataVariable != holdEventDataVariable
            || !newToggleEventLocalVariables.SequenceEqual(toggleEventLocalVariables)
            || !newHoldEventLocalVariables.SequenceEqual(holdEventLocalVariables)
            )
        {
            DeRegisterValues();
        }

        toggleEvent = newToggleEvent;
        toggleEventLocalVariables = newToggleEventLocalVariables;
        holdEventLocalVariables = newHoldEventLocalVariables;
        toggleEventDataUInt = newToggleEventDataUInt;
        toggleEventDataVariable = newToggleEventDataVariable;
        holdEvent = newHoldEvent;
        holdEventDataUInt = newHoldEventDataUInt;
        holdEventDataVariable = newHoldEventDataVariable;
        feedbackVariables = newFeedbackVariables;
        expression = newExpression;
        displayVariable = newDisplayValue;

        RegisterValues();

        return Task.CompletedTask;
    }

    /// <summary>A switch written as L:NAME has to be read too, so a press knows which way to flip it</summary>
    private static SimVarRegistration[] GetLocalVariables(string? eventNames) =>
        LocalVariableEvent.Split(eventNames)
            .Select(o => LocalVariableEvent.TryParse(o, out var write) && write.NeedsCurrentValue ? write.Variable : null)
            .OfType<SimVarRegistration>().Distinct().ToArray();

    private (uint? number, SimVarRegistration? variable) GetUIntOrVariable(string? value)
    {
        if (uint.TryParse(value, out var result))
        {
            return (result, null);
        }
        else if (int.TryParse(value, out var intResult))
        {
            return (unchecked((uint)intResult), null);
        }
        else if (value != null)
        {
            var variable = simVarManager.GetRegistration(value, null);
            return (null, variable);
        }
        else
        {
            return (null, null);
        }
    }

    private async void FlightConnector_GenericValuesUpdated(object? sender, ToggleValueUpdatedEventArgs e)
    {
        if (StreamDeck == null) return;

        if (ReadValues(e.GenericValueStatus))
        {
            await UpdateImage();
        }
    }

    /// <returns>Whether the key now looks different</returns>
    private bool ReadValues(IReadOnlyDictionary<SimVarRegistration, double> values)
    {
        var lastText = GetValueText();

        var newStatus = expression != null && expression.Evaluate(values);
        var isUpdated = newStatus != currentStatus;
        currentStatus = newStatus;

        bool TryGetValue([NotNullWhen(true)] SimVarRegistration? variable, out double value)
        {
            if (variable != null && values.TryGetValue(variable, out value))
            {
                return true;
            }
            value = 0;
            return false;
        }

        if (TryGetValue(displayVariable, out var newValue))
        {
            currentValue = newValue;

            if (displayVariable.variableName == "ZULU TIME"
                || displayVariable.variableName == "LOCAL TIME")
            {
                string hours = Math.Floor(newValue / 3600).ToString().PadLeft(2, '0');
                newValue = newValue % 3600;

                string minutes = Math.Floor(newValue / 60).ToString().PadLeft(2, '0');
                newValue = newValue % 60;

                string seconds = Math.Floor(newValue).ToString().PadLeft(2, '0');

                switch (customDecimals)
                {
                    case 0: //HH:MM:SS
                        currentValueTime = $"{hours}:{minutes}:{seconds}{(displayVariable.variableName == "ZULU TIME" ? "Z" : String.Empty)}";
                        currentValue = values[displayVariable];
                        break;
                    case 1: //HH:MM
                        currentValueTime = $"{hours}:{minutes}{(displayVariable.variableName == "ZULU TIME" ? "Z" : String.Empty)}";
                        currentValue = values[displayVariable];
                        break;
                    default:
                        currentValueTime = string.Empty;
                        currentValue = values[displayVariable];
                        break;
                }
            }
        }

        if (TryGetValue(toggleEventDataVariable, out var newToggleValue))
        {
            toggleEventDataVariableValue = newToggleValue;
        }

        if (TryGetValue(holdEventDataVariable, out var newHoldValue))
        {
            holdEventDataVariableValue = newHoldValue;
        }

        // Altitude moves many times a second by less than the key shows. Only the text matters.
        return isUpdated || GetValueText() != lastText;
    }

    private string GetValueText() => !string.IsNullOrEmpty(currentValueTime) ?
        currentValueTime :
        (displayVariable != null && currentValue.HasValue) ? currentValue.Value.ToString("F" + displayVariable.variableName.GetDecimals(customDecimals)) : "";

    protected override Task OnWillDisappear(ActionEventArgs<AppearancePayload> args)
    {
        flightConnector.GenericValuesUpdated -= FlightConnector_GenericValuesUpdated;
        StopTimer();
        DeRegisterValues();
        return Task.CompletedTask;
    }

    protected override async Task OnSendToPlugin(ActionEventArgs<JObject> args)
    {
        if (args.Payload.TryGetValue("convertToEmbed", out JToken? fileKeyObject))
        {
            var fileKey = fileKeyObject.Value<string>();
            await embedLinkLogic.ConvertLinkToEmbedAsync(fileKey);
        }
        else if (args.Payload.TryGetValue("convertToLink", out fileKeyObject))
        {
            var fileKey = fileKeyObject.Value<string>();
            await embedLinkLogic.ConvertEmbedToLinkAsync(fileKey);
        }
        else
        {
            await InitializeSettingsAsync(args.Payload.ToObject<GenericToggleSettings>());
        }
        await UpdateImage();
    }

    private void RegisterValues()
    {
        eventRegistrar.RegisterEvent(toggleEvent);
        eventRegistrar.RegisterEvent(holdEvent);

        // Settings are read again on every change in the property inspector. Count each variable once per key.
        if (registeredVariables.Length > 0) return;

        var variables = new List<SimVarRegistration>();
        foreach (var feedbackVariable in feedbackVariables) variables.Add(feedbackVariable);

        if (displayVariable != null) variables.Add(displayVariable);
        if (toggleEventDataVariable != null) variables.Add(toggleEventDataVariable);
        if (holdEventDataVariable != null) variables.Add(holdEventDataVariable);
        variables.AddRange(toggleEventLocalVariables);
        variables.AddRange(holdEventLocalVariables);

        if (variables.Count > 0)
        {
            registeredVariables = variables.ToArray();
            simVarManager.RegisterSimValues(registeredVariables);
        }
    }

    private void DeRegisterValues()
    {
        if (registeredVariables.Length > 0)
        {
            simVarManager.DeRegisterSimValues(registeredVariables);
            registeredVariables = [];
        }

        currentValue = null;
        currentValueTime = string.Empty;
        toggleEventDataVariableValue = null;
        holdEventDataVariableValue = null;
    }

    protected override async Task OnKeyDown(ActionEventArgs<KeyPayload> args)
    {
        if (settings != null)
        {
            holdEventTriggerred = false;

            if (!eventDispatcher.IsValid(holdEvent) || !settings.HoldValueSuppressToggle)
            {
                await TriggerToggleEventAsync();
            }

            if (eventDispatcher.IsValid(holdEvent))
            {
                StopTimer();
                timer = new Timer { Interval = settings.HoldValueRepeat ? HoldDelay : 1000 };
                timer.Elapsed += Timer_Elapsed;
                timer.Start();
            }
        }
    }

    protected override async Task OnKeyUp(ActionEventArgs<KeyPayload> args)
    {
        if (settings != null)
        {
            if (settings.HoldValueSuppressToggle && !holdEventTriggerred)
            {
                await TriggerToggleEventAsync();
            }

            StopTimer();
        }
    }

    private void StopTimer()
    {
        var localTimer = timer;
        timer = null;
        if (localTimer != null)
        {
            localTimer.Elapsed -= Timer_Elapsed;
            localTimer.Dispose();
        }
    }

    private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
    {
        if (eventDispatcher.Trigger(holdEvent, CalculateEventParam(holdEventDataVariable, holdEventDataVariableValue, holdEventDataUInt)))
        {
            holdEventTriggerred = true;

            if (settings?.HoldValueRepeat != true)
            {
                StopTimer();
            }
            else if (sender is Timer running && running == timer && running.Interval > HoldRepeat)
            {
                running.Interval = HoldRepeat;
            }
        }
    }

    private async Task<bool> TriggerToggleEventAsync()
    {
        var result = eventDispatcher.Trigger(toggleEvent, CalculateEventParam(toggleEventDataVariable, toggleEventDataVariableValue, toggleEventDataUInt));

        if (!result)
        {
            await ShowAlertAsync();
        }

        return result;
    }

    private uint CalculateEventParam(SimVarRegistration? variable, double? variableValue, uint? inputValue)
    {
        if (variable != null && variableValue.HasValue)
        {
            var rounded = Math.Round(variableValue.Value);// - 360;
            return rounded < 0 ? unchecked((uint)(int)rounded) : (uint)rounded;
        }
        return inputValue ?? 0;
    }

    private async Task UpdateImage()
    {
        if (settings != null)
        {
            var image = imageLogic.GetImage(settings.Header, currentStatus,
                value: GetValueText(),
                fontSize: fontSize,
                imageOnFilePath: settings.ImageOn, imageOnBytes: imageOnBytes,
                imageOffFilePath: settings.ImageOff, imageOffBytes: imageOffBytes,
                highResolution: device.IsHighResolution(),
                icon: icon,
                hasState: !string.IsNullOrWhiteSpace(settings.FeedbackValue)
            );

            await SetImageSafeAsync(image);
        }
    }

    private void LoadEmbeddedImages(GenericToggleSettings settings)
    {
        imageOnBytes = settings.ImageOn_base64 != null ? Convert.FromBase64String(settings.ImageOn_base64) : null;
        imageOffBytes = settings.ImageOff_base64 != null ? Convert.FromBase64String(settings.ImageOff_base64) : null;
    }

    public string? GetImagePath(string fileKey) => fileKey switch
    {
        "ImageOn" => settings?.ImageOn,
        "ImageOff" => settings?.ImageOff,
        _ => throw new ArgumentOutOfRangeException(nameof(fileKey), $"'{fileKey}' is invalid.")
    };

    public string? GetImageBase64(string fileKey) => fileKey switch
    {
        "ImageOn" => settings?.ImageOn_base64,
        "ImageOff" => settings?.ImageOff_base64,
        _ => throw new ArgumentOutOfRangeException(nameof(fileKey), $"'{fileKey}' is invalid.")
    };

    public void SetImagePath(string fileKey, string path)
    {
        if (settings != null)
        {
            switch (fileKey)
            {
                case "ImageOn": settings.ImageOn = path; break;
                case "ImageOff": settings.ImageOff = path; break;
                default: throw new ArgumentOutOfRangeException(nameof(fileKey), $"'{fileKey}' is invalid.");
            }
        }
    }

    public void SetImageBase64(string fileKey, string? base64)
    {
        if (settings != null)
        {
            switch (fileKey)
            {
                case "ImageOn": settings.ImageOn_base64 = base64; break;
                case "ImageOff": settings.ImageOff_base64 = base64; break;
                default: throw new ArgumentOutOfRangeException(nameof(fileKey), $"'{fileKey}' is invalid.");
            }
        }
    }
}
