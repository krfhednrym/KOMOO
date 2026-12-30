using System.Security.Cryptography;

namespace Komoo.Core;

public static class DataFolder
{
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
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return false; }
    }

    private static string Normalize(string path)
    {
        var fullPath = Path.GetFullPath(path);
        var root = Path.GetPathRoot(fullPath);
        if (string.Equals(fullPath, root, StringComparison.OrdinalIgnoreCase))
            return fullPath;
        return Path.TrimEndingDirectorySeparator(fullPath) + Path.DirectorySeparatorChar;
    }

    private static bool IsInside(string child, string parent)
    {
        var c = Normalize(child);
        var p = Normalize(parent);
        return c.StartsWith(p, StringComparison.OrdinalIgnoreCase);
    }

    public static bool CanMoveTo(string source, string target)
    {
        try
        {
            return !IsInside(target, source) && !IsInside(source, target)
                && IsUsable(target) && !Directory.EnumerateFileSystemEntries(target).Any();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    private static void EnsureNoReparsePoints(string root)
    {
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Data folders cannot be reparse points.");

        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            foreach (var entry in Directory.EnumerateFileSystemEntries(current))
            {
                var attributes = File.GetAttributes(entry);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Data folders cannot contain reparse points: " + entry);
                if ((attributes & FileAttributes.Directory) != 0)
                    pending.Push(entry);
            }
        }
    }

    private static string[] RelativeFiles(string root) =>
        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static bool HasSameHash(string first, string second)
    {
        using var a = File.OpenRead(first);
        using var b = File.OpenRead(second);
        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(a), SHA256.HashData(b));
    }

    private static string[] RelativeDirectories(string root) =>
        Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static bool TreesMatch(string source, string target)
    {
        var sourceDirs = RelativeDirectories(source);
        var targetDirs = RelativeDirectories(target);
        if (!sourceDirs.SequenceEqual(targetDirs, StringComparer.OrdinalIgnoreCase))
            return false;

        var sourceFiles = RelativeFiles(source);
        var targetFiles = RelativeFiles(target);
        if (!sourceFiles.SequenceEqual(targetFiles, StringComparer.OrdinalIgnoreCase))
            return false;

        foreach (var relative in sourceFiles)
        {
            var a = Path.Combine(source, relative);
            var b = Path.Combine(target, relative);
            if (new FileInfo(a).Length != new FileInfo(b).Length || !HasSameHash(a, b))
                return false;
        }
        return true;
    }

    private static void CopyAndVerify(string source, string target)
    {
        foreach (var directory in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));

        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, overwrite: false);
            if (new FileInfo(destination).Length != new FileInfo(file).Length
                || !HasSameHash(file, destination))
                throw new IOException("Copy verification failed: " + file);
        }
    }

    /// <summary>Cancel a queued data-folder move before the next application start.</summary>
    public static bool CancelPendingMove(SettingsStore store, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(settings);
        if (string.IsNullOrWhiteSpace(settings.PendingDataFolder)) return false;
        settings.PendingDataFolder = null;
        settings.LastFailedDataFolder = null;
        settings.LastDataFolderMoveError = null;
        store.Save(settings);
        return true;
    }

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
                var source = settings.DataFolder;
                EnsureNoReparsePoints(source);
                if (Directory.Exists(target)) EnsureNoReparsePoints(target);
                if (IsInside(target, source) || IsInside(source, target))
                    throw new IOException("Source and target cannot contain one another.");

                // Recover a previous run that promoted the complete copy but stopped
                // before saving the new DataFolder setting.
                if (Directory.Exists(target) &&
                    Directory.EnumerateFileSystemEntries(target).Any())
                {
                    if (!TreesMatch(source, target))
                        throw new IOException("Target contains data that does not match the source.");
                }
                else
                {
                    var parent = Path.GetDirectoryName(Path.GetFullPath(target))
                        ?? throw new IOException("Target has no parent directory");
                    Directory.CreateDirectory(parent);
                    staging = Path.Combine(parent, ".komoo-move-" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(staging);
                    CopyAndVerify(source, staging);

                    if (Directory.Exists(target))
                        Directory.Delete(target);
                    Directory.Move(staging, target);
                    staging = null;
                }

                settings.DataFolder = target;
                settings.PendingDataFolder = null;
                settings.LastFailedDataFolder = null;
                settings.LastDataFolderMoveError = null;
                store.Save(settings);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                moveFailed = true;
                if (staging is not null && Directory.Exists(staging))
                {
                    try { Directory.Delete(staging, recursive: true); }
                    catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
                }

                // Do not retry a known-bad request on every launch. Keep its destination
                // and reason for diagnostics, but clear the active request. The user can
                // choose another destination; an explicit pending request can be canceled
                // before restart from the app's toolbar.
                settings.PendingDataFolder = null;
                settings.LastFailedDataFolder = target;
                settings.LastDataFolderMoveError = e.Message;
                store.Save(settings);
            }
        }

        if (IsUsable(settings.DataFolder)) return (settings.DataFolder, false, moveFailed);
        Directory.CreateDirectory(fallback);
        return (fallback, true, moveFailed);
    }
}
