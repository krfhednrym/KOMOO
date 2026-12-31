# Kick Augmenter feature integration

Updated: 2026-12-30

## Correct product requirement

The intended reference is **Kick Augmenter**, not WesUtil and not a standalone Kick Chat application/window.

Kick stays an ordinary website inside KOMOO. Do not add:
- A separate Kick Chat toolbar button or WPF window.
- A second chat implementation that duplicates Kick's native chat.
- A large separate Electron/Node app or another browser process.

The user wants selected useful Kick Augmenter capabilities integrated into KOMOO's existing browser/player, using existing open-source code only when its license and provenance permit reuse. The Chrome Web Store extension itself is a feature reference, not an instruction to bundle its proprietary package wholesale.

## Reference and scope

Official Chrome Web Store listing:
https://chromewebstore.google.com/detail/kick-augmenter/hdhpmccblalleagomabbfnpkbcpojfpd

At the current listing snapshot, Kick Augmenter is version 0.0.39, approximately 1.78 MiB, updated 2026-12-23. Its feature catalogue includes:
- Remember volume and quality, including per-channel preferences.
- Resume VOD playback from the last position.
- Stream player controls, theater mode, rewind, quality/FPS/telemetry indicators.
- VOD and clip download actions and clip search.
- Chat pause/scrollback, keyword alerts, quick messages, user notes, roster and chat layout controls.
- Daily reward progress and optional auto-claim, plus stream-start notifications and followed-channel watch time.

The store's privacy disclosure says the extension handles personally identifiable information, authentication information, location, user activity, and website content. It also describes an optional account-linking flow that sends a Kick session to the developer's server. These disclosures require a privacy/security review before any package could be considered for distribution. Do not copy session cookies, embed extension secrets, or send Kick credentials or page content to KOMOO services.

## Prioritized KOMOO implementation

### Priority 1 — Kick Monitor
1. Add a user-controlled Kick Monitor. When Kick's native top-bar button changes to `Claim Reward`, open the native daily-reward dialog once per UTC day. Never click the Claim button inside the dialog; the user performs the claim. Detect gift / weekly case / Drops states separately only after their UI is verified.
2. Remember VOD playback position locally per VOD and resume on revisit, with an Undo / dismiss affordance.
3. Remember quality and volume per channel locally, with sensible fallback if the saved quality is unavailable.
4. Keep settings and history in the existing KOMOO data folder; no cloud account or third-party telemetry.

### Priority 2 — player conveniences
- Theater-mode preference, playback speed, rewind/seek shortcuts, and basic player-state recovery only where WebView2/Kick exposes stable controls.
- Add quality/FPS/stream statistics only if measured reliably and without a heavy polling loop.
- Clip/VOD download actions must route through KOMOO's own downloader, preserve the site's access controls, and not bypass DRM or authentication restrictions.

### Priority 3 — selected chat usability inside the native page
- PR #32 now packages a trimmed Apache-2.0-licensed uKick derivative as **KOMOO Kick Tools** rather than rebuilding chat enhancements from scratch.
- It retains in-page chat filtering and quick-block controls, chat layout, danmaku, active-user display, volume/theme helpers, and screenshot tools.
- Kick's native chat remains the only chat surface. No second message transport, Pusher client, chat history service, standalone chat window, or separate browser process is added.
- KOMOO's own KickPlaybackMemory continues to own per-channel quality memory, VOD resume/Undo, per-channel volume, and the safe Daily Reward dialog monitor.


## Reuse and licensing rules

- Do not copy or redistribute Kick Augmenter code/assets unless an explicit license or written permission covering that exact source is verified.
- The limited quality-memory storage approach is separately attributed in `docs/KICK_QUALITY_LICENSE_NOTICE.md`; KOMOO does not include the referenced projects' broader player-store prototype hook or their UI.
- Use the listing as a functional reference only until the exact package/source and license are verified.
- Prefer independent implementation against documented browser/player behavior or verified open-source libraries with compatible licenses.
- Do not adopt a third-party package just because its feature list is similar.
- Pin any approved third-party dependency to an exact version and SHA-256, include notices/source obligations, and ship it as a signed independently rollbackable component only after a compatibility and privacy review.


## Reward monitor implementation notes

- Kick's official help page says the top-bar Daily Rewards button is disabled while progress is incomplete, then changes to `Claim Reward` when the one-hour requirement is reached; opening it shows the claim dialog. KOMOO's monitor follows that visible UI flow and does not call Kick's private reward API or extract a session token.
- Open-source reference reviewed: [KickLoot](https://github.com/harmiczek/KickLoot), MIT. Its published implementation reads `document.cookie` / `session_token` and calls `web.kick.com` gamification endpoints directly to claim rewards. Do not transplant that credential/API approach into KOMOO; use it only as a feature reference unless a safer, documented integration is proven.
- Current PR #32 behavior: a visible, persisted toolbar toggle enables/disables the monitor. When enabled, the page script looks only for the exact native `Claim Reward` button and opens the native dialog once per UTC day using a shared `localStorage` UTC-day marker across Kick tabs and browser restarts. It never presses the in-dialog Claim button. The same page script remembers a trusted quality-menu selection per channel through Kick's `sessionStorage.stream_quality` contract, with the preference saved under a KOMOO-namespaced key in the WebView2 profile on the user's data drive. VOD position/playback rate and per-channel volume are saved in KOMOO's local JSON store. Automatic VOD resume now displays a small Undo action for 10 seconds, allowing the viewer to return to the pre-resume position. These integrations are best-effort and need exact-head CI plus live Kick validation.

## Bundled open-source extension integration — PR #32

- The exact Kick Augmenter Chrome Web Store package is not redistributed: its public listing does not provide a reusable source license, and its privacy disclosure includes authentication information, location, activity, and website content. It also describes account linking that sends a Kick session to the developer service.
- Instead, PR #32 packages **uKick 4.0.0.0** by berkaygediz, pinned to commit `1f8549494986ee0d1f548dda85ad6c0e45c004cb`, under Apache License 2.0. The upstream license and attribution are included in `release/third-party/uKick-APACHE-2.0.txt` and `release/third-party/uKick-NOTICE.txt`.
- The reproducible builder is `tools/KickExtension/Build-KickTools.ps1`. It preserves upstream source/README/manifest in the package, restricts host access and injection to HTTPS Kick domains, and removes the background worker, popup/options pages, native-messaging/alarms permissions, broad optional host permissions, Meshranium integration, and remote-list subscription surface. The pinned upstream Chromium tree is about 483 KiB before trimming; after removing the options/popup/background/integration files and adding notices, the expected package is roughly 0.37 MiB. The Windows build measured the trimmed package at **391,987 bytes** (~0.37 MiB).
- KOMOO disables uKick's TV redirect and auto-quality controller because KOMOO's own KickPlaybackMemory owns quality selection. The uKick DOM observer debounce is raised from 50ms to 100ms to reduce repeated work on busy pages.
- The extension is installed from the local package through WebView2's extension runtime handler. A visible `K+` toolbar toggle independently enables/disables it; the installed path is persisted under the KOMOO data folder so disable/re-enable survives app restarts. No standalone Kick Chat window or second chat implementation is added.
- Package validation and real-app install/enable/disable acceptance checks passed. The loopback WebView2 runtime probe also passed: content script and web-accessible modules injected, stopped when disabled, and resumed when re-enabled. Live Kick-page/account validation is still required before release.

## Host compatibility

KOMOO currently uses WebView2. Its documented extension API can load an unpacked extension from a local folder via `CoreWebView2Profile.AddBrowserExtensionAsync`; that alone does not prove an arbitrary extension is compatible. If a future requirement truly needs a Chrome extension, inspect its exact Chromium package, manifest version, permissions, service worker, APIs and runtime behavior against the shipped WebView2 runtime before integration.

For the selected Kick Monitor features, prefer a small first-party KOMOO module over bundling an entire browser extension. It must work in the existing browser tab and must not add a separate browser or chat process.

## Acceptance criteria

- No standalone Kick Chat button/window is present.
- Kick opens as the normal site in the KOMOO browser.
- KOMOO Kick Tools loads only on HTTPS Kick pages and its toolbar toggle can disable/enable it independently; the native reward monitor only opens the visible Daily Reward dialog and never auto-claims.
- VOD resume, quality and volume preferences persist locally and are isolated per VOD/channel.
- The monitor does not send authentication information, cookies, chat messages, or page content to KOMOO servers.
- No background service worker, native-messaging host, remote-list sync, or heavy background polling is packaged; the DOM observer debounce is 100ms. Low-memory behavior still needs measurement.
- Windows 10 / low-memory target behavior is measured.
- Build, real-app UI tests, and browser runtime tests pass on the exact commit.


## Stable WebView2 identity
The generated unpacked KOMOO Kick Tools package now carries a fixed public `manifest.key`, and the host pins the derived extension ID `ceaempogoocdhdmhnnmpeppelgmfnbbn`. The key is public identity material, not a private signing secret. The WebView2 runtime adapter verifies the returned ID and removes/uninstalls by ID rather than display name.
