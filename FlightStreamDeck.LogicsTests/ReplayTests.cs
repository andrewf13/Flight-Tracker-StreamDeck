using FlightStreamDeck.Logics.Replays;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FlightStreamDeck.Logics.Tests;

[TestClass]
public class ReplayTests
{
    private DateTime now = new(2026, 12, 29);
    private readonly Mock<IFlightConnector> sim = new();
    private readonly List<ReplayFrame> placed = [];
    private readonly List<(string Name, double Value)> written = [];
    private readonly ReplayService replays;
    private double latitude = -31.9, altitude = 60, heading = 350;

    public ReplayTests()
    {
        sim.Setup(o => o.HoldAircraft()).Returns(true);
        sim.Setup(o => o.PlaceAircraft(It.IsAny<ReplayFrame>())).Callback((ReplayFrame o) => placed.Add(o)).Returns(true);
        sim.Setup(o => o.SetSimValue(It.IsAny<SimVarRegistration>(), It.IsAny<double>())).Callback((SimVarRegistration v, double value) => written.Add((v.variableName, value))).Returns(true);
        replays = new(new LoggerFactory().CreateLogger<ReplayService>(), sim.Object, () => now);
    }

    /// <summary>30 frames a second, at about 100 knots</summary>
    private ReplayFrame Fly(double seconds, double climb = 0, bool ground = false, double flaps = 0, bool moves = true, double gear = 1)
    {
        ReplayFrame frame = default;
        for (var n = 0; n < seconds * 30; n++)
        {
            now += TimeSpan.FromSeconds(1 / 30d);
            if (moves)
            {
                latitude += 170d / 30 / 364567;
                altitude = ground ? 60 : altitude + climb / 60 / 30;
                heading = (heading + .1) % 360;
            }
            frame = new(latitude, 115.9, altitude, 0, 0, heading, ground, ground ? 0 : climb, 100, flaps, gear);
            // The sim reports the aircraft where the replay put it
            if (!moves && replays.Clip != null && placed.Count > 0) frame = placed[^1];
            sim.Raise(o => o.Moved += null, sim.Object, frame);
        }
        return frame;
    }

    private void Circuit(double rate = -180)
    {
        Fly(30, ground: true);
        Fly(60, 700, flaps: 1);
        Fly(60, -600);
        Fly(20, rate, flaps: 3);
        Fly(30, ground: true, flaps: 3);
    }

    [TestMethod]
    public void SavesTheTakeoffAndTheLandingByItself()
    {
        Circuit();
        Assert.AreEqual(2, replays.Count);
        var takeoff = replays.Newest(ReplayKind.Takeoff);
        var landing = replays.Newest(ReplayKind.Landing);
        Assert.AreEqual(20, takeoff.Mark, 0.2);
        Assert.AreEqual(55, takeoff.Length, 0.3);
        Assert.AreEqual(40, landing.Mark, 0.2);
        Assert.AreEqual(60, landing.Length, 0.3);
        Assert.AreEqual(-180, landing.Rate);
        Assert.IsTrue(landing.At(landing.Mark + 0.2).IsOnGround);
        Assert.IsFalse(landing.At(landing.Mark - 0.5).IsOnGround);
        Assert.IsTrue(landing.Frames.Length < 60 * 23, "It keeps about 20 frames a second");
    }

    [TestMethod]
    public void ABounceIsOneLandingAndAHopIsNoFlight()
    {
        Fly(10, ground: true);
        Fly(2, 300);
        Fly(10, ground: true);
        Assert.AreEqual(0, replays.Count);
        Fly(60, 500);
        Fly(20, -300);
        Fly(0.5, ground: true);
        Fly(1, 100);
        Fly(25, ground: true);
        Assert.AreEqual(1, replays.Count - 1);
        Assert.AreEqual(-300, replays.Newest(ReplayKind.Landing).Rate);
    }

    [TestMethod]
    public void PlaysTheLandingAndGoesBackToTheFlight()
    {
        Circuit();
        var live = Fly(5, 0, ground: true, flaps: 3);
        placed.Clear();
        Assert.IsTrue(replays.Watch(ReplayKind.Landing));
        sim.Verify(o => o.HoldAircraft(), Times.Once);
        Assert.IsTrue(placed[0].Altitude > 100);

        // The frames it gets back while it plays are its own, so nothing new is saved
        Fly(30, moves: false);
        Assert.AreEqual(30, replays.Time, 0.2);
        Fly(60, moves: false);
        Assert.IsFalse(replays.IsPlaying);
        Assert.AreEqual(replays.Clip.Length, replays.Time);
        Assert.AreEqual(2, replays.Count);
        for (var n = 1; n < placed.Count; n++) Assert.IsTrue(placed[n].Latitude >= placed[n - 1].Latitude);
        Assert.IsTrue(written.Contains(("FLAPS HANDLE INDEX", 3)));
        Assert.IsTrue(written.Any(o => o == ("CAMERA STATE", 3)) && written.Any(o => o == ("CAMERA STATE", 2)));

        Assert.IsTrue(replays.Watch(ReplayKind.Landing), "The same key goes back");
        Assert.IsNull(replays.Clip);
        Assert.AreEqual(live, placed[^1]);
        sim.Verify(o => o.ReleaseAircraft(live), Times.Once);
        Assert.IsFalse(replays.GoLive());
    }

    [TestMethod]
    public void SlowsDownForTheTouchdownUnlessYouTakeOver()
    {
        Circuit();
        replays.Watch(ReplayKind.Landing);
        replays.Skip(39);
        Fly(1, moves: false);
        Assert.AreEqual(39.35, replays.Time, 0.05);
        replays.Look(ReplayView.Cockpit);
        Fly(1, moves: false);
        Assert.AreEqual(40.35, replays.Time, 0.05);
        replays.PlayOrPause();
        Fly(5, moves: false);
        Assert.AreEqual(40.35, replays.Time, 0.05);
    }

    [TestMethod]
    public void SavesTheLastMinuteAndGoesThroughThemAll()
    {
        Assert.IsFalse(replays.Save());
        Assert.IsFalse(replays.WatchNext());
        Assert.IsFalse(replays.PlayOrPause());
        Fly(100, 200);
        Assert.IsTrue(replays.Save());
        Assert.AreEqual(60, replays.Newest(ReplayKind.Moment).Length, 0.2);
        Fly(30, 200);
        Assert.IsTrue(replays.Save());
        replays.WatchNext();
        Assert.AreEqual(2, replays.Number);
        replays.WatchNext();
        Assert.AreEqual(1, replays.Number);
        Assert.IsFalse(replays.Save(), "There is nothing to save while a replay is on");
    }

    [TestMethod]
    public void APauseLeavesNoGapAndANewFlightStartsAgain()
    {
        Fly(40, 200);
        Fly(50, 200, moves: false);
        Fly(10, 200);
        replays.Save();
        var clip = replays.Newest(ReplayKind.Moment);
        Assert.AreEqual(50, clip.Length, 1);

        latitude = -33.9;
        Fly(5, ground: true);
        replays.Save();
        clip = replays.Newest(ReplayKind.Moment);
        Assert.AreEqual(5, clip.Length, 0.3);
    }

    [TestMethod]
    public void LetsGoWhenThePilotLeavesTheFlight()
    {
        Circuit();
        replays.Watch(ReplayKind.Landing);
        sim.Raise(o => o.Moved += null, sim.Object, new ReplayFrame());
        Assert.IsNull(replays.Clip);
        sim.Verify(o => o.ReleaseAircraft(null), Times.Once);

        replays.Watch(ReplayKind.Landing);
        replays.PlayOrPause();
        latitude = -10;
        for (var n = 0; n < 90; n++)
        {
            now += TimeSpan.FromSeconds(1 / 30d);
            sim.Raise(o => o.Moved += null, sim.Object, new ReplayFrame(-10, 115.9, 60, 0, 0, 0, true));
        }
        Assert.IsNull(replays.Clip);
        sim.Verify(o => o.ReleaseAircraft(null), Times.Exactly(2));
    }

    [TestMethod]
    public void TheGearStaysDownForAFlightThatWaitsOnTheGround()
    {
        Fly(30, ground: true);
        Fly(10, 700);
        Fly(60, 700, gear: 0);
        replays.Watch(ReplayKind.Takeoff);
        sim.Verify(o => o.SetGear(true), Times.Once, "It was up, and the takeoff starts with it down");
        Fly(60, moves: false);
        sim.Verify(o => o.SetGear(false), Times.Once);
        replays.GoLive();
        sim.Invocations.Clear();

        now += TimeSpan.FromSeconds(1);
        Fly(60, -600);
        Fly(30, ground: true);
        replays.Watch(ReplayKind.Takeoff);
        Fly(60, moves: false);
        replays.GoLive();
        sim.Verify(o => o.SetGear(It.IsAny<bool>()), Times.Never);
    }

    [TestMethod]
    public void LateFramesOfTheReplayAreNotThePilotsPlace()
    {
        Circuit();
        var live = Fly(5, 0, ground: true, flaps: 3);
        replays.Watch(ReplayKind.Landing);
        var late = placed[^1];
        replays.GoLive();
        sim.Raise(o => o.Moved += null, sim.Object, late);
        replays.Watch(ReplayKind.Landing);
        replays.GoLive();
        sim.Verify(o => o.ReleaseAircraft(live), Times.Exactly(2));
    }

    [TestMethod]
    public void TurnsTheShortWay()
    {
        var from = new ReplayFrame(1, 179.9, 0, 0, 0, 350);
        var half = from.Towards(new(1, -179.9, 0, 0, 0, 10), 0.5);
        Assert.AreEqual(0, half.Heading, 1e-6);
        Assert.AreEqual(180, half.Longitude, 1e-6);
    }
}
