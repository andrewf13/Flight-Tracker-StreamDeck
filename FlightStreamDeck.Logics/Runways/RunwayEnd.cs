using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace FlightStreamDeck.Logics.Runways;

/// <summary>One direction of a runway: where you would touch down on 21, say, and not 03.</summary>
/// <param name="Elevation">Feet above the sea, if known</param>
/// <param name="Displaced">Feet from the start of the tarmac to the landing threshold</param>
/// <param name="Heading">True, in degrees</param>
/// <param name="Length">Whole length in feet</param>
public record RunwayEnd(string Airport, string Name, string Opposite, double Latitude, double Longitude, double? Elevation, double Displaced, double Heading, double Length, double Width)
{
    public const double FeetPerMile = 6076.12;

    /// <summary>Feet along the runway from the start of the tarmac, and feet to the right of the centreline</summary>
    public (double along, double right) Locate(double latitude, double longitude)
    {
        var (north, east) = Offset(Latitude, Longitude, latitude, longitude);
        var (sin, cos) = Math.SinCos(Heading * Math.PI / 180);
        return (north * cos + east * sin, east * cos - north * sin);
    }

    /// <summary>Good to a few feet over the ten miles this is used for</summary>
    internal static (double north, double east) Offset(double fromLatitude, double fromLongitude, double latitude, double longitude)
    {
        var east = (longitude - fromLongitude + 540) % 360 - 180;
        return ((latitude - fromLatitude) * 60 * FeetPerMile, east * 60 * FeetPerMile * Math.Cos((latitude + fromLatitude) / 2 * Math.PI / 180));
    }
}

/// <summary>The world's runways, from OurAirports. Read the first time a runway key shows.</summary>
public class RunwayMap
{
    private const int RecordSize = 39;
    private readonly Dictionary<(int, int), List<RunwayEnd>> cells = new();

    public RunwayMap(IEnumerable<RunwayEnd> ends)
    {
        foreach (var end in ends)
        {
            var (y, x) = Cell(end.Latitude, end.Longitude);
            var cell = (y, Wrap(x));
            if (!cells.TryGetValue(cell, out var list)) cells[cell] = list = [];
            list.Add(end);
        }
    }

    public int Count => cells.Values.Sum(o => o.Count);

    public static RunwayMap Load()
    {
        using var file = new GZipStream(IconLibrary.Open("runways.bin"), CompressionMode.Decompress);
        using var all = new MemoryStream();
        file.CopyTo(all);
        return new RunwayMap(Read(all.ToArray()));
    }

    private static IEnumerable<RunwayEnd> Read(byte[] data)
    {
        for (var at = 0; at + RecordSize <= data.Length; at += RecordSize)
        {
            string Text(int from, int length) => Encoding.ASCII.GetString(data, at + from, length).TrimEnd('\0');
            (double latitude, double longitude, double? elevation, double displaced) End(int from)
            {
                var span = data.AsSpan(at + from);
                var elevation = BinaryPrimitives.ReadInt16LittleEndian(span[8..]);
                return (BinaryPrimitives.ReadInt32LittleEndian(span) / 1e7, BinaryPrimitives.ReadInt32LittleEndian(span[4..]) / 1e7,
                    elevation == short.MinValue ? null : elevation, BinaryPrimitives.ReadUInt16LittleEndian(span[10..]));
            }

            var (airport, low, high) = (Text(0, 7), Text(7, 3), Text(10, 3));
            var (a, b) = (End(13), End(25));
            var width = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(at + 37));
            var (north, east) = RunwayEnd.Offset(a.latitude, a.longitude, b.latitude, b.longitude);
            var (length, heading) = (Math.Sqrt(north * north + east * east), (Math.Atan2(east, north) * 180 / Math.PI + 360) % 360);
            yield return new(airport, low, high, a.latitude, a.longitude, a.elevation, a.displaced, heading, length, width);
            yield return new(airport, high, low, b.latitude, b.longitude, b.elevation, b.displaced, (heading + 180) % 360, length, width);
        }
    }

    /// <summary>Everything within about 15 miles, and some a little further</summary>
    public IEnumerable<RunwayEnd> Near(double latitude, double longitude)
    {
        const double reach = 0.25;
        var across = reach / Math.Max(0.1, Math.Cos(latitude * Math.PI / 180));
        var (south, west) = Cell(latitude - reach, longitude - across);
        var (north, east) = Cell(latitude + reach, longitude + across);
        for (var y = south; y <= north; y++)
        {
            for (var x = west; x <= east; x++)
            {
                if (cells.TryGetValue((y, Wrap(x)), out var list)) foreach (var end in list) yield return end;
            }
        }
    }

    // Half a degree each way. Wrap joins the columns up at the date line.
    private static (int, int) Cell(double latitude, double longitude) => ((int)Math.Floor(latitude * 2), (int)Math.Floor(longitude * 2));
    private static int Wrap(int column) => (column % 720 + 720) % 720;
}
