using System.Text.RegularExpressions;
using KickLib.Client.Models.Events.Chatroom;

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
    DateTime CreatedAtUtc,
    string Color,
    IReadOnlyList<KickChatBadge> Badges,
    IReadOnlyList<KickChatSegment> Segments);

public static class KickChatMessageMapper
{
    public static KickChatMessage From(ChatMessageEvent source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var sender = source.Sender ?? new MessageSender();
        var identity = sender.Identity ?? new SenderIdentity();
        var content = source.Content ?? string.Empty;
        var createdAt = source.CreatedAt.Kind == DateTimeKind.Utc
            ? source.CreatedAt
            : source.CreatedAt.ToUniversalTime();

        var badges = (identity.Badges ?? [])
            .Where(badge => badge is not null)
            .Select(badge => new KickChatBadge(
                badge.Type.ToString(),
                badge.Text ?? string.Empty,
                badge.Count))
            .ToArray();

        return new KickChatMessage(
            source.Id ?? string.Empty,
            source.ChatroomId,
            sender.Id,
            sender.Username ?? string.Empty,
            sender.Slug ?? string.Empty,
            content,
            createdAt,
            identity.Color ?? string.Empty,
            badges,
            KickChatContentParser.Parse(content));
    }
}

public static class KickChatContentParser
{
    private static readonly Regex EmotePattern = new(
        @"\\[emote:(?<id>\\d+):(?<name>[^\\]]+)\\]",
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
