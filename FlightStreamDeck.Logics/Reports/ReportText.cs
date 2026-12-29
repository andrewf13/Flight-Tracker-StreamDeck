using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FlightStreamDeck.Logics.Reports;

/// <summary>Gathers the plugin's log for a problem report, without anything that says who or where you are.</summary>
public static partial class ReportText
{
    public const int MostBytes = 512 * 1024;

    /// <param name="presses">The last keys pressed, oldest first</param>
    public static string Gather(string folder, IEnumerable<string> presses)
    {
        var text = new StringBuilder("===== last keys pressed =====\n").AppendJoin('\n', presses).Append("\n===== log =====\n");
        if (Directory.Exists(folder))
        {
            // The newest two, because a flight can carry on past midnight
            foreach (var file in new DirectoryInfo(folder).GetFiles("*.log").OrderByDescending(o => o.Name, StringComparer.Ordinal).Take(2).Reverse())
            {
                text.Append(ReadEnd(file.FullName, MostBytes)).Append('\n');
            }
        }
        return Clean(text.ToString(), Environment.UserName, Environment.MachineName);
    }

    private static string ReadEnd(string path, int most)
    {
        // The logger still has the file open
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var isCut = stream.Length > most;
        if (isCut) stream.Seek(-most, SeekOrigin.End);
        var text = new StreamReader(stream, Encoding.UTF8).ReadToEnd();
        return isCut ? text[(text.IndexOf('\n') + 1)..] : text;
    }

    public static string Clean(string text, params string[] names)
    {
        text = UserFolder().Replace(text, "$1<user>");
        text = FlightPlan().Replace(text, "$1<removed>");
        text = Email().Replace(text, "<email>");
        text = Address().Replace(text, "$1.$2.x.x");
        foreach (var name in names.Where(o => o.Length > 2))
        {
            text = Regex.Replace(text, $@"(?<!\w){Regex.Escape(name)}(?!\w)", "<user>", RegexOptions.IgnoreCase);
        }
        return text;
    }

    [GeneratedRegex(@"([A-Z]:[\\/]+Users[\\/]+)[^\\/\r\n""<>|]+", RegexOptions.IgnoreCase)]
    private static partial Regex UserFolder();

    // Its name says where you were flying
    [GeneratedRegex(@"(Receive flight plan )[^\r\n]+")]
    private static partial Regex FlightPlan();

    [GeneratedRegex(@"[\w.%+-]+@[\w-]+(\.[\w-]+)+")]
    private static partial Regex Email();

    [GeneratedRegex(@"\b(\d{1,3})\.(\d{1,3})\.\d{1,3}\.\d{1,3}\b")]
    private static partial Regex Address();
}
