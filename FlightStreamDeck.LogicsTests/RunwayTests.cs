using FlightStreamDeck.Logics.Runways;
using System;
using System.Linq;

namespace FlightStreamDeck.Logics.Tests;

[TestClass]
public class RunwayTests
{
    private static readonly RunwayMap map = RunwayMap.Load();

    private static RunwayEnd End(string airport, string name)
    {
        // Every airport used here is inside one of these areas
        (double, double)[] places = [(-31.94, 115.96), (33.94, -118.4), (-33.95, 151.18)];
        return places.SelectMany(p => map.Near(p.Item1, p.Item2)).First(o => o.Airport == airport && o.Name == name);
    }

    /// <summary>An aircraft lined up with a runway, some miles out and some feet to the right</summary>
    private static AircraftStatus At(RunwayEnd end, double miles, double right = 0, double height = 1000, double turn = 0, bool ground = false)
    {
        var (sin, cos) = Math.SinCos(end.Heading * Math.PI / 180);
        var along = end.Displaced - miles * RunwayEnd.FeetPerMile;
        var (north, east) = (along * cos - right * sin, along * sin + right * cos);
        return new()
        {
            Latitude = end.Latitude + north / 60 / RunwayEnd.FeetPerMile,
            Longitude = end.Longitude + east / 60 / RunwayEnd.FeetPerMile / Math.Cos(end.Latitude * Math.PI / 180),
            TrueHeading = (end.Heading + turn + 360) % 360, Altitude = height + (end.Elevation ?? 0), AltitudeAboveGround = height, IsOnGround = ground, GroundSpeed = 90
        };
    }

    private static RunwayView See(AircraftStatus status)
    {
        var tracker = new RunwayTracker(() => map);
        tracker.Update(status);
        return tracker.View;
    }

    [TestMethod]
    public void ReadsTheMap()
    {
        Assert.IsTrue(map.Count > 30000);
        var end = End("YPPH", "21");
        Assert.AreEqual(11299, end.Length, 60);
        Assert.AreEqual(194, end.Heading, 2);
        Assert.AreEqual("03", end.Opposite);
    }

    [DataTestMethod]
    [DataRow("YPPH", "21")]
    [DataRow("YPPH", "06")]
    [DataRow("YPJT", "24R")]
    [DataRow("KLAX", "25L")]
    [DataRow("KLAX", "25R")]
    [DataRow("KLAX", "24L")]
    [DataRow("YSSY", "34L")]
    [DataRow("YSSY", "34R")]
    public void FindsTheRunwayAhead(string airport, string name)
    {
        foreach (var miles in new[] { 7, 3, 1, .3 })
        {
            var view = See(At(End(airport, name), miles, right: 60, turn: 4));
            Assert.AreEqual((airport, name, RunwayPhase.Approach), (view.Runway!.Airport, view.Runway.Name, view.Phase), $"{miles} miles");
            Assert.AreEqual(miles, view.Distance / RunwayEnd.FeetPerMile, .05);
            Assert.AreEqual(60, view.Right, 8);
        }
    }

    [TestMethod]
    public void KnowsWhenItIsOnTheRunway()
    {
        var end = End("YPPH", "21");
        var view = See(At(end, -.5, height: 0, ground: true));
        Assert.AreEqual(RunwayPhase.OnRunway, view.Phase);
        Assert.AreEqual("21", view.Runway!.Name);
        Assert.AreEqual(end.Length - end.Displaced - 3038, view.Remaining, 30);
        // The other way along the same runway
        Assert.AreEqual("03", See(At(end, -.5, height: 0, ground: true, turn: 180)).Runway!.Name);
        // On the grass beside it
        Assert.AreEqual(RunwayPhase.None, See(At(end, -.5, right: 900, height: 0, ground: true)).Phase);
    }

    [TestMethod]
    public void ShowsNothingWhenNoRunwayIsAhead()
    {
        var end = End("YPPH", "21");
        Assert.AreEqual(RunwayPhase.None, See(new AircraftStatus { Latitude = -40, Longitude = 90 }).Phase);
        Assert.AreEqual(RunwayPhase.None, See(new AircraftStatus()).Phase);
        Assert.AreNotEqual("21", See(At(end, 4, turn: 180)).Runway?.Name);
    }

    [DataTestMethod]
    [DataRow(4.2, 4)]
    [DataRow(3.3, 3)]
    [DataRow(3.0, 2)]
    [DataRow(2.7, 1)]
    [DataRow(2.0, 0)]
    public void LightsMatchTheGlidepath(double angle, int white)
    {
        var height = Math.Tan(angle * Math.PI / 180) * (3 * RunwayEnd.FeetPerMile + 1000);
        Assert.AreEqual(white, See(At(End("YPPH", "21"), 3, height: height)).WhiteLights);
    }

    [TestMethod]
    public void SaysWhichSideTheWindIsOn()
    {
        var end = End("YPPH", "21");
        var status = At(end, 3);
        (status.WindVelocity, status.WindDirection) = (10 / .592484, end.Heading + 90);
        Assert.AreEqual(10, See(status).Crosswind, .01);
        status.WindDirection = end.Heading - 30;
        Assert.AreEqual(-5, See(status).Crosswind, .01);
        Assert.AreEqual(120, See(status).Time!.Value.TotalSeconds, 1);
    }

    [TestMethod]
    public void KeepsAChosenRunwayUntilToldOtherwise()
    {
        var tracker = new RunwayTracker(() => map);
        tracker.Update(At(End("YPPH", "21"), 3));
        tracker.Next();
        Assert.IsTrue(tracker.View.Locked);
        var first = tracker.View.Runway;
        tracker.Update(At(End("YPPH", "21"), 2.5));
        Assert.AreEqual(first, tracker.View.Runway);
        tracker.Next();
        Assert.AreNotEqual(first, tracker.View.Runway);
        tracker.Automatic();
        Assert.IsFalse(tracker.View.Locked);
        Assert.AreEqual("21", tracker.View.Runway!.Name);
        // It comes back to choosing by itself after the last one
        for (var n = 0; n < 200; n++)
        {
            tracker.Next();
            if (!tracker.View.Locked) return;
        }
        Assert.Fail("never came back");
    }

    [TestMethod]
    public void DrawsEveryPartWithoutRedrawingTheRest()
    {
        var images = new ImageLogic();
        var end = End("YPPH", "21");
        string[] Row(double miles) => Enumerable.Range(0, 5).Select(n => images.GetRunwayImage(See(At(end, miles, height: miles * 318)), "", n)).ToArray();
        var (before, after) = (Row(3.4), Row(3.35));
        Assert.AreEqual(1, before.Zip(after).Count(o => o.First != o.Second), "only the key with the aircraft should change");
        foreach (var type in new[] { "Runway", "Distance", "Height", "Time", "Wind", "Part3" }) Assert.IsTrue(images.GetRunwayImage(RunwayView.Nothing, type, 0).Length > 500);
    }
}
