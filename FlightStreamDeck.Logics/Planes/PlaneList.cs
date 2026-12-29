using System;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace FlightStreamDeck.Logics.Planes;

/// <param name="Label">What the key shows</param>
/// <param name="File">The profile that comes with the plugin, without its folder or ending</param>
/// <param name="Match">Names to look for. With <c>+</c> between words, all of them have to be there.</param>
public record Plane(string Label, string File, string[] Match)
{
    public string Profile => PlaneList.Folder + File;
}

/// <summary>Finds the ready-made pages for the aircraft in the sim. The list is written by tools/profiles.</summary>
public static class PlaneList
{
    public const string Folder = "Profiles/Aircraft/";

    /// <summary>Works in any aircraft, and is where a new user starts</summary>
    public const string Home = Folder + "Quick-start";

    private static readonly Lazy<Plane[]> planes = new(() =>
    {
        using var reader = new StreamReader(IconLibrary.Open("planes.json"));
        return JsonConvert.DeserializeObject<Plane[]>(reader.ReadToEnd())!;
    });

    public static IReadOnlyList<Plane> All => planes.Value;

    /// <param name="text">What the sim calls the aircraft: its folder, title and model, in any order</param>
    public static Plane? Find(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var (letters, edges) = Join(text);
        // The longest name wins, so an A320neo by FlyByWire isn't taken for the sim's own
        return All
            .Select(plane => (plane, score: plane.Match.Max(match => Score(match, letters, edges))))
            .Where(o => o.score > 0)
            .OrderByDescending(o => o.score)
            .FirstOrDefault().plane;
    }

    private static int Score(string match, string letters, HashSet<int> edges)
    {
        var score = 0;
        foreach (var part in match.Split('+'))
        {
            var word = Join(part).letters;
            if (!Contains(letters, edges, word)) return 0;
            score += word.Length;
        }
        return score;
    }

    /// <summary>"C-152" and "C152" are the same, but "C152" isn't part of "AC1520"</summary>
    private static bool Contains(string letters, HashSet<int> edges, string word)
    {
        for (var at = letters.IndexOf(word, StringComparison.Ordinal); at >= 0; at = letters.IndexOf(word, at + 1, StringComparison.Ordinal))
        {
            if (edges.Contains(at) && edges.Contains(at + word.Length)) return true;
        }
        return false;
    }

    /// <returns>Only the letters and digits, and the places where a word starts or ends</returns>
    private static (string letters, HashSet<int> edges) Join(string text)
    {
        var letters = new StringBuilder();
        var edges = new HashSet<int> { 0 };
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(c)) letters.Append(char.ToLowerInvariant(c));
            else if (char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) edges.Add(letters.Length);
        }
        edges.Add(letters.Length);
        return (letters.ToString(), edges);
    }
}
