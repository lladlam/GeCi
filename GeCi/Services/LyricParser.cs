using System.Text.RegularExpressions;
using GeCi.Models;

namespace GeCi.Services;

public static partial class LyricParser
{
    [GeneratedRegex(@"\[(\d+):(\d+)(?:\.(\d+))?\]")]
    private static partial Regex TimestampRegex();

    [GeneratedRegex(@"\[(\d+):(\d+)(?:\.(\d+))?\](.*)")]
    private static partial Regex LyricLineRegex();

    public static List<LyricLine> ParseLrc(string lrcText, string? translationText = null)
    {
        var lines = new List<LyricLine>();
        if (string.IsNullOrWhiteSpace(lrcText)) return lines;

        var translationMap = new Dictionary<long, string>();
        if (!string.IsNullOrWhiteSpace(translationText))
        {
            foreach (var tLine in translationText.Split('\n'))
            {
                var tMatch = LyricLineRegex().Match(tLine.Trim());
                if (tMatch.Success)
                {
                    var tTs = ParseTimestamp(tMatch.Groups[1].Value, tMatch.Groups[2].Value, tMatch.Groups[3].Value);
                    var tContent = tMatch.Groups[4].Value.Trim();
                    if (!string.IsNullOrEmpty(tContent))
                    {
                        translationMap[tTs] = tContent;
                    }
                }
            }
        }

        foreach (var line in lrcText.Split('\n'))
        {
            var trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;

            var match = LyricLineRegex().Match(trimmed);
            if (!match.Success) continue;

            var timestamp = ParseTimestamp(match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value);
            var content = match.Groups[4].Value.Trim();

            if (string.IsNullOrEmpty(content)) continue;
            if (content.Contains("纯音乐") || content.Contains("此歌曲为没有填词")) continue;

            translationMap.TryGetValue(timestamp, out var translation);
            lines.Add(new LyricLine
            {
                TimestampMs = timestamp,
                Text = content,
                Translation = translation
            });
        }

        return lines.OrderBy(l => l.TimestampMs).ToList();
    }

    private static long ParseTimestamp(string minutes, string seconds, string? milliseconds)
    {
        var m = long.Parse(minutes);
        var s = long.Parse(seconds);
        var ms = 0L;
        if (!string.IsNullOrEmpty(milliseconds))
        {
            if (milliseconds.Length == 1) ms = long.Parse(milliseconds) * 100;
            else if (milliseconds.Length == 2) ms = long.Parse(milliseconds) * 10;
            else if (milliseconds.Length >= 3) ms = long.Parse(milliseconds[..3]);
        }
        return (m * 60 + s) * 1000 + ms;
    }

    public static int FindCurrentLineIndex(List<LyricLine> lines, long positionMs)
    {
        if (lines.Count == 0) return -1;

        var idx = -1;
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].TimestampMs <= positionMs)
                idx = i;
            else
                break;
        }
        return idx;
    }
}
