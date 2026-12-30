using System.Net.Http.Headers;
using System.Text.Json;

namespace Komoo.Core.Kick;

/// <summary>
/// Resolves Kick's chatroom ID from the public channel endpoint. No cookies,
/// authentication, browser-session access, or Cloudflare bypass is used.
/// Supply the numeric chatroom ID manually if the public endpoint is blocked.
/// </summary>
public sealed class KickChatroomResolver(HttpClient httpClient)
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);

    public async Task<int> ResolveAsync(
        string channelSlug,
        int? manualChatroomId = null,
        CancellationToken cancellationToken = default)
    {
        if (manualChatroomId.HasValue)
        {
            if (manualChatroomId.Value <= 0)
                throw new ArgumentOutOfRangeException(nameof(manualChatroomId));
            return manualChatroomId.Value;
        }

        var slug = ValidateSlug(channelSlug);
        var encodedSlug = Uri.EscapeDataString(slug);

        var chatroomId = await TryResolveEndpointAsync(
            new Uri($"https://kick.com/api/v2/channels/{encodedSlug}"),
            cancellationToken);
        chatroomId ??= await TryResolveEndpointAsync(
            new Uri($"https://kick.com/api/v1/channels/{encodedSlug}"),
            cancellationToken);

        return chatroomId ?? throw new KickChatroomResolutionException(
            slug,
            "Kick did not return chatroom.id from its public channel endpoint. " +
            "The endpoint may be unavailable or blocked by Cloudflare; provide the numeric Chatroom ID manually.");
    }

    private async Task<int?> TryResolveEndpointAsync(Uri uri, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.UserAgent.ParseAdd("KOMOO/0.1");

        try
        {
            using var response = await httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                timeout.Token);
            if (!response.IsSuccessStatusCode) return null;

            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: timeout.Token);
            if (!document.RootElement.TryGetProperty("chatroom", out var chatroom)
                || !chatroom.TryGetProperty("id", out var id))
                return null;

            if (id.ValueKind == JsonValueKind.Number && id.TryGetInt32(out var numericId) && numericId > 0)
                return numericId;
            if (id.ValueKind == JsonValueKind.String
                && int.TryParse(id.GetString(), out numericId)
                && numericId > 0)
                return numericId;

            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string ValidateSlug(string? channelSlug)
    {
        var slug = channelSlug?.Trim() ?? string.Empty;
        if (slug.Length is < 1 or > 50
            || slug.Any(character =>
                !char.IsAsciiLetterOrDigit(character) && character is not '_' and not '-'))
            throw new ArgumentException("Enter a valid Kick channel slug.", nameof(channelSlug));

        return slug;
    }
}

public sealed class KickChatroomResolutionException(string channelSlug, string message)
    : Exception(message)
{
    public string ChannelSlug { get; } = channelSlug;
}
