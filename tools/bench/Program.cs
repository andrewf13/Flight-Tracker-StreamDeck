using FlightStreamDeck.AddOn;
using FlightStreamDeck.Logics;
using FlightStreamDeck.Logics.Actions;
using FlightStreamDeck.SimConnectFSX;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.FlightSimulator.SimConnect;
using SharpDeck.Connectivity;
using SharpDeck.Extensions.Hosting;
using System;
using System.Threading;

// The real plugin code wired to a pretend simulator. deck.js plays the Stream Deck app.
var services = new ServiceCollection();
services.AddLogging(o => o.SetMinimumLevel(LogLevel.Warning));
services.AddSingleton<IFlightConnector, SimConnectFlightConnector>();
services.AddSingleton<IImageLogic, ImageLogic>();
services.AddTransient<IEvaluator, ComparisonEvaluator>();
services.AddSingleton<SimEventManager>();
services.AddSingleton<SimVarManager>();
services.AddSingleton<FlightStreamDeck.Logics.Runways.RunwayTracker>();
services.AddSingleton<FlightStreamDeck.Logics.Phases.PhaseTracker>();
services.AddSingleton<FlightStreamDeck.Logics.Reports.ReportService>();
services.AddSingleton<FlightStreamDeck.Logics.Replays.ReplayService>();
services.AddTransient<IEventRegistrar>(s => s.GetRequiredService<SimEventManager>());
services.AddTransient<IEventDispatcher>(s => s.GetRequiredService<SimEventManager>());
services.AddPresetLogics();

var host = Host.CreateDefaultBuilder().UseServiceProviderFactory(new ServiceProviderFactory(services)).UseStreamDeck()
    .ConfigureServices(FlightStreamDeck.Logics.Phases.NowConnection.Insert)
    .ConfigureLogging(o => o.SetMinimumLevel(LogLevel.Warning)).Build();
host.Services.GetRequiredService<IStreamDeckActionRegistry>().RegisterAll(typeof(BaseAction).Assembly);
host.Services.GetRequiredService<FlightStreamDeck.Logics.Reports.ReportService>();
host.Services.GetRequiredService<FlightStreamDeck.Logics.Replays.ReplayService>();
var connector = (SimConnectFlightConnector)host.Services.GetRequiredService<IFlightConnector>();
var registrar = host.Services.GetRequiredService<IEventRegistrar>();
connector.Initialize(1);
registrar.ReInitializeEvents();
new Thread(() =>
{
    // Stands in for the window that SimConnect posts to
    foreach (var message in SimConnect.Posted.GetConsumingEnumerable())
    {
        var handled = false;
        connector.HandleSimConnectEvents(message, ref handled);
    }
}) { IsBackground = true }.Start();
using var report = new Timer(_ => Console.WriteLine($"@{GC.GetTotalAllocatedBytes()} {SimConnect.Requests}"), null, 0, 100);
host.Run();
