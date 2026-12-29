using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace FlightStreamDeck.Logics;

public class SimEventManager : IEventRegistrar, IEventDispatcher
{
    public enum EventEnum
    {
        Start = 1000
    };

    private readonly ConcurrentDictionary<string, (EventEnum eventEnum, bool isValid)> registeredEvents = new();
    private readonly ConcurrentDictionary<uint, string> sendIDs = new();

    private readonly ILogger<SimEventManager> logger;
    private readonly IFlightConnector flightConnector;

    private int currentCount = (int)EventEnum.Start;

    public SimEventManager(ILogger<SimEventManager> logger, IFlightConnector flightConnector)
    {
        this.logger = logger;
        this.flightConnector = flightConnector;

        flightConnector.InvalidEventRegistered += FlightConnector_InvalidEventRegistered;
    }

    public (EventEnum eventEnum, bool isValid)? RegisterEvent(string? eventName)
    {
        if (LocalVariableEvent.Split(eventName) is { Length: > 1 } several)
        {
            foreach (var each in several) RegisterEvent(each);
            return null;
        }
        if (IsValid(eventName) && !LocalVariableEvent.IsVariable(eventName))
        {
            eventName = NormalizeEventName(eventName);
            lock (registeredEvents)
            {
                return registeredEvents.AddOrUpdate(
                    eventName,
                    addValueFactory: eventName =>
                    {
                        var eventEnum = (EventEnum)currentCount++;
                        var sendId = flightConnector.RegisterToggleEvent(eventEnum, eventName);
                        if (sendId.HasValue)
                        {
                            sendIDs[sendId.Value] = eventName;
                            logger.LogInformation("Event {eventName} is registered to enum {eventEnum} with sendID {sendID}.", eventName, (int)eventEnum, sendId);
                            return (eventEnum, true);
                        }
                        else
                        {
                            // The sim is not running yet. ReInitializeEvents registers it when it starts.
                            logger.LogInformation("Event {eventName} waits for the sim as enum {eventEnum}.", eventName, (int)eventEnum);
                            return (eventEnum, true);
                        }
                    },
                    updateValueFactory: (eventName, registration) =>
                    {
                        if (registration.isValid)
                        {
                            logger.LogDebug("Skipped registration of {eventName} because it is already registered to enum {eventEnum}!", eventName, (int)registration.eventEnum);
                            return registration;
                        }
                        else
                        {
                            logger.LogInformation("Event {eventName} is registered again to enum {eventEnum}.", eventName, (int)registration.eventEnum);
                            return (registration.eventEnum, true);
                        }
                    }
                );
            }
        }
        return null;
    }

    public void ReInitializeEvents()
    {
        // The sim counts from the start again, so an old number would point at the wrong event
        sendIDs.Clear();
        foreach ((var eventName, var registration) in registeredEvents)
        {
            var sendId = flightConnector.RegisterToggleEvent(registration.eventEnum, eventName);
            if (sendId.HasValue)
            {
                sendIDs[sendId.Value] = eventName;
                logger.LogInformation("Event {eventName} is re-registered to enum {eventEnum} with sendID {sendID}.", eventName, (int)registration.eventEnum, sendId);
                registeredEvents[eventName] = (registration.eventEnum, true);
            }
            else
            {
                logger.LogInformation("Event {eventName} cannot be re-registered to enum {eventEnum}.", eventName, (int)registration.eventEnum);
                registeredEvents[eventName] = (registration.eventEnum, false);
            }
        }
    }

    public bool Trigger(string? eventName, uint value = 0)
    {
        if (LocalVariableEvent.Split(eventName) is { Length: > 1 } several)
        {
            // Every one is sent, even after one that fails
            var all = true;
            foreach (var each in several) all &= Trigger(each, value);
            return all;
        }
        if (LocalVariableEvent.IsVariable(eventName)) return WriteLocalVariable(eventName);

        if (IsValid(eventName))
        {
            eventName = NormalizeEventName(eventName);

            if (registeredEvents.TryGetValue(eventName, out var registration))
            {
                if (registration.isValid)
                {
                    logger.LogInformation("Event {eventName} [{eventEnum}] is triggred with value {value}.", eventName, (int)registration.eventEnum, value);
                    flightConnector.Trigger(registration.eventEnum, value);
                    return true;
                }
                else
                {
                    logger.LogWarning("Event {eventName} cannot be triggered because it is invalid!", eventName);
                }
            }
            else
            {
                logger.LogWarning("Event {eventName} cannot be triggered because it is not registered!", eventName);
            }
        }
        return false;
    }

    public bool IsValid([NotNullWhen(true)] string? eventName) => !string.IsNullOrWhiteSpace(eventName);

    /// <summary>How long a step is remembered, in milliseconds. After that the sim's own value counts again.</summary>
    private const int StepMemoryMilliseconds = 500;
    private readonly ConcurrentDictionary<string, (double Value, long At)> lastSteps = new();

    private bool WriteLocalVariable(string eventName)
    {
        if (!LocalVariableEvent.TryParse(eventName, out var write))
        {
            logger.LogWarning("Cannot read {eventName}. Use L:NAME, L:NAME=1, L:NAME=0,1,2, L:NAME!, L:NAME+1, L:NAME-1 or L:NAME++", eventName);
            return false;
        }

        double? current = write.NeedsCurrentValue && flightConnector.RecentValues.TryGetValue(write.Variable, out var value) ? value : null;
        // While a knob is turned quickly the sim has not reported the last step yet, so count on from what was written
        var name = write.Variable.variableName;
        if (write.IsStep && lastSteps.TryGetValue(name, out var last) && Environment.TickCount64 - last.At < StepMemoryMilliseconds) current = last.Value;
        if (write.GetNext(current) is not double next)
        {
            logger.LogWarning("Cannot switch {variable} because its value is not known yet", write.Variable.variableName);
            return false;
        }

        logger.LogInformation("Set {variable} to {value}", write.Variable.variableName, next);
        if (!flightConnector.SetSimValue(write.Variable, next)) return false;

        var released = write.GetReleased(next);
        if (write.IsStep) lastSteps[name] = (write.IsPush ? released : next, Environment.TickCount64 + (write.IsPush ? LocalVariableEvent.PushMilliseconds : 0));
        if (write.IsPush)
        {
            Task.Delay(LocalVariableEvent.PushMilliseconds)
                .ContinueWith(_ => flightConnector.SetSimValue(write.Variable, released), TaskScheduler.Default);
        }
        return true;
    }

    private string NormalizeEventName(string eventName) =>
        eventName
            .Replace(":", "__").Replace(" ", "_")
            .Replace("MOBIFLIGHT_", "MobiFlight.")
            .Trim();

    private void FlightConnector_InvalidEventRegistered(object? sender, InvalidEventRegisteredEventArgs e)
    {
        if (sendIDs.TryGetValue(e.SendID, out var eventName) && registeredEvents.TryGetValue(eventName, out var registration))
        {
            logger.LogWarning("Event {eventName} is invalid!", eventName);
            registeredEvents[eventName] = (registration.eventEnum, false);
        }
    }
}
