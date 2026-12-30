namespace Komoo.App;

/// <summary>
/// Production feed details are intentionally unavailable until the release signing
/// secret exists and its matching public key has been reviewed and pinned here.
/// </summary>
internal static class ComponentUpdateConfiguration
{
    public static Uri? ManifestUri { get; } =
        new("https://github.com/krfhednrym/KOMOO/releases/download/components/manifest.json");

    public static Uri? SignatureUri { get; } =
        new("https://github.com/krfhednrym/KOMOO/releases/download/components/manifest.sig");

    // Do not populate with an unverified or manifest-supplied key.
    public static string? PinnedPublicKeyPem { get; } = null;
}
