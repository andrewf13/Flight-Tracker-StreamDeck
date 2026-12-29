using FlightStreamDeck.Logics.Phases;
using FlightStreamDeck.Logics.Runways;
using Newtonsoft.Json.Linq;
using SharpDeck.Connectivity;
using SharpDeck.Events.Received;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FlightStreamDeck.Logics.Tests;

/// <summary>Flies past the tracker, half a second at a time, and writes down each phase it names.</summary>
internal sealed class PretendFlight
{
    private static readonly Lazy<RunwayMap> map = new(RunwayMap.Load);
    public static readonly RunwayEnd Runway = map.Value.Near(-31.94, 115.96).First(o => o.Airport == "YPPH" && o.Name == "21");

    private readonly RunwayTracker runways = new(() => map.Value);
    private readonly PhaseTracker phases = new();
    private DateTime now = new(2026, 12, 29);

    public List<FlightPhase> Seen { get; } = [];
    public bool Engine = true;
    public double Along = -200, Right = 900, Height, Turn, Speed;

    /// <param name="climb">Feet per minute</param>
    public PretendFlight Fly(double seconds, double speed, double climb = 0, double? turn = null, double drift = 0)
    {
        Turn = turn ?? Turn;
        for (var t = 0.0; t < seconds; t += .5)
        {
            now += TimeSpan.FromSeconds(.5);
            Speed += (speed - Speed) * .2;
            Along += Speed * RunwayEnd.FeetPerMile / 3600 * .5 * Math.Cos(Turn * Math.PI / 180);
            Right += drift * .5;
            Height = Math.Max(0, Height + climb / 120);
            var (sin, cos) = Math.SinCos(Runway.Heading * Math.PI / 180);
            var (north, east) = (Along * cos - Right * sin, Along * sin + Right * cos);
            var status = new AircraftStatus
            {
                Latitude = Runway.Latitude + north / 60 / RunwayEnd.FeetPerMile, Longitude = Runway.Longitude + east / 60 / RunwayEnd.FeetPerMile / Math.Cos(Runway.Latitude * Math.PI / 180),
                TrueHeading = Runway.Heading + Turn, Altitude = Height + (Runway.Elevation ?? 0), AltitudeAboveGround = Height, IsOnGround = Height == 0, GroundSpeed = Speed,
                // A light aircraft in bumpy air
                VerticalSpeed = Height == 0 ? 0 : climb + 250 * Math.Sin(t * 1.7)
            };
            runways.Update(status);
            phases.Update(status, runways.View, Engine, now);
            if (Seen.Count == 0 || Seen[^1] != phases.Phase) Seen.Add(phases.Phase);
        }
        return this;
    }

    public PretendFlight Place(double along, double right) { (Along, Right) = (along, right); return this; }

    public PretendFlight TakeOff() => Fly(20, 10, turn: 90).Place(300, 0).Fly(10, 5, turn: 0).Fly(20, 60).Fly(100, 75, 650);
}

[TestClass]
public class PhaseTests
{
    private static void Same(PretendFlight flight, params FlightPhase[] expected) => Assert.AreEqual(string.Join(" ", expected), string.Join(" ", flight.Seen));

    [TestMethod]
    public void NamesEveryPartOfAFlight()
    {
        var flight = new PretendFlight { Engine = false };
        flight.Fly(30, 0);
        flight.Engine = true;
        // Starting up isn't taxiing
        flight.Fly(30, 0).TakeOff();
        flight.Fly(200, 90, 700).Fly(400, 100);
        var miles = 8.0;
        flight.Fly(300, 100, -400, 180).Place(-miles * RunwayEnd.FeetPerMile, 0);
        flight.Height = 2000;
        flight.Fly(2 + (miles - .1) * 3600 / 90, 90, -2000 / ((miles - .1) * 60 / 90), 0);
        flight.Height = 0;
        flight.Fly(40, 15).Place(4000, 900).Fly(60, 10, turn: 180).Fly(20, 0);
        flight.Engine = false;
        flight.Fly(10, 0);
        Same(flight, FlightPhase.Parked, FlightPhase.Taxi, FlightPhase.Takeoff, FlightPhase.Climb, FlightPhase.Cruise, FlightPhase.Descent, FlightPhase.Final, FlightPhase.Landed, FlightPhase.Taxi, FlightPhase.Parked);
    }

    [TestMethod]
    public void ATouchAndGoIsATakeoffAgain()
    {
        var flight = new PretendFlight().Place(-2 * RunwayEnd.FeetPerMile, 0);
        flight.Height = 640;
        flight.Fly(80, 85, -480, 0);
        flight.Height = 0;
        flight.Fly(8, 60).Fly(100, 75, 650);
        Same(flight, FlightPhase.Final, FlightPhase.Landed, FlightPhase.Takeoff, FlightPhase.Climb);
    }

    [TestMethod]
    public void AGoAroundIsAClimb()
    {
        var flight = new PretendFlight().Place(-2 * RunwayEnd.FeetPerMile, 0);
        flight.Height = 640;
        flight.Fly(60, 85, -480, 0).Fly(60, 75, 700);
        Same(flight, FlightPhase.Final, FlightPhase.Climb);
    }

    [TestMethod]
    public void CruisingPastARunwayIsNotFinal()
    {
        var flight = new PretendFlight().Place(-12 * RunwayEnd.FeetPerMile, 0);
        flight.Height = 2500;
        flight.Fly(600, 100, 0, 0);
        Same(flight, FlightPhase.Cruise);
    }

    [TestMethod]
    public void CrossingARunwayIsStillTaxiing()
    {
        var flight = new PretendFlight().Place(2000, -400);
        flight.Fly(60, 12, 0, 90, 20);
        Same(flight, FlightPhase.Taxi);
    }

    [TestMethod]
    public void ThePilotCanChoose()
    {
        var phases = new PhaseTracker();
        var changes = 0;
        phases.Watch((_, _) => changes++);
        phases.Next();
        Assert.AreEqual(FlightPhase.Taxi, phases.Phase);
        phases.Update(new() { Latitude = -31, Longitude = 115, AltitudeAboveGround = 5000, Altitude = 5000, GroundSpeed = 100 }, RunwayView.Nothing, true, DateTime.UtcNow);
        Assert.AreEqual(FlightPhase.Taxi, phases.Phase);
        phases.Automatic();
        Assert.AreEqual(FlightPhase.Cruise, phases.Phase);
        Assert.AreEqual(2, changes);
        for (var n = 0; n < 8; n++) phases.Next();
        Assert.AreEqual(FlightPhase.Cruise, phases.Phase);
    }

    private const string Settings = """
        {"Keys":{"Parked":{"UUID":"a","Settings":{"Header":"BATT"}},"Taxi":{"UUID":"b","Settings":{"Header":"LIGHT"}},"Takeoff":{"UUID":"b","Settings":{"Header":"LIGHT"}}}}
        """;

    [TestMethod]
    public async Task ANowKeyStandsForAnotherKeyInEachPhase()
    {
        var deck = new Mock<IStreamDeckConnection>();
        var phases = new PhaseTracker();
        var now = new NowConnection(deck.Object, phases, new ImageLogic());
        var heard = new List<string>();
        now.WillAppear += (_, e) => heard.Add("+" + e.Payload.Settings["Header"] + e.Action);
        now.WillDisappear += (_, e) => heard.Add("-" + e.Payload.Settings["Header"]);
        now.KeyDown += (_, e) => heard.Add("down " + e.Context);
        now.KeyUp += (_, e) => heard.Add("up " + e.Context);
        void Heard(params string[] expected)
        {
            Assert.AreEqual(string.Join(", ", expected), string.Join(", ", heard));
            heard.Clear();
        }
        ActionEventArgs<AppearancePayload> Page() => new() { Action = NowConnection.UUID, Context = "k", Device = "d", Payload = new() { Settings = JObject.Parse(Settings) } };
        ActionEventArgs<KeyPayload> Key() => new() { Action = NowConnection.UUID, Context = "k", Device = "d", Payload = new() { Settings = JObject.Parse(Settings) } };

        deck.Raise(o => o.WillAppear += null, deck.Object, Page());
        Heard("+BATTa");
        phases.Next();
        Heard("-BATT", "+LIGHTb");
        // Only the key that shows may draw
        await now.SetImageAsync("k|Parked", "old");
        await now.SetImageAsync("k|Taxi", "new");
        deck.Verify(o => o.SetImageAsync("k", "old", It.IsAny<SharpDeck.Enums.TargetType>(), It.IsAny<int?>(), default), Times.Never);
        deck.Verify(o => o.SetImageAsync("k", "new", It.IsAny<SharpDeck.Enums.TargetType>(), It.IsAny<int?>(), default), Times.Once);
        // The same key in the next phase stays as it is
        phases.Next();
        Heard();

        // Never under a finger
        deck.Raise(o => o.KeyDown += null, deck.Object, Key());
        phases.Next();
        await Task.Delay(NowConnection.QuietMilliseconds + 200);
        Heard("down k|Taxi");
        deck.Raise(o => o.KeyUp += null, deck.Object, Key());
        await Task.Delay(200);
        Heard("up k|Taxi");
        await Task.Delay(NowConnection.QuietMilliseconds);
        Heard("-LIGHT");
        deck.Verify(o => o.SetImageAsync("k", new ImageLogic().GetEmptyImage(), It.IsAny<SharpDeck.Enums.TargetType>(), It.IsAny<int?>(), default), Times.Once);

        for (var n = 0; n < 5; n++) phases.Next();
        Heard("+BATTa");
        deck.Raise(o => o.WillDisappear += null, deck.Object, Page());
        phases.Next();
        Heard("-BATT");
        // Other keys pass straight through
        deck.Raise(o => o.KeyDown += null, deck.Object, new ActionEventArgs<KeyPayload> { Action = "other", Context = "z", Payload = new() });
        Heard("down z");
    }
}
