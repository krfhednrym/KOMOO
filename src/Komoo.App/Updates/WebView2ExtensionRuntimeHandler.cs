using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Komoo.Core.Updates;

namespace Komoo.App;

/// <summary>
/// Live runtime adapter for a signed, unpacked WebView2 extension component.
/// The component updater owns immutable version folders; this adapter only changes
/// which folder is registered in the shared WebView2 profile.
/// </summary>
public sealed class WebView2ExtensionRuntimeHandler : IComponentRuntimeHandler, IAsyncDisposable
{
    private readonly CoreWebView2Profile _profile;
    private readonly string _extensionName;

    private WebView2ExtensionRuntimeHandler(
        CoreWebView2Profile profile, string componentId, string extensionName)
    {
        _profile = profile ?? throw new ArgumentNullException(nameof(profile));
        ComponentId = componentId;
        _extensionName = extensionName;
    }

    public string ComponentId { get; }

    public static async Task<WebView2ExtensionRuntimeHandler> RegisterAsync(
        CoreWebView2Profile profile,
        string componentsRoot,
        string componentId,
        string extensionName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentsRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(extensionName);

        var handler = new WebView2ExtensionRuntimeHandler(profile, componentId, extensionName);
        ComponentRuntimeRegistry.Register(handler);
        try
        {
            var state = ComponentUpdateManager.GetComponentState(componentsRoot, componentId);
            var activeDirectory = state.Enabled
                ? ComponentUpdateManager.GetActiveComponentDirectory(componentsRoot, componentId)
                : null;
            await handler.ApplyAsync(state.Enabled, activeDirectory, cancellationToken);
            return handler;
        }
        catch
        {
            ComponentRuntimeRegistry.Unregister(componentId, handler);
            throw;
        }
    }

    public async Task ApplyAsync(
        bool enabled,
        string? activeContentDirectory,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (enabled && string.IsNullOrWhiteSpace(activeContentDirectory))
            throw new ArgumentException("Enabled WebView2 extension requires an active component directory.", nameof(activeContentDirectory));
        if (!enabled && activeContentDirectory is not null)
            throw new ArgumentException("Disabled WebView2 extension must not have an active directory.", nameof(activeContentDirectory));

        var extensions = await _profile.GetBrowserExtensionsAsync();
        if (!enabled)
        {
            var existingDisabled = FindExisting(extensions, expectedId: null);
            if (existingDisabled is not null && existingDisabled.IsEnabled)
                await existingDisabled.EnableAsync(false);
            return;
        }

        var manifest = ReadManifest(activeContentDirectory!);
        var existing = FindExisting(extensions, manifest.Id);
        if (existing is not null && string.Equals(existing.Version, manifest.Version, StringComparison.Ordinal))
        {
            if (!existing.IsEnabled)
                await existing.EnableAsync(true);
            return;
        }

        if (existing is not null)
            await existing.RemoveAsync();

        cancellationToken.ThrowIfCancellationRequested();
        var added = await _profile.AddBrowserExtensionAsync(activeContentDirectory!);
        if (manifest.Id is not null && !string.Equals(added.Id, manifest.Id, StringComparison.Ordinal))
        {
            await added.RemoveAsync();
            throw new InvalidDataException("WebView2 installed an extension with an unexpected ID.");
        }
        if (!string.Equals(added.Version, manifest.Version, StringComparison.Ordinal))
        {
            await added.RemoveAsync();
            throw new InvalidDataException("WebView2 installed an extension with an unexpected version.");
        }
        if (!added.IsEnabled)
            await added.EnableAsync(true);
    }

    private CoreWebView2BrowserExtension? FindExisting(
        IReadOnlyList<CoreWebView2BrowserExtension> extensions,
        string? expectedId)
    {
        var matches = expectedId is null
            ? extensions.Where(extension => string.Equals(extension.Name, _extensionName, StringComparison.OrdinalIgnoreCase)).ToArray()
            : extensions.Where(extension => string.Equals(extension.Id, expectedId, StringComparison.Ordinal)
                || string.Equals(extension.Name, _extensionName, StringComparison.OrdinalIgnoreCase)).ToArray();

        if (matches.Length > 1)
            throw new InvalidDataException($"More than one WebView2 extension matches component '{ComponentId}'.");
        return matches.SingleOrDefault();
    }

    private static (string Version, string? Id) ReadManifest(string directory)
    {
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException("The active WebView2 extension directory does not exist.");
        var path = Path.Combine(directory, "manifest.json");
        if (!File.Exists(path))
            throw new InvalidDataException("The active WebView2 component has no manifest.json at its root.");

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        if (!root.TryGetProperty("version", out var versionElement)
            || versionElement.ValueKind != JsonValueKind.String
            || !Version.TryParse(versionElement.GetString(), out _))
            throw new InvalidDataException("WebView2 extension manifest has an invalid version.");

        string? id = null;
        if (root.TryGetProperty("key", out var keyElement) && keyElement.ValueKind == JsonValueKind.String)
            id = ComputeExtensionId(keyElement.GetString()!);
        return (versionElement.GetString()!, id);
    }

    private static string ComputeExtensionId(string encodedPublicKey)
    {
        byte[] publicKey;
        try { publicKey = Convert.FromBase64String(encodedPublicKey); }
        catch (FormatException e) { throw new InvalidDataException("WebView2 extension manifest key is malformed.", e); }

        var hash = SHA256.HashData(publicKey);
        var id = new StringBuilder(32);
        for (var i = 0; i < 16; i++)
        {
            id.Append((char)('a' + (hash[i] >> 4)));
            id.Append((char)('a' + (hash[i] & 0x0F)));
        }
        return id.ToString();
    }

    public ValueTask DisposeAsync()
    {
        ComponentRuntimeRegistry.Unregister(ComponentId, this);
        return ValueTask.CompletedTask;
    }
}
