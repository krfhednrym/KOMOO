using System.Text.Json;

namespace Komoo.Core;

public sealed class AppSettings
{
    public string Language { get; set; } = "ar";
    /// <summary>Folder for large data (browser profile, cache, later models and downloads).</summary>
    public string? DataFolder { get; set; }
    /// <summary>Set by the user; data is moved on next start, before anything locks it.</summary>
    public string? PendingDataFolder { get; set; }
    /// <summary>Last destination whose migration failed; retained for diagnostics, not retried automatically.</summary>
    public string? LastFailedDataFolder { get; set; }
    /// <summary>Short reason for the most recent failed data-folder migration.</summary>
    public string? LastDataFolderMoveError { get; set; }
    /// <summary>Automatically suspend eligible inactive browser tabs.</summary>
    public bool MemorySaverEnabled { get; set; } = true;
    /// <summary>Open Kick's native Daily Reward dialog once per UTC day when its top-bar claim button becomes available.</summary>
    public bool KickMonitorEnabled { get; set; } = true;
    /// <summary>Enable the in-page Apache-licensed KOMOO Kick Tools extension.</summary>
    public bool KickEnhancerEnabled { get; set; } = true;
    /// <summary>Minutes of inactivity before an eligible background tab is suspended.</summary>
    public int MemorySaverIdleMinutes { get; set; } = 15; // legacy setting; the UI now uses a fixed safe idle threshold.
    public List<HomeShortcut> HomeShortcuts { get; set; } = [];
    public bool HomeShortcutsCustomized { get; set; }

    /// <summary>A working copy for the shortcut manager, starting with what the home page shows now.</summary>
    public List<HomeShortcut> BeginShortcutEdit(IReadOnlyList<HomeShortcut> defaults) =>
        (HomeShortcutsCustomized ? HomeShortcuts : defaults).Select(x => new HomeShortcut { Title = x.Title, Url = x.Url }).ToList();

    /// <summary>Applies the edited list only if it differs, so just opening the manager changes nothing.</summary>
    public bool EndShortcutEdit(IReadOnlyList<HomeShortcut> defaults, List<HomeShortcut> edited)
    {
        var before = HomeShortcutsCustomized ? HomeShortcuts : defaults;
        if (before.Select(x => (x.Title, x.Url)).SequenceEqual(edited.Select(x => (x.Title, x.Url)))) return false;
        HomeShortcuts = edited;
        HomeShortcutsCustomized = true;
        return true;
    }
}

public sealed class HomeShortcut
{
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";

    public static List<HomeShortcut> Defaults() =>
    [
        new() { Title = "YouTube", Url = "https://www.youtube.com/" },
        new() { Title = "Kick", Url = "https://kick.com/" },
        new() { Title = "Google", Url = "https://www.google.com/" },
        new() { Title = "GitHub", Url = "https://github.com/" }
    ];
}

public sealed class SettingsStore(string path)
{
    public AppSettings Load()
    {
        if (!File.Exists(path)) return new AppSettings();
        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) ?? new AppSettings();
            settings.HomeShortcuts ??= [];
            settings.HomeShortcuts = settings.HomeShortcuts
                .Where(item => item is not null && Uri.TryCreate(item.Url, UriKind.Absolute, out var uri)
                    && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                .Take(100).ToList();
            return settings;
        }
        catch (JsonException)
        {
            File.Copy(path, path + ".broken", overwrite: true); // keep it for diagnosis
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, path, overwrite: true);
    }
}
