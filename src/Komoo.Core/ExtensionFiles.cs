namespace Komoo.Core;

/// <summary>
/// Keeps one private copy of a bundled browser extension in the data folder. The browser writes
/// into an unpacked extension's folder, and the install folder may be read-only.
/// </summary>
public static class ExtensionFiles
{
    /// <summary>Returns false if there is nothing to copy. The path stays fixed; old files are replaced.</summary>
    public static bool Sync(string source, string destination)
    {
        var manifest = Path.Combine(source, "manifest.json");
        if (!File.Exists(manifest)) return false;
        var installed = Path.Combine(destination, "manifest.json");
        if (File.Exists(installed) && File.ReadAllText(installed) == File.ReadAllText(manifest)) return true;

        var staging = destination + ".new";
        if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(staging, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
        if (Directory.Exists(destination)) Directory.Delete(destination, recursive: true);
        Directory.Move(staging, destination);
        return true;
    }
}
