# KOMOO Component Catalog & Integration Map

Authoritative inventory of independently managed capabilities. Keep synchronized with actual source and exact PR/release state. A planned design or UI stub is not an integrated component.

## Required record per component
- ID / display name and user need / acceptance criteria
- Upstream candidates, official repository and selection/rejection rationale
- Exact selected release/tag/commit or package version
- License, provenance, notices, modifications and redistribution/source obligations
- Exact reusable source directories/files, APIs/CLI, assets and dependencies
- Integration boundary, host contract, adapter, process/runtime and UI entry points
- Settings, permissions, owned data paths and migration rules
- Install, enable/disable, update, rollback, uninstall and unsupported actions
- Exact commit/build validation; automated and user verification separately
- Status and blockers

## Initial inventory
This is a starting inventory from existing project records, not proof that target component architecture is complete. Verify main and active PR heads before changing status.

| Component | Existing upstream / implementation evidence | Architecture concern | Required next action |
|---|---|---|---|
| Browser host | WPF + WebView2 in current candidate; project records say it is not Brave | Host-level runtime; Brave-derived foundation requirement remains unresolved in prior records | Compare open-source browser embedding/fork options and document feasibility; do not relabel WebView2 as Brave |
| Downloader | aria2 1.37.0 pinned in PR #32 records; source archive and GPL notice packaged | Verify exact current integration and independent component lifecycle | Audit actual files/package boundary; document adapter, upstream pin and lifecycle |
| Kick tools | Trimmed uKick 4.0.0.0 derivative, Apache-2.0, pinned commit 1f8549494986ee0d1f548dda85ad6c0e45c004cb in PR #32 records | Upstream extension plus first-party bridge; verify independent lifecycle integration | Preserve provenance; map package, bridge, UI toggle and lifecycle |
| Network usage monitor | WebView2 CDP tracking described in PR #32 records | First-party capability; check reusable upstream options | Research candidates; retain only necessary custom glue if no suitable upstream exists |
| Ad/tracker blocking | uBlock Origin Lite integration described in older feature records | Verify exact package and independent lifecycle on current branch | Pin provenance, permissions, package and update path |
| Player/media | libmpv, yt-dlp and FFmpeg appear in earlier architecture proposal only | Mention in proposal does not mean integrated | Research/select actual upstream components; do not create playback/extraction engines |
| Subtitles/translation | No complete component established in current records | Planned only | Compare existing extraction, translation and local-model adapters before implementation |
| Extension manager | Component framework mentioned in prior feature records | General Chrome extension import/compatibility incomplete | Verify runtime support per extension; do not claim blanket Chrome compatibility |

## Audit queue
1. Inspect main and active PRs for every substantial first-party engine.
2. Search upstream alternatives and record candidates, licenses, reusable source and dependency footprint.
3. Identify duplicated/monolithic services and components lacking independent lifecycle controls.
4. Produce prioritized migration plan preserving working behavior and user data.
5. Update inventory only with exact code and test evidence.
