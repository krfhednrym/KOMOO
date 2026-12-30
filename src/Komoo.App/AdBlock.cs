using System.IO;
using Komoo.Core;
using Microsoft.Web.WebView2.Core;

namespace Komoo.App;

/// <summary>Ad blocking through the bundled uBlock Origin Lite extension (GPL-3.0, shipped unmodified).</summary>
public sealed class AdBlock
{
    private CoreWebView2BrowserExtension? _extension;
    public bool Available => _extension is not null;

    public async Task LoadAsync(CoreWebView2Profile profile, string dataFolder, bool enabled)
    {
        try
        {
            var folder = Path.Combine(dataFolder, "adblock");
            if (!ExtensionFiles.Sync(Path.Combine(AppContext.BaseDirectory, "ubol"), folder))
            {
                Log("not bundled with this build");
                return;
            }
            var extension = await profile.AddBrowserExtensionAsync(folder);
            // A moved data folder leaves the old registration behind; drop it.
            foreach (var other in await profile.GetBrowserExtensionsAsync())
                if (other.Name == extension.Name && other.Id != extension.Id) await other.RemoveAsync();
            await extension.EnableAsync(enabled);
            _extension = extension;
            Log($"loaded {extension.Name}, enabled={enabled}");
        }
        catch (Exception e) { Log("failed: " + e.Message); }
    }

    public async Task<bool> SetEnabledAsync(bool enabled)
    {
        if (_extension is null) return false;
        try { await _extension.EnableAsync(enabled); return true; }
        catch (Exception e) { Log("toggle failed: " + e.Message); return false; }
    }

    private static void Log(string message)
    {
        try
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KOMOO", "logs");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "adblock.log");
            if (File.Exists(path) && new FileInfo(path).Length > 256 * 1024) File.Delete(path);
            File.AppendAllText(path, $"[{DateTimeOffset.Now:O}] {message}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
