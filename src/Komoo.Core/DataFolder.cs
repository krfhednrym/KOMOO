using System.Security.Cryptography;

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

    /// <summary>Copies files and verifies both length and SHA-256. The source is never deleted.</summary>
    public static void Copy(string source, string target)
    {
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, overwrite: false);

            var sourceInfo = new FileInfo(file);
            var destinationInfo = new FileInfo(destination);
            if (destinationInfo.Length != sourceInfo.Length || !HasSameHash(file, destination))
                throw new IOException("Copy verification failed: " + file);
        }
    }

    private static bool HasSameHash(string first, string second)
    {
        using var firstStream = File.OpenRead(first);
        using var secondStream = File.OpenRead(second);
        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(firstStream), SHA256.HashData(secondStream));
    }

    /// <summary>
    /// Applies a pending move and returns the folder to use this session.
    /// Data is copied to a staging sibling and verified before the empty target is replaced.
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
            string? staging = null;
            try
            {
                if (!CanMoveTo(settings.DataFolder, target))
                    throw new IOException("Target not empty or not usable");

                var parent = Path.GetDirectoryName(Path.GetFullPath(target))
                    ?? throw new IOException("Target has no parent directory");
                staging = Path.Combine(parent, ".komoo-move-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(staging);
                Copy(settings.DataFolder, staging);

                // The user-selected target was checked as empty. Replace only that empty
                // directory; never remove or modify the original data folder.
                Directory.Delete(target);
                Directory.Move(staging, target);
                staging = null;
                settings.DataFolder = target;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                moveFailed = true;
                // A failed copy must not leave a partial target that blocks a retry.
                try
                {
                    if (staging is not null && Directory.Exists(staging))
                        Directory.Delete(staging, recursive: true);
                }
                catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }

                // If promotion failed after the empty target was removed, restore it.
                try { Directory.CreateDirectory(target); }
                catch (Exception restore) when (restore is IOException or UnauthorizedAccessException) { }
            }
            if (!moveFailed) settings.PendingDataFolder = null;
            // Keep the user's requested destination when a move fails so startup can retry.
            store.Save(settings);
        }

        if (IsUsable(settings.DataFolder)) return (settings.DataFolder, false, moveFailed);
        Directory.CreateDirectory(fallback);
        return (fallback, true, moveFailed);
    }
}
