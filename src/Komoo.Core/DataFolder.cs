namespace Komoo.Core;

public static class DataFolder
{
    /// <summary>True if the folder exists (or can be created) and accepts writes.</summary>
    public static bool IsUsable(string folder)
    {
        try
        {
            if (!Path.IsPathFullyQualified(folder)) return false;
            Directory.CreateDirectory(folder);
            var probe = Path.Combine(folder, ".probe-" + Guid.NewGuid().ToString("N"));
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    private static bool IsInside(string child, string parent)
    {
        var c = Path.TrimEndingDirectorySeparator(Path.GetFullPath(child)) + Path.DirectorySeparatorChar;
        var p = Path.TrimEndingDirectorySeparator(Path.GetFullPath(parent)) + Path.DirectorySeparatorChar;
        return c.StartsWith(p, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A move target must be usable, empty, and not nested in the source (or the reverse).</summary>
    public static bool CanMoveTo(string source, string target) =>
        !IsInside(target, source) && !IsInside(source, target)
        && IsUsable(target) && !Directory.EnumerateFileSystemEntries(target).Any();

    /// <summary>Copies and verifies sizes. The source is never deleted.</summary>
    public static void Copy(string source, string target)
    {
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, overwrite: false);
            if (new FileInfo(destination).Length != new FileInfo(file).Length)
                throw new IOException("Copy verification failed: " + file);
        }
    }

    /// <summary>
    /// Applies a pending move and returns the folder to use this session.
    /// If the chosen drive is missing, returns the fallback without forgetting the choice.
    /// </summary>
    public static (string Folder, bool UsingFallback, bool MoveFailed) Resolve(
        SettingsStore store, AppSettings settings, string preferred, string fallback)
    {
        var moveFailed = false;
        if (settings.DataFolder is null)
        {
            settings.DataFolder = IsUsable(preferred) ? preferred : fallback;
            store.Save(settings);
        }

        if (settings.PendingDataFolder is { } target && IsUsable(settings.DataFolder))
        {
            try
            {
                if (!CanMoveTo(settings.DataFolder, target)) throw new IOException("Target not empty or not usable");
                Copy(settings.DataFolder, target);
                settings.DataFolder = target;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { moveFailed = true; }
            settings.PendingDataFolder = null;
            store.Save(settings);
        }

        if (IsUsable(settings.DataFolder)) return (settings.DataFolder, false, moveFailed);
        Directory.CreateDirectory(fallback);
        return (fallback, true, moveFailed);
    }
}
