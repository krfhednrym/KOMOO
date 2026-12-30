// Variant selection and estimate logic adapted from TubeSize (commit 3cf8e20, hlsParser.ts),
// MIT License, Copyright (c) 2026 Mohamed Sayed. See docs/DEPENDENCIES_AND_LICENSES.md.
using System.Globalization;
using System.Text.RegularExpressions;

namespace Komoo.Core.Usage;

/// <summary>One quality of a stream. All sizes are estimates from the playlist, never measurements.</summary>
public sealed record StreamQuality(int Height, double Bandwidth)
{
    public double BytesPerSecond => Bandwidth / 8;
    public long EstimateBytes(TimeSpan duration) =>
        duration <= TimeSpan.Zero ? 0 : (long)Math.Round(BytesPerSecond * duration.TotalSeconds);
}

public static partial class HlsEstimator
{
    [GeneratedRegex("""([A-Z0-9-]+)=("[^"]*"|[^,]*)""")]
    private static partial Regex Attribute();

    /// <summary>Qualities listed in a master playlist, highest first. Empty if it is not one.</summary>
    public static IReadOnlyList<StreamQuality> ParseMaster(string playlist)
    {
        var best = new Dictionary<int, double>();
        foreach (var line in playlist.Split('\n', StringSplitOptions.TrimEntries))
        {
            const string tag = "#EXT-X-STREAM-INF:";
            if (!line.StartsWith(tag, StringComparison.Ordinal)) continue;
            var attributes = new Dictionary<string, string>();
            foreach (Match m in Attribute().Matches(line[tag.Length..]))
                attributes[m.Groups[1].Value] = m.Groups[2].Value.Trim('"');

            var bandwidth = Positive(attributes, "AVERAGE-BANDWIDTH") ?? Positive(attributes, "BANDWIDTH");
            if (bandwidth is null) continue;

            var height = 0;
            if (attributes.TryGetValue("RESOLUTION", out var size))
            {
                var parts = size.Split('x');
                if (parts.Length == 2) int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out height);
            }
            if (!best.TryGetValue(height, out var current) || bandwidth > current) best[height] = bandwidth.Value;
        }
        // Drop the unsized (audio-only) entry when real video qualities exist.
        if (best.Keys.Any(h => h > 0)) best.Remove(0);
        return best.OrderByDescending(p => p.Key).Select(p => new StreamQuality(p.Key, p.Value)).ToArray();
    }

    private static double? Positive(Dictionary<string, string> attributes, string name) =>
        attributes.TryGetValue(name, out var text)
        && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
        && double.IsFinite(value) && value > 0 ? value : null;
}
