# Component release signing

KOMOO component packages are separate from Velopack application releases. The component updater verifies the detached ECDSA-SHA256 signature over the exact bytes of `manifest.json`; `manifest.sig` contains the Base64 signature.

## Signing key handling

1. Generate one P-256 ECDSA key pair on a trusted administrator workstation using `tools/ComponentRelease/New-SigningKeyPair.ps1`:

   ```powershell
   .\\tools\\ComponentRelease\\New-SigningKeyPair.ps1 -PrivateKeyPath .\\private\\komoo-component-signing.pem -PublicKeyPath .\\public\\komoo-component-public.pem
   ```

   The helper restricts the private file ACL to the current Windows account and prints the public-key SHA-256 fingerprint. Verify the ACL and keep a secure offline backup.
2. Store the **private PEM** only as the repository Actions secret `KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM`. Never commit it, put it in a package, or write it to build logs/artifacts.
3. Pin the matching **public SubjectPublicKeyInfo PEM** in `ComponentUpdateConfiguration.cs` as a C# raw string literal, for example `PinnedPublicKeyPem = """ ... """;`. The release workflow extracts this exact PEM and passes it to the signer. The application must not accept a public key supplied by the downloaded manifest.
4. Back up the private key securely offline. Rotation requires shipping the next trusted public key through a reviewed application-core update before signing with it.

The repository automation cannot create repository secrets through the current GitHub integration. A maintainer must add the secret explicitly in repository Settings → Secrets and variables → Actions.

## Manifest draft format

The release draft is JSON with `schemaVersion`, `appId`, `minimumAppVersion`, optional `maximumAppVersion`, and a `components` array. Each component contains `id`, `version`, `minimumAppVersion`, optional `maximumAppVersion`, and `packageFile` (a ZIP filename located directly under the supplied package root).

Example:

```json
{
  "schemaVersion": 1,
  "appId": "KOMOO",
  "minimumAppVersion": "0.1.0",
  "maximumAppVersion": null,
  "components": [
    {
      "id": "shortcuts",
      "version": "1.0.0",
      "minimumAppVersion": "0.1.0",
      "maximumAppVersion": null,
      "packageFile": "shortcuts-1.0.0.zip"
    }
  ]
}
```

## Build a signed manifest

Run on Windows PowerShell with the private PEM provided through the Actions secret/environment variable:

```powershell
$env:KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM = '<load from secret store; do not paste into shell history>'
$env:KOMOO_COMPONENT_EXPECTED_PUBLIC_KEY_PEM = Get-Content .\public\komoo-component-public.pem -Raw
.\tools\ComponentRelease\New-SignedManifest.ps1 `
  -DraftPath .\release\components\manifest-draft.json `
  -PackageRoot .\release\components\packages `
  -OutputDirectory .\release\components\signed `
  -Repository 'owner/KOMOO' `
  -ReleaseTag 'components'
```

The script requires both `KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM` and `KOMOO_COMPONENT_EXPECTED_PUBLIC_KEY_PEM`. The expected public PEM must be the exact key pinned in the app; the signer derives the public key from the private PEM and compares the DER SubjectPublicKeyInfo bytes in constant time before producing any signature. A mismatched private key is rejected. The script then calculates each package's exact byte length and SHA-256, constructs immutable GitHub release-asset URLs, signs the exact UTF-8 manifest bytes, and writes only `manifest.json` and `manifest.sig`. It refuses missing keys, key mismatch, duplicate/invalid IDs, unsafe filenames, missing packages, and packages larger than the updater's 128 MiB limit.

## Initial release payload

The repository now contains three independently versioned components:
- `shortcuts` v1.0.0: four Home page shortcuts from `release/components/shortcuts/shortcuts.json`.
- `homepage` v1.0.0: bilingual Home page heading/subtitle content from `release/components/homepage/homepage.json`.
- `adblock` v2026.1228.1533: uBlock Origin Lite Chromium build from the pinned official upstream release asset. The source URL, exact 9,453,568-byte size, and SHA-256 `df2da56b58a3322df722771caad81fdf334a482f44254f9f010956d978a7daf0` are recorded in `manifest-draft.json`. The builder verifies the source size/hash/version/name, rejects unsafe ZIP entries/reparse points, and includes the upstream GPL-3.0 license and provenance notice in the component package.

The separate component-release job builds all draft packages as immutable `<component-id>-<version>.zip` assets and signs the manifest before publishing to the stable `components` prerelease tag. It is independent of the Velopack Core release and never publishes an unsigned manifest.

## Not yet production-enabled

The component UI remains fail-closed because the production public key is intentionally not pinned in `ComponentUpdateConfiguration.cs`. Before the app can consume the feed, a maintainer must generate the P-256 key pair, add the private PEM as the Actions secret, review and pin the matching public PEM in the app, then publish the signed release assets. The CI older-install fixture has passed, but it is not a real installed KOMOO upgrade on a user's PC; actual installed-app network-byte measurement remains a final acceptance step. Do not enable a production updater with a placeholder key or unsigned fallback.

## First-party component payload layouts

Component ZIPs are extracted into an immutable version folder. The package's expected data file must be at the root of the ZIP's extracted content:

- `shortcuts`: `shortcuts.json` with an `items` array of at most 30 `{ "title": "...", "url": "https://..." }` entries. Titles are bounded and URLs must be absolute HTTP(S). The Home page HTML-encodes both fields.
- `homepage`: `homepage.json` with `headingEn`, `subtitleEn`, `headingAr`, and `subtitleAr`. Text lengths are bounded and control characters are rejected; the Home page HTML-encodes the content before rendering.
- `adblock`: the unpacked WebView2 extension root; `manifest.json` must be directly at the extracted content root. Runtime activation is handled by the WebView2 adapter, not by arbitrary DLL loading.

A disabled or malformed data-only component falls back to built-in Home page content. A component's installed version folders are retained for compatible rollback; updates must never overwrite a version directory in place.

## Independent component publishing

Component releases do **not** increment KOMOO's `VERSION` and do not use the Velopack release tag. When `release/components/manifest-draft.json` is present on `main`, the separate `component-release` job signs the draft and publishes the ZIP assets plus `manifest.json` / `manifest.sig` to the stable GitHub prerelease tag `components`. The prerelease tag is intentionally separate from the latest stable Velopack release.

The application feed URLs are fixed to:

- `https://github.com/krfhednrym/KOMOO/releases/download/components/manifest.json`
- `https://github.com/krfhednrym/KOMOO/releases/download/components/manifest.sig`

Each package URL in the signed manifest also points to this `components` release. ZIP filenames must include the component version so existing assets remain immutable; update the manifest/signature assets when publishing a new component version. The component publishing job runs independently of the Core release job. If a draft exists but the signing secret is missing, the component job fails closed and publishes nothing.

## Repository package source

The current release draft is `release/components/manifest-draft.json`. Each component's source payload lives in `release/components/<component-id>/`; for example, the shortcuts component is `release/components/shortcuts/shortcuts.json`. The release job runs `tools/ComponentRelease/Build-ComponentPackages.ps1` to create the immutable `<component-id>-<version>.zip` package before signing. It rejects duplicate/invalid IDs, empty source folders, reparse points, unsafe names, and packages above the updater's 128 MiB cap.

The Windows CI test `tests/ComponentRelease.Payload.Tests.ps1` exercises the same package builder and signing tool with an ephemeral key, then verifies the emitted signature, exact package size, and SHA-256. The repository Actions secret is never needed by CI tests; the production release job uses the real Actions secret only when configured.

 
## Live WebView2 extension lifecycle

`WebView2ExtensionRuntimeHandler` is registered against KOMOO's shared WebView2 profile for the `adblock` component. It uses WebView2's extension APIs to enable/disable the extension without deleting profile data, and removes/re-adds the extension from immutable component directories when switching versions or rolling back. The component package builder injects a fixed public `manifest.key` into the verified unpacked upstream payload, producing deterministic WebView2 extension ID `pelpdkfmpdepcaikofafajcfpcnplajb`. The host locates, verifies, enables/disables and uninstalls by this ID rather than localized display name. The upstream Chrome Web Store ID remains provenance metadata only.

The Windows CI probe downloads the exact pinned upstream asset, verifies its SHA-256 and byte size, and tests live enable, disable, re-enable, version-directory switch, and rollback. It also verifies that at least one previously reachable ad script is blocked while an ordinary script remains loadable. This is an actual WebView2 profile/runtime test, not only a mock handler test.


## Runtime-handler contract
The signed component manifest includes `requiresRuntimeHandler`. Data-only components leave it false; executable/browser components such as `adblock` set it true. Install, enable/disable, rollback and uninstall must fail closed if a required handler is not registered. The previous active version's requirement is retained during rollback recovery, and reusing an installed version with a different runtime-handler requirement is rejected.
