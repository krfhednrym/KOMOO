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
    /// <summary>Minutes of inactivity before an eligible background tab is suspended.</summary>
    public int MemorySaverIdleMinutes { get; set; } = 15;
}

public sealed class SettingsStore(string path)
{
    public AppSettings Load()
    {
        if (!File.Exists(path)) return new AppSettings();
        try { return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) ?? new AppSettings(); }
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
