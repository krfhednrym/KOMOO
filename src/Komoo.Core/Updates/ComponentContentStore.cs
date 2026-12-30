using System.Text.Json;

namespace Komoo.Core.Updates;

public sealed record ComponentShortcut(string Title, string Url);

/// <summary>Reads validated data-only shortcut content from an installed component.</summary>
public static class ComponentContentStore
{
    private sealed record ShortcutDocument(List<ComponentShortcut>? Items);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false
    };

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
