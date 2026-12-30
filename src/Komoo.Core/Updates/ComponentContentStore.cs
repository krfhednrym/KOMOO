using System.Text.Json;

namespace Komoo.Core.Updates;

public sealed record ComponentShortcut(string Title, string Url);

public sealed record HomePageContent(
    string HeadingEn, string SubtitleEn, string HeadingAr, string SubtitleAr);

/// <summary>Reads validated data-only content from installed components.</summary>
public static class ComponentContentStore
{
    private sealed record ShortcutDocument(List<ComponentShortcut>? Items);
    private sealed record HomePageDocument(
        string? HeadingEn, string? SubtitleEn, string? HeadingAr, string? SubtitleAr);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false
    };

    public static HomePageContent LoadHomePageContent(
        string componentsRoot,
        HomePageContent fallback,
        string componentId = "homepage")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentsRoot);
        ArgumentNullException.ThrowIfNull(fallback);
        try
        {
            var state = ComponentUpdateManager.GetComponentState(componentsRoot, componentId);
            if (!state.Enabled || state.ActiveVersion is null)
                return fallback;
            var directory = ComponentUpdateManager.GetActiveComponentDirectory(componentsRoot, componentId);
            if (directory is null)
                return fallback;
            var path = Path.Combine(directory, "homepage.json");
            if (!File.Exists(path))
                return fallback;
            var document = JsonSerializer.Deserialize<HomePageDocument>(File.ReadAllText(path), JsonOptions);
            if (document is null
                || !ValidText(document.HeadingEn, 100)
                || !ValidText(document.SubtitleEn, 240)
                || !ValidText(document.HeadingAr, 100)
                || !ValidText(document.SubtitleAr, 240))
                return fallback;
            return new HomePageContent(
                document.HeadingEn!, document.SubtitleEn!, document.HeadingAr!, document.SubtitleAr!);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException
            or InvalidDataException or ArgumentException or NotSupportedException)
        {
            return fallback;
        }
    }

    private static bool ValidText(string? value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength && !value.Any(char.IsControl);

    public static IReadOnlyList<ComponentShortcut> LoadShortcuts(
        string componentsRoot,
        IReadOnlyList<ComponentShortcut> fallback,
        string componentId = "shortcuts")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentsRoot);
        ArgumentNullException.ThrowIfNull(fallback);

        try
        {
            var state = ComponentUpdateManager.GetComponentState(componentsRoot, componentId);
            if (!state.Enabled || state.ActiveVersion is null)
                return fallback;

            var directory = ComponentUpdateManager.GetActiveComponentDirectory(componentsRoot, componentId);
            if (directory is null)
                return fallback;

            var path = Path.Combine(directory, "shortcuts.json");
            if (!File.Exists(path))
                return fallback;

            var document = JsonSerializer.Deserialize<ShortcutDocument>(File.ReadAllText(path), JsonOptions);
            if (document?.Items is null || document.Items.Count is 0 or > 30)
                return fallback;

            var validated = new List<ComponentShortcut>(document.Items.Count);
            foreach (var item in document.Items)
            {
                if (item is null || string.IsNullOrWhiteSpace(item.Title) || item.Title.Length > 60
                    || item.Title.Any(char.IsControl)
                    || !Uri.TryCreate(item.Url, UriKind.Absolute, out var uri)
                    || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                    return fallback;
                validated.Add(item);
            }

            return validated;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException
            or InvalidDataException or ArgumentException or NotSupportedException)
        {
            return fallback;
        }
    }
}
