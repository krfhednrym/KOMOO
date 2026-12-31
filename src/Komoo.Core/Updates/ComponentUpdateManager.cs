using System.Collections.Concurrent;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Komoo.Core.Updates;

public sealed class ComponentUpdateManifest
{
    public int SchemaVersion { get; init; }
    public string AppId { get; init; } = "";
    public string MinimumAppVersion { get; init; } = "";
    public string? MaximumAppVersion { get; init; }
    public List<ComponentUpdatePackage> Components { get; init; } = [];
}

public sealed class ComponentUpdatePackage
{
    public string Id { get; init; } = "";
    public string Version { get; init; } = "";
    public string MinimumAppVersion { get; init; } = "";
    public string? MaximumAppVersion { get; init; }
    public string? ReleaseNotes { get; init; }
    public string PackageUrl { get; init; } = "";
    public long PackageSize { get; init; }
    public string Sha256 { get; init; } = "";
    public bool RequiresRuntimeHandler { get; init; }
}

public sealed record ComponentUpdateResult(
    string ComponentId,
    string Version,
    long DownloadedBytes,
    string InstalledDirectory);

public sealed record ComponentUpdateAvailability(
    ComponentUpdatePackage Package,
    string? InstalledVersion,
    bool Enabled,
    IReadOnlyList<ComponentUpdateManager.ComponentVersionInfo> VersionHistory,
    bool UpdateAvailable);

/// <summary>
/// Installs independently versioned content/extensions without replacing the KOMOO executable.
/// The detached ECDSA signature covers the exact UTF-8 manifest bytes.
/// </summary>
public sealed class ComponentUpdateManager(HttpClient httpClient)
{
    private const int MaximumManifestBytes = 2 * 1024 * 1024;
    private const long MaximumPackageBytes = 128L * 1024 * 1024;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> ComponentUpdateGates =
        new(StringComparer.OrdinalIgnoreCase);
    private const long MaximumExpandedBytes = 512L * 1024 * 1024;
    private const int MaximumZipEntries = 10_000;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false
    };

    public Task<IReadOnlyList<ComponentUpdateResult>> ApplyAsync(
        Uri manifestUri,
        string signatureBase64,
        string publicKeyPem,
        string currentAppVersion,
        string componentsRoot,
        CancellationToken cancellationToken = default) =>
        ApplyInternalAsync(manifestUri, signatureBase64, publicKeyPem, currentAppVersion,
            componentsRoot, selectedComponentId: null, cancellationToken);

    public Task<IReadOnlyList<ComponentUpdateResult>> ApplyComponentAsync(
        Uri manifestUri,
        string signatureBase64,
        string publicKeyPem,
        string currentAppVersion,
        string componentsRoot,
        string componentId,
        CancellationToken cancellationToken = default)
    {
        ValidateComponentId(componentId);
        return ApplyInternalAsync(manifestUri, signatureBase64, publicKeyPem, currentAppVersion,
            componentsRoot, componentId, cancellationToken);
    }

    public async Task<IReadOnlyList<ComponentUpdateAvailability>> CheckAsync(
        Uri manifestUri,
        string signatureBase64,
        string publicKeyPem,
        string currentAppVersion,
        string componentsRoot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(manifestUri);
        ArgumentException.ThrowIfNullOrWhiteSpace(signatureBase64);
        ArgumentException.ThrowIfNullOrWhiteSpace(publicKeyPem);
        ArgumentException.ThrowIfNullOrWhiteSpace(componentsRoot);
        ValidateTrustMaterial(signatureBase64, publicKeyPem);
        if (manifestUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidDataException("The component manifest must use HTTPS.");

        var bytes = await DownloadManifestAsync(manifestUri, cancellationToken);
        VerifySignature(bytes, signatureBase64, publicKeyPem);
        var manifest = JsonSerializer.Deserialize<ComponentUpdateManifest>(bytes, JsonOptions)
            ?? throw new InvalidDataException("The component manifest is empty.");
        ValidateManifest(manifest, currentAppVersion);

        var availability = new List<ComponentUpdateAvailability>();
        foreach (var package in manifest.Components)
        {
            var state = GetComponentState(componentsRoot, package.Id);
            var updateAvailable = state.ActiveVersion is null
                || Version.Parse(package.Version) > Version.Parse(state.ActiveVersion);
            availability.Add(new ComponentUpdateAvailability(
                package, state.ActiveVersion, state.Enabled,
                GetComponentVersionHistory(componentsRoot, package.Id), updateAvailable));
        }
        return availability;
    }

    private async Task<IReadOnlyList<ComponentUpdateResult>> ApplyInternalAsync(
        Uri manifestUri,
        string signatureBase64,
        string publicKeyPem,
        string currentAppVersion,
        string componentsRoot,
        string? selectedComponentId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifestUri);
        ArgumentException.ThrowIfNullOrWhiteSpace(signatureBase64);
        ArgumentException.ThrowIfNullOrWhiteSpace(publicKeyPem);
        ArgumentException.ThrowIfNullOrWhiteSpace(currentAppVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(componentsRoot);
        ValidateTrustMaterial(signatureBase64, publicKeyPem);

        if (manifestUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidDataException("The component manifest must use HTTPS.");

        var manifestBytes = await DownloadManifestAsync(manifestUri, cancellationToken);

        VerifySignature(manifestBytes, signatureBase64, publicKeyPem);
        var manifest = JsonSerializer.Deserialize<ComponentUpdateManifest>(manifestBytes, JsonOptions)
            ?? throw new InvalidDataException("The component manifest is empty.");
        ValidateManifest(manifest, currentAppVersion);

        var selectedComponents = selectedComponentId is null
            ? manifest.Components
            : manifest.Components.Where(item => string.Equals(item.Id, selectedComponentId, StringComparison.Ordinal)).ToList();
        if (selectedComponentId is not null && selectedComponents.Count == 0)
            throw new InvalidOperationException($"Component '{selectedComponentId}' is not present in the signed manifest.");

        var root = Path.GetFullPath(componentsRoot);
        Directory.CreateDirectory(root);
        EnsureNotReparsePoint(root);
        var results = new List<ComponentUpdateResult>();

        foreach (var component in selectedComponents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var updateGate = GetComponentUpdateGate(root, component.Id);
            await updateGate.WaitAsync(cancellationToken);
            try
            {
                var componentRoot = SafeChild(root, component.Id);
                Directory.CreateDirectory(componentRoot);
                EnsureNotReparsePoint(componentRoot);
                var activePointer = Path.Combine(componentRoot, "active.json");
                var previousPointer = ReadActivePointer(activePointer);
                var previousVersion = previousPointer?.Version;
                var previousMetadata = previousVersion is null
                    ? null
                    : ReadInstalledComponentMetadata(root, component.Id, previousVersion);
                if (previousVersion is not null)
                {
                    if (!Version.TryParse(previousVersion, out var previous))
                        throw new InvalidDataException($"Installed component '{component.Id}' has an invalid active version.");
                    var requested = Version.Parse(component.Version);
                    if (requested < previous)
                        throw new InvalidDataException($"Downgrade refused for component '{component.Id}'.");
                    if (requested == previous)
                    {
                        if (previousMetadata!.RequiresRuntimeHandler != component.RequiresRuntimeHandler)
                            throw new InvalidDataException(
                                $"Component '{component.Id}' changed its runtime-handler contract without a version change.");
                        continue;
                    }
                }
    
                var packageUri = new Uri(component.PackageUrl, UriKind.Absolute);
                if (packageUri.Scheme != Uri.UriSchemeHttps)
                    throw new InvalidDataException($"Component '{component.Id}' package URL must use HTTPS.");
    
                var packagePath = Path.Combine(componentRoot, $".download-{Guid.NewGuid():N}.zip");
                var stagingPath = Path.Combine(componentRoot, $".staging-{Guid.NewGuid():N}");
                var installedPath = SafeChild(componentRoot, component.Version);
                var createdInstalledVersion = false;
                var reusedInstalledVersion = IsReusableInstalledVersion(installedPath, component);
                try
                {
                    long downloaded = 0;
                    if (!reusedInstalledVersion)
                    {
                        // A non-active version directory may be left behind by a prior
                        // failed activation or a crash between staging and pointer switch.
                        // Remove only that inactive version, then recreate it from the
                        // signed package; never overwrite the currently active directory.
                        if (Directory.Exists(installedPath))
                            Directory.Delete(installedPath, recursive: true);
    
                        downloaded = await DownloadAndVerifyAsync(
                            packageUri, packagePath, component.PackageSize, component.Sha256, cancellationToken);
    
                        Directory.CreateDirectory(stagingPath);
                        var contentPath = Path.Combine(stagingPath, "content");
                        await Task.Run(() => ExtractZipSafely(packagePath, contentPath), cancellationToken);
                        var contentHash = ComputeContentSha256(contentPath);
                        var metadata = JsonSerializer.Serialize(component, JsonOptions);
                        await File.WriteAllTextAsync(
                            Path.Combine(stagingPath, "component.json"), metadata, new UTF8Encoding(false), cancellationToken);
                        await File.WriteAllTextAsync(
                            Path.Combine(stagingPath, "content.sha256"), contentHash, new UTF8Encoding(false), cancellationToken);
                        Directory.Move(stagingPath, installedPath);
                        createdInstalledVersion = true;
                    }
    
                    // A single small pointer file is the activation boundary. The prior
                    // version remains available for rollback, and a previously verified
                    // inactive version can be reused without downloading its ZIP again.
                    var pointerTemp = activePointer + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        var pointerJson = JsonSerializer.Serialize(
                            new ActiveComponentVersion(component.Version, previousPointer?.Enabled), JsonOptions);
                        await File.WriteAllTextAsync(pointerTemp, pointerJson, new UTF8Encoding(false), cancellationToken);
                        File.Move(pointerTemp, activePointer, true);
                    }
                    finally
                    {
                        if (File.Exists(pointerTemp)) File.Delete(pointerTemp);
                    }
    
                    try
                    {
                        var enabled = previousPointer?.Enabled ?? true;
                        await ApplyRuntimeHandlerAsync(
                            component.Id,
                            enabled,
                            enabled ? Path.Combine(installedPath, "content") : null,
                            component.RequiresRuntimeHandler,
                            cancellationToken);
                    }
                    catch (Exception activationError)
                    {
                        if (previousPointer is null)
                        {
                            if (File.Exists(activePointer)) File.Delete(activePointer);
                        }
                        else
                        {
                            WriteActivePointer(activePointer, previousPointer);
                        }
    
                        try
                        {
                            var restoreEnabled = previousPointer is not null && (previousPointer.Enabled ?? true);
                            var restoreDirectory = restoreEnabled
                                ? GetActiveComponentDirectory(root, component.Id)
                                : null;
                            await ApplyRuntimeHandlerAsync(
                                component.Id, restoreEnabled, restoreDirectory,
                                previousMetadata?.RequiresRuntimeHandler ?? false, CancellationToken.None);
                        }
                        catch (Exception restoreError)
                        {
                            throw new AggregateException(
                                "Component activation failed and the previous runtime state could not be restored.",
                                activationError, restoreError);
                        }
                        throw;
                    }
    
                    // The pointer and runtime transition are committed. Never let best-effort
                    // history cleanup make the outer failure handler delete the now-active version.
                    createdInstalledVersion = false;
                    results.Add(new ComponentUpdateResult(component.Id, component.Version, downloaded,
                        Path.Combine(installedPath, "content")));
                    try { PruneOldComponentVersions(componentRoot, component.Version, previousVersion); }
                    catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException
                        or InvalidDataException)
                    {
                        // Cleanup is maintenance-only; the newly active version remains valid.
                    }
                }
                catch
                {
                    if (Directory.Exists(stagingPath)) Directory.Delete(stagingPath, true);
                    // A failed activation must not leave a poisoned version directory that
                    // makes every retry fail. Reused, previously verified versions are kept.
                    if (createdInstalledVersion && Directory.Exists(installedPath))
                        Directory.Delete(installedPath, recursive: true);
                    throw;
                }
                finally
                {
                    if (File.Exists(packagePath)) File.Delete(packagePath);
                }
                }
                finally
                {
                updateGate.Release();
            }
        }

        return results;
    }

    private static SemaphoreSlim GetComponentUpdateGate(string componentsRoot, string componentId)
    {
        var key = Path.Combine(Path.GetFullPath(componentsRoot), componentId);
        return ComponentUpdateGates.GetOrAdd(key, static _ => new SemaphoreSlim(1, 1));
    }

    private async Task<byte[]> DownloadManifestAsync(Uri uri, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (response.RequestMessage?.RequestUri is Uri finalUri && finalUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidDataException("The component manifest redirect must remain on HTTPS.");
        if (response.Content.Headers.ContentLength is long length && length > MaximumManifestBytes)
            throw new InvalidDataException("The component manifest exceeds the allowed size.");

        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var output = new MemoryStream();
        var buffer = new byte[32 * 1024];
        while (true)
        {
            var read = await input.ReadAsync(buffer, cancellationToken);
            if (read == 0) break;
            if (output.Length + read > MaximumManifestBytes)
                throw new InvalidDataException("The component manifest exceeds the allowed size.");
            output.Write(buffer, 0, read);
        }

        if (output.Length == 0)
            throw new InvalidDataException("The component manifest is empty.");
        return output.ToArray();
    }

    private async Task<long> DownloadAndVerifyAsync(
        Uri uri, string destination, long expectedSize, string expectedSha256, CancellationToken cancellationToken)
    {
        if (expectedSize is <= 0 or > MaximumPackageBytes)
            throw new InvalidDataException("Component package size is outside the allowed limit.");
        if (!Regex.IsMatch(expectedSha256, "^[A-Fa-f0-9]{64}$"))
            throw new InvalidDataException("Component package SHA-256 is malformed.");

        using var response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        if (response.RequestMessage?.RequestUri is Uri finalUri && finalUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidDataException("The component package redirect must remain on HTTPS.");
        if (response.Content.Headers.ContentLength is long contentLength && contentLength != expectedSize)
            throw new InvalidDataException("Component package Content-Length does not match the manifest.");

        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long total = 0;
        while (true)
        {
            var read = await input.ReadAsync(buffer, cancellationToken);
            if (read == 0) break;
            total += read;
            if (total > expectedSize || total > MaximumPackageBytes)
                throw new InvalidDataException("Component package exceeded its declared size.");
            hash.AppendData(buffer, 0, read);
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }
        await output.FlushAsync(cancellationToken);

        var actualHash = Convert.ToHexString(hash.GetHashAndReset());
        if (total != expectedSize || !CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(actualHash), Convert.FromHexString(expectedSha256)))
            throw new InvalidDataException("Component package size or SHA-256 verification failed.");
        return total;
    }

    private static void ValidateTrustMaterial(string signatureBase64, string publicKeyPem)
    {
        if (string.IsNullOrWhiteSpace(signatureBase64) || signatureBase64.Length > 16 * 1024)
            throw new InvalidDataException("Manifest signature is empty or exceeds the allowed size.");
        if (string.IsNullOrWhiteSpace(publicKeyPem) || publicKeyPem.Length > 16 * 1024)
            throw new InvalidDataException("Manifest public key is empty or exceeds the allowed size.");
    }

    private static void VerifySignature(byte[] manifestBytes, string signatureBase64, string publicKeyPem)
    {
        byte[] signature;
        try { signature = Convert.FromBase64String(signatureBase64); }
        catch (FormatException e) { throw new InvalidDataException("Manifest signature is not valid Base64.", e); }

        using var verifier = ECDsa.Create();
        try { verifier.ImportFromPem(publicKeyPem); }
        catch (CryptographicException e) { throw new InvalidDataException("Manifest public key is invalid.", e); }
        if (!verifier.VerifyData(manifestBytes, signature, HashAlgorithmName.SHA256))
            throw new InvalidDataException("Manifest signature verification failed.");
    }

    private static async Task ApplyRuntimeHandlerAsync(
        string componentId,
        bool enabled,
        string? activeContentDirectory,
        bool requiresRuntimeHandler,
        CancellationToken cancellationToken)
    {
        var applied = await ComponentRuntimeRegistry.ApplyAsync(
            componentId, enabled, activeContentDirectory, cancellationToken);
        if (requiresRuntimeHandler && !applied)
            throw new InvalidOperationException(
                $"Component '{componentId}' requires a registered runtime handler; activation was refused.");
    }

    private static ComponentUpdatePackage ReadInstalledComponentMetadata(
        string componentsRoot, string componentId, string version)
    {
        var root = Path.GetFullPath(componentsRoot);
        var componentRoot = SafeChild(root, componentId);
        var versionRoot = SafeChild(componentRoot, version);
        var metadataPath = Path.Combine(versionRoot, "component.json");
        EnsureNotReparsePoint(root);
        EnsureNotReparsePoint(componentRoot);
        EnsureNotReparsePoint(versionRoot);
        EnsureNotReparsePoint(metadataPath);
        if (!File.Exists(metadataPath))
            throw new InvalidDataException($"Installed component metadata for '{componentId}/{version}' is missing.");
        var metadata = JsonSerializer.Deserialize<ComponentUpdatePackage>(
            File.ReadAllText(metadataPath), JsonOptions)
            ?? throw new InvalidDataException($"Installed component metadata for '{componentId}/{version}' is empty.");
        if (!string.Equals(metadata.Id, componentId, StringComparison.Ordinal)
            || !string.Equals(metadata.Version, version, StringComparison.Ordinal))
            throw new InvalidDataException($"Installed component metadata for '{componentId}/{version}' does not match its location.");
        return metadata;
    }

    private static void ValidateManifest(ComponentUpdateManifest manifest, string currentAppVersion)
    {
        if (manifest is null || manifest.Components is null
            || manifest.SchemaVersion != 1 || manifest.AppId != "KOMOO")
            throw new InvalidDataException("Unsupported component manifest schema, application ID, or component list.");
        if (!Version.TryParse(currentAppVersion, out var appVersion)
            || string.IsNullOrWhiteSpace(manifest.MinimumAppVersion)
            || !Version.TryParse(manifest.MinimumAppVersion, out var minimum)
            || (manifest.MaximumAppVersion is not null
                && !Version.TryParse(manifest.MaximumAppVersion, out _)))
            throw new InvalidDataException("Manifest application compatibility version is invalid.");
        if (manifest.MaximumAppVersion is not null
            && Version.Parse(manifest.MaximumAppVersion) < minimum)
            throw new InvalidDataException("Manifest application compatibility range is inverted.");
        if (appVersion < minimum || (manifest.MaximumAppVersion is not null
            && appVersion > Version.Parse(manifest.MaximumAppVersion)))
            throw new InvalidDataException("Component manifest is not compatible with this KOMOO version.");
        if (manifest.Components.Count > 100)
            throw new InvalidDataException("Component manifest contains too many entries.");

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in manifest.Components)
        {
            if (item is null
                || string.IsNullOrWhiteSpace(item.Id)
                || !Regex.IsMatch(item.Id, "^[a-z0-9][a-z0-9._-]{0,63}$")
                || !ids.Add(item.Id))
                throw new InvalidDataException("Component entry is null or its ID is invalid/duplicated.");
            if (string.IsNullOrWhiteSpace(item.Version)
                || string.IsNullOrWhiteSpace(item.MinimumAppVersion)
                || !Version.TryParse(item.Version, out _)
                || !Version.TryParse(item.MinimumAppVersion, out var componentMinimum)
                || (item.MaximumAppVersion is not null
                    && !Version.TryParse(item.MaximumAppVersion, out _)))
                throw new InvalidDataException($"Component '{item.Id}' has invalid version metadata.");
            if (item.MaximumAppVersion is not null
                && Version.Parse(item.MaximumAppVersion) < componentMinimum)
                throw new InvalidDataException($"Component '{item.Id}' has an inverted app compatibility range.");
            if (!Version.TryParse(currentAppVersion, out var current)
                || current < componentMinimum
                || (item.MaximumAppVersion is not null && current > Version.Parse(item.MaximumAppVersion)))
                throw new InvalidDataException($"Component '{item.Id}' is incompatible with this KOMOO version.");
            if ((item.ReleaseNotes?.Length ?? 0) > 4000
                || item.ReleaseNotes?.Any(ch => char.IsControl(ch) && ch is not ('\r' or '\n' or '\t')) == true)
                throw new InvalidDataException($"Component '{item.Id}' release notes are invalid or too long.");
            if (item.PackageSize is <= 0 or > MaximumPackageBytes
                || string.IsNullOrWhiteSpace(item.Sha256)
                || !Regex.IsMatch(item.Sha256, "^[A-Fa-f0-9]{64}$")
                || string.IsNullOrWhiteSpace(item.PackageUrl)
                || !Uri.TryCreate(item.PackageUrl, UriKind.Absolute, out var packageUri)
                || packageUri.Scheme != Uri.UriSchemeHttps)
                throw new InvalidDataException($"Component '{item.Id}' package metadata is invalid.");
        }
    }

    public sealed record ComponentInstalledState(
        string ComponentId, string? ActiveVersion, bool Enabled, IReadOnlyList<string> InstalledVersions);

    public sealed record ComponentVersionInfo(
        string Version, string MinimumAppVersion, string? MaximumAppVersion, string? ReleaseNotes);

    public sealed record InstalledComponentInfo(
        string Id, string Version, bool Enabled,
        IReadOnlyList<ComponentVersionInfo> VersionHistory, string? ReleaseNotes);

    public static IReadOnlyList<InstalledComponentInfo> GetInstalledComponents(string componentsRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentsRoot);
        var root = Path.GetFullPath(componentsRoot);
        EnsureNotReparsePoint(root);
        if (!Directory.Exists(root)) return [];

        var installed = new List<InstalledComponentInfo>();
        foreach (var componentDirectory in Directory.GetDirectories(root))
        {
            EnsureNotReparsePoint(componentDirectory);
            var componentId = Path.GetFileName(componentDirectory);
            if (string.IsNullOrWhiteSpace(componentId)) continue;
            try { ValidateComponentId(componentId); }
            catch (ArgumentException) { continue; }

            var state = GetComponentState(root, componentId);
            if (state.ActiveVersion is null) continue;
            var history = GetComponentVersionHistory(root, componentId);
            var activeMetadata = history.FirstOrDefault(item => item.Version == state.ActiveVersion);
            installed.Add(new InstalledComponentInfo(
                componentId, state.ActiveVersion, state.Enabled, history, activeMetadata?.ReleaseNotes));
        }
        return installed.OrderBy(item => item.Id, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public static IReadOnlyList<ComponentVersionInfo> GetComponentVersionHistory(
        string componentsRoot, string componentId)
    {
        ValidateComponentId(componentId);
        var root = Path.GetFullPath(componentsRoot);
        EnsureNotReparsePoint(root);
        var componentRoot = SafeChild(root, componentId);
        EnsureNotReparsePoint(componentRoot);
        if (!Directory.Exists(componentRoot)) return [];
        var history = new List<ComponentVersionInfo>();
        foreach (var versionDirectory in Directory.GetDirectories(componentRoot))
        {
            EnsureNotReparsePoint(versionDirectory);
            var version = Path.GetFileName(versionDirectory);
            if (!Version.TryParse(version, out _)) continue;
            var metadataPath = Path.Combine(versionDirectory, "component.json");
            var contentPath = Path.Combine(versionDirectory, "content");
            EnsureNotReparsePoint(metadataPath);
            EnsureNotReparsePoint(contentPath);
            if (!File.Exists(metadataPath) || !Directory.Exists(contentPath)) continue;
            ComponentUpdatePackage? metadata;
            try
            {
                metadata = JsonSerializer.Deserialize<ComponentUpdatePackage>(
                    File.ReadAllText(metadataPath), JsonOptions);
            }
            catch (JsonException e)
            {
                throw new InvalidDataException($"Installed component metadata for '{componentId}/{version}' is malformed.", e);
            }
            if (metadata is null || metadata.Id != componentId || metadata.Version != version
                || !Version.TryParse(metadata.MinimumAppVersion, out _)
                || (metadata.MaximumAppVersion is not null && !Version.TryParse(metadata.MaximumAppVersion, out _)))
                throw new InvalidDataException($"Installed component metadata for '{componentId}/{version}' is invalid.");
            history.Add(new ComponentVersionInfo(
                version, metadata.MinimumAppVersion, metadata.MaximumAppVersion, metadata.ReleaseNotes));
        }
        return history.OrderByDescending(item => Version.Parse(item.Version)).ToArray();
    }

    public static ComponentInstalledState GetComponentState(string componentsRoot, string componentId)
    {
        ValidateComponentId(componentId);
        var root = Path.GetFullPath(componentsRoot);
        EnsureNotReparsePoint(root);
        var componentRoot = SafeChild(root, componentId);
        EnsureNotReparsePoint(componentRoot);
        var pointer = ReadActivePointer(Path.Combine(componentRoot, "active.json"));
        var versions = Directory.Exists(componentRoot)
            ? Directory.GetDirectories(componentRoot)
                .Select(Path.GetFileName)
                .Where(name => name is not null && Version.TryParse(name, out _))
                .Cast<string>()
                .OrderBy(name => Version.Parse(name))
                .ToArray()
            : [];
        return new ComponentInstalledState(componentId, pointer?.Version,
            pointer is not null && (pointer.Enabled ?? true), versions);
    }

    /// <summary>
    /// Removes a component's installed payload and live runtime registration.
    /// The component's data/ and logs/ folders are deliberately retained.
    /// </summary>
    public static async Task<bool> UninstallComponentAsync(
        string componentsRoot,
        string componentId,
        CancellationToken cancellationToken = default)
    {
        ValidateComponentId(componentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(componentsRoot);
        var root = Path.GetFullPath(componentsRoot);
        EnsureNotReparsePoint(root);
        var componentRoot = SafeChild(root, componentId);
        EnsureNotReparsePoint(componentRoot);
        if (!Directory.Exists(componentRoot))
            return false;

        var gate = GetComponentUpdateGate(root, componentId);
        await gate.WaitAsync(cancellationToken);
        try
        {
            var pointerPath = Path.Combine(componentRoot, "active.json");
            EnsureNotReparsePoint(pointerPath);
            var pointerExists = File.Exists(pointerPath);
            var activePointer = pointerExists
                ? ReadActivePointer(pointerPath) // Refuse destructive cleanup if state is corrupt.
                : null;
            var requiresRuntimeHandler = activePointer is not null
                && ReadInstalledComponentMetadata(root, componentId, activePointer.Version).RequiresRuntimeHandler;

            var versionDirectories = Directory.GetDirectories(componentRoot)
                .Where(path => Version.TryParse(Path.GetFileName(path), out _))
                .ToArray();
            foreach (var directory in versionDirectories)
                EnsureNotReparsePoint(directory);

            // Quarantine payloads first. If live runtime removal fails, restore the
            // original version directory names and leave the active pointer untouched.
            var quarantined = new List<(string Original, string Quarantine)>();
            try
            {
                foreach (var directory in versionDirectories)
                {
                    var quarantine = Path.Combine(componentRoot,
                        ".uninstall-" + Path.GetFileName(directory) + "-" + Guid.NewGuid().ToString("N"));
                    Directory.Move(directory, quarantine);
                    quarantined.Add((directory, quarantine));
                }

                var runtimeRemoved = await ComponentRuntimeRegistry.UninstallAsync(componentId, cancellationToken);
                if (requiresRuntimeHandler && !runtimeRemoved)
                    throw new InvalidOperationException(
                        $"Component '{componentId}' requires a registered runtime handler before it can be uninstalled.");
            }
            catch
            {
                foreach (var item in quarantined.AsEnumerable().Reverse())
                {
                    if (Directory.Exists(item.Quarantine) && !Directory.Exists(item.Original))
                        Directory.Move(item.Quarantine, item.Original);
                }
                throw;
            }

            if (pointerExists)
                File.Delete(pointerPath);

            // Only version payloads are removed. User data, settings and logs remain
            // untouched for a later reinstall or manual cleanup by the user.
            foreach (var item in quarantined)
                if (Directory.Exists(item.Quarantine))
                    Directory.Delete(item.Quarantine, recursive: true);

            return pointerExists || versionDirectories.Length > 0;
        }
        finally
        {
            gate.Release();
        }
    }

    public static async Task SetComponentEnabledAsync(
        string componentsRoot,
        string componentId,
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        ValidateComponentId(componentId);
        var root = Path.GetFullPath(componentsRoot);
        EnsureNotReparsePoint(root);
        var componentRoot = SafeChild(root, componentId);
        EnsureNotReparsePoint(componentRoot);
        var gate = GetComponentUpdateGate(root, componentId);
        await gate.WaitAsync(cancellationToken);
        try
        {
            var pointerPath = Path.Combine(componentRoot, "active.json");
            EnsureNotReparsePoint(pointerPath);
            var previous = ReadActivePointer(pointerPath)
                ?? throw new InvalidOperationException($"Component '{componentId}' has no active version.");
            var componentMetadata = ReadInstalledComponentMetadata(root, componentId, previous.Version);
            WriteActivePointer(pointerPath, new ActiveComponentVersion(previous.Version, enabled));
            try
            {
                await ApplyRuntimeHandlerAsync(
                    componentId,
                    enabled,
                    enabled ? GetActiveComponentDirectory(root, componentId) : null,
                    componentMetadata.RequiresRuntimeHandler,
                    cancellationToken);
            }
            catch (Exception activationError)
            {
                WriteActivePointer(pointerPath, previous);
                try
                {
                    var restoreEnabled = previous.Enabled ?? true;
                    await ApplyRuntimeHandlerAsync(
                        componentId,
                        restoreEnabled,
                        restoreEnabled ? GetActiveComponentDirectory(root, componentId) : null,
                        componentMetadata.RequiresRuntimeHandler,
                        CancellationToken.None);
                }
                catch (Exception restoreError)
                {
                    throw new AggregateException(
                        "Component state change failed and the previous runtime state could not be restored.",
                        activationError, restoreError);
                }
                throw;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public static async Task RollbackComponentAsync(
        string componentsRoot,
        string componentId,
        string targetVersion,
        string currentAppVersion,
        CancellationToken cancellationToken = default)
    {
        ValidateComponentId(componentId);
        var root = Path.GetFullPath(componentsRoot);
        EnsureNotReparsePoint(root);
        var componentRoot = SafeChild(root, componentId);
        EnsureNotReparsePoint(componentRoot);
        var gate = GetComponentUpdateGate(root, componentId);
        await gate.WaitAsync(cancellationToken);
        try
        {
            var pointerPath = Path.Combine(componentRoot, "active.json");
            var previous = ReadActivePointer(pointerPath);
            var previousMetadata = previous is null
                ? null
                : ReadInstalledComponentMetadata(root, componentId, previous.Version);
            RollbackComponent(root, componentId, targetVersion, currentAppVersion);
            var targetMetadata = ReadInstalledComponentMetadata(root, componentId, targetVersion);
            try
            {
                var enabled = previous?.Enabled ?? true;
                await ApplyRuntimeHandlerAsync(
                    componentId,
                    enabled,
                    enabled ? GetActiveComponentDirectory(root, componentId) : null,
                    targetMetadata.RequiresRuntimeHandler,
                    cancellationToken);
            }
            catch (Exception activationError)
            {
                if (previous is null)
                {
                    if (File.Exists(pointerPath)) File.Delete(pointerPath);
                }
                else
                {
                    WriteActivePointer(pointerPath, previous);
                }
                try
                {
                    var restoreEnabled = previous is not null && (previous.Enabled ?? true);
                    var restoreDirectory = restoreEnabled && previous is not null
                        ? GetActiveComponentDirectory(root, componentId)
                        : null;
                    await ApplyRuntimeHandlerAsync(
                        componentId, restoreEnabled, restoreDirectory,
                        previousMetadata?.RequiresRuntimeHandler ?? false, CancellationToken.None);
                }
                catch (Exception restoreError)
                {
                    throw new AggregateException(
                        "Component rollback failed and the previous runtime state could not be restored.",
                        activationError, restoreError);
                }
                throw;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private static void SetComponentEnabled(string componentsRoot, string componentId, bool enabled)
    {
        ValidateComponentId(componentId);
        var root = Path.GetFullPath(componentsRoot);
        EnsureNotReparsePoint(root);
        var componentRoot = SafeChild(root, componentId);
        EnsureNotReparsePoint(componentRoot);
        var pointerPath = Path.Combine(componentRoot, "active.json");
        EnsureNotReparsePoint(pointerPath);
        var pointer = ReadActivePointer(pointerPath)
            ?? throw new InvalidOperationException($"Component '{componentId}' has no active version.");
        WriteActivePointer(pointerPath, new ActiveComponentVersion(pointer.Version, enabled));
    }

    private static void RollbackComponent(
        string componentsRoot, string componentId, string targetVersion, string currentAppVersion)
    {
        ValidateComponentId(componentId);
        if (!Version.TryParse(targetVersion, out _)
            || !Version.TryParse(currentAppVersion, out var appVersion))
            throw new ArgumentException("Component or application version is invalid.");
        var root = Path.GetFullPath(componentsRoot);
        EnsureNotReparsePoint(root);
        var componentRoot = SafeChild(root, componentId);
        EnsureNotReparsePoint(componentRoot);
        var versionRoot = SafeChild(componentRoot, targetVersion);
        EnsureNotReparsePoint(versionRoot);
        var metadataPath = Path.Combine(versionRoot, "component.json");
        var contentPath = Path.Combine(versionRoot, "content");
        EnsureNotReparsePoint(metadataPath);
        EnsureNotReparsePoint(contentPath);
        if (!File.Exists(metadataPath) || !Directory.Exists(contentPath))
            throw new InvalidOperationException("The requested rollback version is not completely installed.");
        var metadata = JsonSerializer.Deserialize<ComponentUpdatePackage>(
            File.ReadAllText(metadataPath), JsonOptions)
            ?? throw new InvalidDataException("Installed component metadata is malformed.");
        if (!IsReusableInstalledVersion(versionRoot, metadata))
            throw new InvalidDataException("The requested rollback version failed installed-content integrity verification.");
        if (metadata.Id != componentId || metadata.Version != targetVersion
            || !Version.TryParse(metadata.MinimumAppVersion, out var minimum)
            || (metadata.MaximumAppVersion is not null
                && !Version.TryParse(metadata.MaximumAppVersion, out _))
            || appVersion < minimum
            || (metadata.MaximumAppVersion is not null && appVersion > Version.Parse(metadata.MaximumAppVersion)))
            throw new InvalidOperationException("The requested rollback version is not compatible with this KOMOO version.");
        var pointerPath = Path.Combine(componentRoot, "active.json");
        var existing = ReadActivePointer(pointerPath);
        WriteActivePointer(pointerPath, new ActiveComponentVersion(targetVersion, existing?.Enabled ?? true));
    }

    public static string? GetActiveComponentDirectory(string componentsRoot, string componentId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentsRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(componentId);
        ValidateComponentId(componentId);
        var root = Path.GetFullPath(componentsRoot);
        EnsureNotReparsePoint(root);
        var componentRoot = SafeChild(root, componentId);
        EnsureNotReparsePoint(componentRoot);
        var pointer = ReadActivePointer(Path.Combine(componentRoot, "active.json"));
        if (pointer is null || !(pointer.Enabled ?? true)) return null;
        var activeVersion = pointer.Version;
        if (!Version.TryParse(activeVersion, out _))
            throw new InvalidDataException("Active component version is invalid.");

        var versionRoot = SafeChild(componentRoot, activeVersion);
        EnsureNotReparsePoint(versionRoot);
        var contentRoot = Path.Combine(versionRoot, "content");
        EnsureNotReparsePoint(contentRoot);
        return Directory.Exists(contentRoot) ? contentRoot : null;
    }

    private static void EnsureNotReparsePoint(string path)
    {
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Component store paths cannot be reparse points: " + path);
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }

    private static void ValidateComponentId(string componentId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentId);
        if (!Regex.IsMatch(componentId, "^[a-z0-9][a-z0-9._-]{0,63}$"))
            throw new ArgumentException("Component ID is invalid.", nameof(componentId));
    }

    private static ActiveComponentVersion? ReadActivePointer(string pointerPath)
    {
        EnsureNotReparsePoint(pointerPath);
        if (!File.Exists(pointerPath)) return null;
        try
        {
            var pointer = JsonSerializer.Deserialize<ActiveComponentVersion>(
                File.ReadAllText(pointerPath), JsonOptions);
            if (pointer is null || string.IsNullOrWhiteSpace(pointer.Version))
                throw new InvalidDataException("Active component pointer is empty or malformed.");
            return pointer;
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("Active component pointer is malformed.", e);
        }
    }

    private static string? ReadActiveVersion(string pointerPath) => ReadActivePointer(pointerPath)?.Version;

    private static void WriteActivePointer(string pointerPath, ActiveComponentVersion pointer)
    {
        var temp = pointerPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var json = JsonSerializer.Serialize(pointer, JsonOptions);
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            File.Move(temp, pointerPath, true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private static string SafeChild(string parent, string child)
    {
        var fullParent = Path.GetFullPath(parent);
        var fullChild = Path.GetFullPath(Path.Combine(fullParent, child));
        var prefix = fullParent.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!fullChild.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Component path escapes its installation directory.");
        return fullChild;
    }

    private static void PruneOldComponentVersions(
        string componentRoot, string activeVersion, string? previousVersion)
    {
        if (!Directory.Exists(componentRoot)) return;
        foreach (var directory in Directory.GetDirectories(componentRoot))
        {
            var version = Path.GetFileName(directory);
            if (!Version.TryParse(version, out _)
                || string.Equals(version, activeVersion, StringComparison.Ordinal)
                || string.Equals(version, previousVersion, StringComparison.Ordinal))
                continue;

            // Keep the active version and the immediately previous version for
            // rollback. Ignore staging/download folders and refuse to traverse
            // reparse points during cleanup.
            try
            {
                EnsureNotReparsePoint(directory);
                Directory.Delete(directory, recursive: true);
            }
            catch (IOException)
            {
                // Cleanup is best-effort and must never invalidate an already
                // activated component or remove its active version.
            }
            catch (UnauthorizedAccessException) { }
            catch (InvalidDataException) { }
        }
    }

    private static bool IsReusableInstalledVersion(string installedPath, ComponentUpdatePackage expected)
    {
        if (!Directory.Exists(installedPath)) return false;
        try
        {
            EnsureNotReparsePoint(installedPath);
            var metadataPath = Path.Combine(installedPath, "component.json");
            var contentPath = Path.Combine(installedPath, "content");
            var hashPath = Path.Combine(installedPath, "content.sha256");
            EnsureNotReparsePoint(metadataPath);
            EnsureNotReparsePoint(contentPath);
            EnsureNotReparsePoint(hashPath);
            if (!File.Exists(metadataPath) || !Directory.Exists(contentPath) || !File.Exists(hashPath))
                return false;

            var installed = JsonSerializer.Deserialize<ComponentUpdatePackage>(
                File.ReadAllText(metadataPath), JsonOptions);
            if (installed is null
                || installed.Id != expected.Id
                || installed.Version != expected.Version
                || installed.PackageSize != expected.PackageSize
                || !string.Equals(installed.Sha256, expected.Sha256, StringComparison.OrdinalIgnoreCase)
                || installed.MinimumAppVersion != expected.MinimumAppVersion
                || installed.MaximumAppVersion != expected.MaximumAppVersion
                || installed.RequiresRuntimeHandler != expected.RequiresRuntimeHandler)
                return false;

            var expectedContentHash = File.ReadAllText(hashPath).Trim();
            if (!Regex.IsMatch(expectedContentHash, "^[A-Fa-f0-9]{64}$")) return false;
            var actualContentHash = ComputeContentSha256(contentPath);
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(expectedContentHash), Convert.FromHexString(actualContentHash));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException
            or JsonException or InvalidDataException or ArgumentException)
        {
            return false;
        }
    }

    private static string ComputeContentSha256(string contentRoot)
    {
        var root = Path.GetFullPath(contentRoot);
        EnsureNotReparsePoint(root);
        if (!Directory.Exists(root))
            throw new InvalidDataException("Installed component content directory is missing.");

        var files = new List<string>();
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var directory = pending.Pop();
            EnsureNotReparsePoint(directory);
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                EnsureNotReparsePoint(entry);
                if (Directory.Exists(entry)) pending.Push(entry);
                else if (File.Exists(entry)) files.Add(entry);
            }
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var file in files.OrderBy(path => Path.GetRelativePath(root, path), StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            hash.AppendData(Encoding.UTF8.GetBytes(relative + "\\0"));
            using var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
            var buffer = new byte[81920];
            int read;
            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                hash.AppendData(buffer, 0, read);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static void ExtractZipSafely(string archivePath, string destination)
    {
        Directory.CreateDirectory(destination);
        using var archive = ZipFile.OpenRead(archivePath);
        if (archive.Entries.Count > MaximumZipEntries)
            throw new InvalidDataException("Component archive contains too many entries.");

        long expanded = 0;
        foreach (var entry in archive.Entries)
        {
            var unixType = (entry.ExternalAttributes >> 16) & 0xF000;
            if (unixType == 0xA000)
                throw new InvalidDataException("Symbolic links are not allowed in component archives.");

            ValidateArchiveEntryName(entry.FullName);
            var target = SafeChild(destination, entry.FullName.Replace('/', Path.DirectorySeparatorChar));
            if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
            {
                Directory.CreateDirectory(target);
                continue;
            }

            if (entry.Length < 0 || expanded + entry.Length > MaximumExpandedBytes)
                throw new InvalidDataException("Expanded component archive exceeds the allowed size.");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var source = entry.Open();
            using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            var buffer = new byte[81920];
            long entryBytes = 0;
            while (true)
            {
                var read = source.Read(buffer, 0, buffer.Length);
                if (read == 0) break;
                entryBytes += read;
                if (entryBytes > entry.Length || expanded + entryBytes > MaximumExpandedBytes)
                    throw new InvalidDataException("Expanded component archive exceeds its declared size.");
                output.Write(buffer, 0, read);
            }
            if (entryBytes != entry.Length)
                throw new InvalidDataException("Component archive entry length does not match its header.");
            expanded += entryBytes;
        }
    }

    private static void ValidateArchiveEntryName(string entryName)
    {
        if (string.IsNullOrWhiteSpace(entryName)
            || entryName.StartsWith('/') || entryName.StartsWith('\\')
            || Path.IsPathRooted(entryName) || entryName.Contains(':'))
            throw new InvalidDataException("Component archive contains a rooted or invalid path.");

        var normalized = entryName.Replace('\\', '/');
        var segments = normalized.TrimEnd('/').Split('/');
        foreach (var segment in segments)
        {
            if (segment.Length == 0 || segment is "." or ".."
                || segment.EndsWith(' ') || segment.EndsWith('.')
                || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new InvalidDataException("Component archive contains an unsafe path segment.");

            var deviceName = segment.Split('.')[0];
            if (Regex.IsMatch(deviceName, "^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])$", RegexOptions.IgnoreCase))
                throw new InvalidDataException("Component archive contains a reserved Windows device name.");
        }
    }

    private sealed record ActiveComponentVersion(string Version, bool? Enabled = null);
}
