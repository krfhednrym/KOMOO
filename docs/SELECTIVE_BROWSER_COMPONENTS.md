# Selective browser component evaluation

Updated: 2026-12-30  
Decision: keep the current WPF + WebView2 host; do not build a complete Brave/Chromium fork. Reuse only independently maintainable components that solve a defined KOMOO requirement.

## Evaluation matrix

| Area | Candidate / existing work | Evidence and current state | Decision / next gate |
|---|---|---|---|
| Ad and tracker blocking | uBlock Origin Lite (uBOL) 2026.1228.1533, GPL-3.0 | Exact upstream release, SHA-256, source URL, license and NOTICE are pinned. A standalone WebView2 probe passed (run 52648699523). The integrated candidate includes a WebView2 extension runtime adapter, component package metadata, enable/disable and restore-on-failed-replacement logic. PR #37's full Build passed on exact head 8f66ed21597b9de3981ed6711419e6c1ee0711e2 (run 52837226655), including the live WebView2 uBOL enable/disable/update/rollback probe; Real App passed (run 52837226928). | Best first reusable component; integration candidate CI-tested, not production-released. Production component feed remains fail-closed because its pinned public key/signing secret are not configured. Validate actual filter behavior on representative pages and license/source-notice packaging before release. |
| Fingerprinting protection | Brave Shields internals / browser-engine patches | No independent supported WebView2 component identified that provides Brave-equivalent fingerprint randomization/protection. | Do not copy private Brave patches. Research only supported privacy controls and explain limits; keep this separate from ad blocking. |
| Chrome extension support | WebView2 browser-extension API | The app has an extension runtime adapter and can load supported unpacked extensions. This is not equivalent to full Chrome Web Store UX, arbitrary CRX import, or guaranteed compatibility with all Chrome APIs. | Build a compatibility/import manager only after testing supported APIs, permissions, extension storage, update and rollback. Clearly label unsupported extensions. |
| Memory saving / page suspension | Existing MemorySaverPolicy + MainWindow runtime | The app has a periodic memory-saver loop, checks audio/download/media activity, conservatively protects Kick tabs, and calls WebView2 TrySuspendAsync for eligible hidden tabs. Policy tests exist; this is more than a policy-only stub. Actual RAM reduction and broad suspend/resume edge cases are not yet measured. | Keep the feature; add runtime suspend/resume regression tests and record real memory measurements before claiming a specific RAM saving. Preserve active media, downloads, audio, pinned tabs and protected tabs. |
| Dark mode / eye comfort | Existing app theme and page-level options | No separate Brave-derived component is required for the basic app shell; website darkening and per-site behavior need separate compatibility review. | Prefer lightweight host UI settings and optional per-site injection; avoid a heavy global script or claiming universal dark mode. |
| Video upscale / FPS enhancement | Optional player/media pipeline | Not established as a reusable Brave component; ordinary browser extension code cannot guarantee GPU upscaling or frame generation. | Keep as a separate optional media feature. Prototype only with measured GPU/RAM cost and user-selectable Quality/Normal/Fast modes. |
| Kick-specific features | KOMOO Kick Tools + first-party playback memory | Already separated from the browser host; no full Brave dependency is required. | Keep modular and preserve native Kick chat, safe reward-dialog behavior, local playback preferences and the existing downloader integration. |

## Selection and release rules

1. Pin upstream URL, exact version/commit, SHA-256, license, copyright and required notices before packaging.
2. Prefer official releases and supported APIs; do not copy code with unclear licensing or use private browser APIs.
3. Keep each feature independently disableable and rollbackable through the component manager; preserve user settings/data.
4. Validate signatures and compatibility before activation. An absent/invalid production signing configuration must fail closed.
5. Distinguish source reviewed, packaged, unit-tested, real-app CI-tested, live-site-tested and user-accepted states.
6. Do not bundle all Brave functionality or claim Brave parity. Revisit the browser host only if a concrete requirement cannot be met by a small, maintainable component.

## Current boundary

The uBOL result is the strongest concrete selective-reuse candidate. It does not prove full ad blocking on every website, does not provide fingerprinting protection, and does not complete Chrome extension management. The current candidate is not a stable user release, and no new user test is requested at this stage.
