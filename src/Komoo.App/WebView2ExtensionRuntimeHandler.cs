using System.IO;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Komoo.Core.Updates;

namespace Komoo.App;

/// <summary>
/// Applies the signed "adblock" component to the shared WebView2 profile.
/// Version directories are immutable because WebView2 loads the extension from its source path.
/// </summary>
internal sealed class WebView2ExtensionRuntimeHandler(
    CoreWebView2Profile profile,
    string componentId,
    string expectedExtensionId,
    string expectedExtensionName) : IComponentRuntimeHandler
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _activeContentDirectory;

    public string ComponentId { get; } = componentId;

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
            var installed = extensions.FirstOrDefault(extension =>
                string.Equals(extension.Id, expectedExtensionId, StringComparison.OrdinalIgnoreCase));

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

                if (document.RootElement.TryGetProperty("key", out var keyElement)
                    && keyElement.ValueKind == JsonValueKind.String)
                {
                    byte[] keyBytes;
                    try { keyBytes = Convert.FromBase64String(keyElement.GetString()!); }
                    catch (FormatException e) { throw new InvalidDataException("The extension manifest public key is malformed.", e); }
                    var digest = System.Security.Cryptography.SHA256.HashData(keyBytes);
                    var computedId = new string(digest.Take(16)
                        .SelectMany(value => new[] { (char)('a' + (value >> 4)), (char)('a' + (value & 0x0F)) })
                        .ToArray());
                    if (!string.Equals(computedId, expectedExtensionId, StringComparison.Ordinal))
                        throw new InvalidDataException("The extension public key does not match the pinned WebView2 extension ID.");
                }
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
                if (!string.Equals(added.Id, expectedExtensionId, StringComparison.OrdinalIgnoreCase))
                {
                    await added.RemoveAsync();
                    throw new InvalidDataException("WebView2 installed an extension with an unexpected ID.");
                }
                if (!added.IsEnabled)
                    await added.EnableAsync(true);
                _activeContentDirectory = targetDirectory;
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
