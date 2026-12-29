using FlightStreamDeck.AddOn;
using FlightStreamDeck.Logics;
using FlightStreamDeck.Logics.Actions;
using FlightStreamDeck.Logics.Phases;
using FlightStreamDeck.Logics.Reports;
using FlightStreamDeck.SimConnectFSX;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using SharpDeck.Connectivity;
using SharpDeck.Extensions.Hosting;
using System;
using System.IO;

if (args.Length == 0)
{
    PluginWindow.ShowMessage("This plugin must be launched by Stream Deck software.\nInstall it by double clicking the .streamDeckPlugin file.");
    return;
}

Directory.SetCurrentDirectory(AppContext.BaseDirectory);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.File("logs/flightstreamdeck.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 3)
    .CreateLogger();
AppDomain.CurrentDomain.UnhandledException += (_, e) =>
{
    Log.Fatal(e.ExceptionObject as Exception, "The plugin stopped because of an error");
    Log.CloseAndFlush();
};

var services = new ServiceCollection();
services.AddLogging(configure => configure.AddSerilog());
services.AddSingleton<ThrottlingLogic>();
services.AddSingleton<SimConnectFlightConnector>();
services.AddSingleton<IFlightConnector>(services => services.GetRequiredService<SimConnectFlightConnector>());
services.AddSingleton<PluginWindow>();
services.AddSingleton<IImageLogic, ImageLogic>();
services.AddTransient<IEvaluator, ComparisonEvaluator>();
services.AddSingleton<SimEventManager>();
services.AddSingleton<SimVarManager>();
services.AddSingleton<FlightStreamDeck.Logics.Runways.RunwayTracker>();
services.AddSingleton<PhaseTracker>();
services.AddSingleton<ReportService>();
services.AddSingleton<FlightStreamDeck.Logics.Replays.ReplayService>();
services.AddTransient<IEventRegistrar>(services => services.GetRequiredService<SimEventManager>());
services.AddTransient<IEventDispatcher>(services => services.GetRequiredService<SimEventManager>());
services.AddPresetLogics();

// A custom factory, so SharpDeck uses the services above as well as its own
using var host = new HostBuilder()
    .UseServiceProviderFactory(new ServiceProviderFactory(services))
    .UseStreamDeck()
    .ConfigureServices(NowConnection.Insert)
    .Build();

// SharpDeck looks for actions in this assembly only. They are all in Logics.
host.Services.GetRequiredService<IStreamDeckActionRegistry>().RegisterAll(typeof(BaseAction).Assembly);

// Started now, so it knows which keys were pressed before the REPORT key
host.Services.GetRequiredService<ReportService>();
host.Services.GetRequiredService<FlightStreamDeck.Logics.Replays.ReplayService>();

_ = host.StartAsync();

// Runs until Stream Deck closes the plugin
host.Services.GetRequiredService<PluginWindow>().Run();
// A replay must not leave the aircraft held still
host.Services.GetRequiredService<FlightStreamDeck.Logics.Replays.ReplayService>().GoLive();
Log.CloseAndFlush();
