using System.Text.Json;
using System.Text.RegularExpressions;

namespace Komoo.Core.Kick;

public enum KickChatSegmentKind
{
    Text,
    Emote
}

public sealed record KickChatSegment(
    KickChatSegmentKind Kind,
    string Text,
    int? EmoteId = null,
    string? EmoteName = null);

public sealed record KickChatBadge(string Type, string Text, int? Count);

public sealed record KickChatMessage(
    string Id,
    int ChatroomId,
    int SenderId,
    string Username,
    string Slug,
    string Content,
    DateTimeOffset CreatedAtUtc,
    string Color,
    IReadOnlyList<KickChatBadge> Badges,
    IReadOnlyList<KickChatSegment> Segments);

public static class KickChatMessageParser
{
    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = 32
    };

    public static KickChatMessage? ParseMessage(string json)
    {
        using var document = JsonDocument.Parse(json, JsonOptions);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return null;

        var sender = GetObject(root, "sender");
        var identity = GetObject(sender, "identity");
        var content = GetString(root, "content") ?? string.Empty;
        var createdAt = GetDateTimeOffset(root, "created_at") ?? DateTimeOffset.UtcNow;

        return new KickChatMessage(
            GetString(root, "id") ?? string.Empty,
            GetInt32(root, "chatroom_id"),
            GetInt32(sender, "id"),
            GetString(sender, "username") ?? string.Empty,
            GetString(sender, "slug") ?? string.Empty,
            content,
            createdAt.ToUniversalTime(),
            GetString(identity, "color") ?? string.Empty,
            ParseBadges(identity),
            KickChatContentParser.Parse(content));
    }

    public static string? ParseDeletedMessageId(string json)
    {
        using var document = JsonDocument.Parse(json, JsonOptions);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return null;

        var message = GetObject(root, "message");
        return GetString(message, "id") ?? GetString(root, "id");
    }

    private static IReadOnlyList<KickChatBadge> ParseBadges(JsonElement identity)
    {
        if (identity.ValueKind != JsonValueKind.Object
            || !identity.TryGetProperty("badges", out var badges)
            || badges.ValueKind != JsonValueKind.Array)
            return [];

        var result = new List<KickChatBadge>();
        foreach (var badge in badges.EnumerateArray())
        {
            if (badge.ValueKind != JsonValueKind.Object) continue;
            result.Add(new KickChatBadge(
                GetString(badge, "type") ?? string.Empty,
                GetString(badge, "text") ?? string.Empty,
                TryGetInt32(badge, "count")));
        }
        return result;
    }

    private static JsonElement GetObject(JsonElement parent, string property) =>
        parent.ValueKind == JsonValueKind.Object
        && parent.TryGetProperty(property, out var value)
        && value.ValueKind == JsonValueKind.Object
            ? value
            : default;

    private static string? GetString(JsonElement parent, string property)
    {
        if (parent.ValueKind != JsonValueKind.Object
            || !parent.TryGetProperty(property, out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.ToString(),
            _ => null
        };
    }

    private static int GetInt32(JsonElement parent, string property) =>
        TryGetInt32(parent, property) ?? 0;

    private static int? TryGetInt32(JsonElement parent, string property)
    {
        if (parent.ValueKind != JsonValueKind.Object
            || !parent.TryGetProperty(property, out var value))
            return null;

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            return number;
        if (value.ValueKind == JsonValueKind.String
            && int.TryParse(value.GetString(), out number))
            return number;
        return null;
    }

    private static DateTimeOffset? GetDateTimeOffset(JsonElement parent, string property)
    {
        var value = GetString(parent, property);
        return DateTimeOffset.TryParse(value, out var date) ? date : null;
    }
}

public static class KickChatContentParser
{
    private static readonly Regex EmotePattern = new(
        @"\[emote:(?<id>\d+):(?<name>[^\]]+)\]",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public static IReadOnlyList<KickChatSegment> Parse(string? content)
    {
        if (string.IsNullOrEmpty(content))
            return [];

        var segments = new List<KickChatSegment>();
        var cursor = 0;

        foreach (Match match in EmotePattern.Matches(content))
        {
            if (!int.TryParse(match.Groups["id"].Value, out var emoteId))
                continue;

            if (match.Index > cursor)
                segments.Add(new KickChatSegment(
                    KickChatSegmentKind.Text,
                    content[cursor..match.Index]));

            segments.Add(new KickChatSegment(
                KickChatSegmentKind.Emote,
                match.Value,
                emoteId,
                match.Groups["name"].Value));
            cursor = match.Index + match.Length;
        }

        if (cursor < content.Length)
            segments.Add(new KickChatSegment(KickChatSegmentKind.Text, content[cursor..]));

        if (segments.Count == 0)
            segments.Add(new KickChatSegment(KickChatSegmentKind.Text, content));

        return segments;
    }
}
