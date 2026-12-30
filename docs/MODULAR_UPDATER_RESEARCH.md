# Modular updater and plugin architecture research

Date: 2026-12-30

## Decision

KOMOO needs two update paths, not one:

1. **Independently versioned components** (shortcut data, home-page content, extension assets, and later isolated feature assemblies): fetch only the selected component package, verify it, stage it beside the active version, then atomically switch its active-version pointer. The app can reload the resource or restart to load a new module.
2. **Application-core changes** (the host executable, MainWindow, shared Core contracts, WebView2 host): retain Velopack. Its delta package reconstructs a newer full application package; it is not a component/plugin marketplace and may choose a full package when that is more efficient.

## Existing open-source references reviewed

- **Velopack**: already used by KOMOO. Its official documentation says delta packages are binary patches of individual files from the previous full package; multiple deltas can be applied sequentially, and the updater may choose the full package based on a size/chain heuristic. Keep this for host/core releases, not independent component releases.
- **Weikio.PluginFramework**: MIT-licensed .NET plugin framework with WPF/WinForms support and catalogs for .NET assemblies, NuGet packages, and scripts. Its README describes the host defining plugin contracts and discovering plugins from folders. This is the closest architectural reference for loading feature assemblies separately. Before adopting the package itself, validate its current target frameworks, maintenance, dependency footprint, and compatibility with KOMOO's .NET 10/WPF target.
- **PluginManager.Net**: demonstrates NuGet-feed discovery/install/update and process-isolated plugin hosting. Its architecture is heavier and targets a different runtime model; do not add it to KOMOO without a compatibility and footprint proof.

## KOMOO implementation direction

- Keep the updater engine dependency-free in Komoo.Core.
- Use a signed manifest, strict compatibility validation, bounded HTTPS downloads, SHA-256 verification, safe ZIP extraction, versioned component directories, and an atomic active pointer.
- Add a small host-side plugin contract/loader only for feature DLLs that are intentionally designed as isolated modules. Use a collectible AssemblyLoadContext with explicit shared-contract resolution; never load arbitrary DLLs just because they appear in a package.
- Do not put arbitrary executable code in shortcut/home-page content packages. Those remain data/assets.
- Do not replace the main application binaries in-place. Host/core changes continue through Velopack and restart.
- Keep user settings, browser profile, and database outside component version folders. Component rollback must never roll back or overwrite user data.

## Current implementation status

PR #17 adds the isolated signed component package engine and automated tests. It is not yet wired into the Update button, does not yet have a production-pinned public key or release signing/hosting, and does not yet prove the installed-app acceptance flow. Do not call it complete or ask the user to test it yet.
