using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Komoo.Core.Subtitles;

public sealed record SubtitleCue(TimeSpan Start, TimeSpan End, string Text);

/// <summary>Reads and writes SRT and WebVTT, keeping every cue's timing.</summary>
public static partial class SubtitleFile
{
    [GeneratedRegex(@"^\s*((?:\d+:)?\d{1,2}:\d{2}[.,]\d{1,3})\s*-->\s*((?:\d+:)?\d{1,2}:\d{2}[.,]\d{1,3})")]
    private static partial Regex Timing();

    [GeneratedRegex(@"^(NOTE|STYLE|REGION)(\s|$)")]
    private static partial Regex BlockStart();

    /// <summary>Accepts both formats. Damaged blocks, NOTE and STYLE blocks are skipped.</summary>
    public static IReadOnlyList<SubtitleCue> Parse(string content)
    {
        var lines = content.TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var cues = new List<SubtitleCue>();
        var vtt = lines[0].StartsWith("WEBVTT", StringComparison.Ordinal);
        for (var i = 0; i < lines.Length; i++)
        {
            // NOTE and STYLE blocks may hold anything, so skip them up to their blank line.
            if (vtt && (i == 0 || lines[i - 1].Trim().Length == 0) && BlockStart().IsMatch(lines[i]))
            {
                while (i + 1 < lines.Length && lines[i + 1].Trim().Length > 0) i++;
                continue;
            }
            var match = Timing().Match(lines[i]);
            if (!match.Success || Time(match.Groups[1].Value) is not { } start || Time(match.Groups[2].Value) is not { } end)
                continue;
            var text = new List<string>();
            while (i + 1 < lines.Length && lines[i + 1].Trim().Length > 0 && !Timing().IsMatch(lines[i + 1]))
                text.Add(lines[++i].TrimEnd());
            if (end > start && text.Count > 0) cues.Add(new(start, end, string.Join('\n', text)));
        }
        return cues;
    }

    public static string WriteSrt(IEnumerable<SubtitleCue> cues)
    {
        var output = new StringBuilder();
        var number = 1;
        foreach (var cue in cues)
            output.Append(number++).Append('\n')
                .Append(Format(cue.Start, ',')).Append(" --> ").Append(Format(cue.End, ',')).Append('\n')
                .Append(Clean(cue.Text)).Append("\n\n");
        return output.ToString();
    }

    public static string WriteVtt(IEnumerable<SubtitleCue> cues)
    {
        var output = new StringBuilder("WEBVTT\n\n");
        foreach (var cue in cues)
            output.Append(Format(cue.Start, '.')).Append(" --> ").Append(Format(cue.End, '.')).Append('\n')
                .Append(Clean(cue.Text).Replace("-->", "→")).Append("\n\n");
        return output.ToString();
    }

    /// <summary>Delay adjustment. Cues that would end before the start of the video are dropped.</summary>
    public static IReadOnlyList<SubtitleCue> Shift(IEnumerable<SubtitleCue> cues, TimeSpan delay) =>
        cues.Where(c => c.End + delay > TimeSpan.Zero)
            .Select(c => c with { Start = Max(c.Start + delay, TimeSpan.Zero), End = c.End + delay })
            .ToArray();

    private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;

    // A blank line would end the cue early.
    private static string Clean(string text) =>
        string.Join('\n', text.Replace("\r", "").Split('\n').Where(l => l.Trim().Length > 0));

    private static string Format(TimeSpan t, char mark) => string.Create(CultureInfo.InvariantCulture,
        $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}{mark}{t.Milliseconds:000}");

    private static TimeSpan? Time(string value)
    {
        var parts = value.Replace(',', '.').Split(':');
        var seconds = parts[^1].Split('.');
        if (!int.TryParse(seconds[0], out var s) || !int.TryParse(parts[^2], out var m) || m > 59 || s > 59) return null;
        var h = 0;
        if (parts.Length == 3 && (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out h) || h > 999)) return null;
        if (parts.Length is < 2 or > 3) return null;
        var milliseconds = int.Parse(seconds[1].PadRight(3, '0'), CultureInfo.InvariantCulture);
        // TimeSpan's (days, hours, ...) constructor restricts the hours argument
        // to 0..23. Subtitle timestamps can legitimately exceed 24 hours.
        var totalSeconds = checked((long)h * 3600 + (long)m * 60 + s);
        return TimeSpan.FromTicks(checked(totalSeconds * TimeSpan.TicksPerSecond
            + milliseconds * TimeSpan.TicksPerMillisecond));
    }
}
