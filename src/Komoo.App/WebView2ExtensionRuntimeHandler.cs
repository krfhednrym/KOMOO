using System.IO;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Komoo.Core.Updates;

namespace Komoo.App;

/// <summary>
/// Applies the signed "adblock" component to the shared WebView2 profile.
/// Version directories are immutable because WebView2 loads the extension from its source path.
/// </summary>
public sealed class WebView2ExtensionRuntimeHandler(
    CoreWebView2Profile profile,
    string componentId,
    string expectedExtensionName,
    string? initialActiveContentDirectory = null,
    string? expectedExtensionId = null) : IComponentRuntimeHandler
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string? _expectedExtensionId = NormalizeExpectedId(expectedExtensionId);
    private string? _activeContentDirectory = string.IsNullOrWhiteSpace(initialActiveContentDirectory)
        ? null : Path.GetFullPath(initialActiveContentDirectory);

    public string ComponentId { get; } = componentId;

    private static string? NormalizeExpectedId(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        id = id.Trim().ToLowerInvariant();
        if (id.Length != 32 || id.Any(c => c is < 'a' or > 'p'))
            throw new ArgumentException("A Chromium extension ID must contain exactly 32 characters in the range a-p.", nameof(id));
        return id;
    }

    private CoreWebView2BrowserExtension? FindInstalledExtension(
        IEnumerable<CoreWebView2BrowserExtension> extensions)
    {
        if (_expectedExtensionId is not null)
            return extensions.FirstOrDefault(extension =>
                string.Equals(extension.Id, _expectedExtensionId, StringComparison.Ordinal));

        // Transitional compatibility for bundled extensions that have not yet been assigned
        // a pinned manifest key. Production components should always supply expectedExtensionId.
        return extensions.FirstOrDefault(extension =>
            string.Equals(extension.Name, expectedExtensionName, StringComparison.OrdinalIgnoreCase));
    }

    private void VerifyExtensionId(CoreWebView2BrowserExtension extension)
    {
        if (_expectedExtensionId is not null
            && !string.Equals(extension.Id, _expectedExtensionId, StringComparison.Ordinal))
            throw new InvalidDataException(
                $"The installed extension ID '{extension.Id}' does not match the pinned ID '{_expectedExtensionId}'.");
    }


    public async Task UninstallAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var extensions = await profile.GetBrowserExtensionsAsync();
            var installed = FindInstalledExtension(extensions);
            if (installed is not null)
                await installed.RemoveAsync();
            _activeContentDirectory = null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ApplyAsync(
        bool enabled,
        string? activeContentDirectory,
        CancellationToken cancellationToken = default)
    {
        if (enabled && string.IsNullOrWhiteSpace(activeContentDirectory))
            throw new ArgumentException("An enabled WebView2 extension requires an active component directory.", nameof(activeContentDirectory));
        if (!enabled && activeContentDirectory is not null)
            throw new ArgumentException("A disabled WebView2 extension cannot have an active directory.", nameof(activeContentDirectory));

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var extensions = await profile.GetBrowserExtensionsAsync();
            var installed = FindInstalledExtension(extensions);

            if (!enabled)
            {
                if (installed is not null && installed.IsEnabled)
                    await installed.EnableAsync(false);
                return;
            }

            var targetDirectory = Path.GetFullPath(activeContentDirectory!);
            var manifestPath = Path.Combine(targetDirectory, "manifest.json");
            if (!File.Exists(manifestPath))
                throw new InvalidDataException("The adblock component does not contain a root manifest.json.");

            using (var document = JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath, cancellationToken)))
            {
                if (!document.RootElement.TryGetProperty("name", out var nameElement)
                    || nameElement.ValueKind != JsonValueKind.String
                    || (!string.Equals(nameElement.GetString(), expectedExtensionName, StringComparison.OrdinalIgnoreCase)
                        && !nameElement.GetString()!.StartsWith("__MSG_", StringComparison.Ordinal)))
                    throw new InvalidDataException("The extension manifest name does not match the expected component.");

            }

            if (installed is not null
                && _activeContentDirectory is not null
                && string.Equals(_activeContentDirectory, targetDirectory, StringComparison.OrdinalIgnoreCase))
            {
                if (!installed.IsEnabled)
                    await installed.EnableAsync(true);
                return;
            }

            var previousDirectory = _activeContentDirectory;
            if (installed is not null)
                await installed.RemoveAsync();

            try
            {
                var added = await profile.AddBrowserExtensionAsync(targetDirectory);
                try
                {
                    VerifyExtensionId(added);
                    if (!added.IsEnabled)
                        await added.EnableAsync(true);
                    _activeContentDirectory = targetDirectory;
                }
                catch
                {
                    await added.RemoveAsync();
                    throw;
                }
            }
            catch
            {
                // The previous immutable directory remains installed on disk. Restore it if
                // the new version cannot be added, so a failed update/rollback does not strand
                // the running browser profile without its previous extension.
                if (previousDirectory is not null && Directory.Exists(previousDirectory)
                    && File.Exists(Path.Combine(previousDirectory, "manifest.json")))
                {
                    try
                    {
                        await profile.AddBrowserExtensionAsync(previousDirectory);
                        _activeContentDirectory = previousDirectory;
                    }
                    catch
                    {
                        _activeContentDirectory = null;
                    }
                }
                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }
}
