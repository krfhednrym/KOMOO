# Kick browser-extension integration

## Product requirement

Kick remains an ordinary website opened inside KOMOO. Do **not** add a separate Kick Chat toolbar button, WPF chat window, or a second chat implementation. The required experience is an existing browser extension running on the Kick page itself.

## Candidate identified: WesUtil

The closest match found is **WesUtil — Kick.com chat & stream enhancer**.

Published feature set includes:
- A custom chat panel that replaces Kick's native chat UI.
- Kick, 7TV, and BTTV emotes, autocomplete, mentions, highlights, and badges.
- Moderation controls and message history.
- Chat replay synchronized with Kick VODs and clips.
- Inline clip/video/social-link previews and player controls.
- Following-page/layout improvements and optional Twitch chat mirroring.

Published package sizes are approximately 1.6 MiB on the Chrome Web Store and 1.7 MB on Mozilla Add-ons. The add-on is published under Mozilla Public License 2.0. The Firefox listing and Chrome listing are independently published packages; do not assume their binaries or manifests are interchangeable.

References:
- Chrome Web Store: https://chromewebstore.google.com/detail/wesutil/igdnndpfofcemcoellnefdflnmcchmle
- Mozilla Add-ons: https://addons.mozilla.org/en-US/firefox/addon/wesutil/
- Developer privacy policy: https://gist.github.com/wesfeye/e13d7aea0891faaf68620c972fbbb7ee

## Compatibility constraints

The current KOMOO host uses WebView2. Its extension API supports loading an **unpacked local extension directory** through `CoreWebView2Profile.AddBrowserExtensionAsync`; it does not install extensions directly from the Chrome/Edge add-on store. WebView2's extension API is a subset of Chromium extension APIs, and extension UI entry points such as toolbar popups may have no browser chrome surface.

WesUtil's key behavior is page-injected chat/player enhancement, so the primary acceptance criterion is that its content scripts and background/service-worker logic operate correctly on Kick pages. Its exact Chrome package, manifest version, service-worker behavior, required permissions, and API usage must be inspected before packaging. The existence of a generic WebView2 extension loader is not proof of compatibility.

## Security and privacy review

- Request only the Kick and video-CDN host permissions required by the extension; keep optional Twitch permissions disabled.
- Inspect all manifest permissions and the source before packaging. In particular, review access to authentication information and page content.
- The published privacy materials describe optional Twitch/Spotify features and anonymous usage statistics. If the package allows it, default anonymous usage statistics off in the KOMOO-distributed configuration and document any setting that cannot be controlled.
- Never log or transmit Kick session cookies, chat messages, or page content to KOMOO services.
- Preserve the MPL-2.0 license, notices, and the corresponding source for the exact shipped version.
- Pin the exact version and SHA-256. Updates must be delivered as a separately versioned, signed component with rollback.

## Required implementation and acceptance tests

1. Obtain the official Chromium/Chrome package, not an unrelated repack or a Firefox-only XPI.
2. Inspect its manifest and source; produce a permission/API compatibility report against the WebView2 runtime version shipped by KOMOO.
3. Load the unpacked package from the signed `kick-enhancer` component using the existing component runtime registry.
4. Confirm the custom chat panel appears inside a Kick channel page and that the original separate-window UI does not exist.
5. Verify 7TV/BTTV/Kick emotes, message rendering, autocomplete, replies, and moderation UI without performing destructive moderation actions.
6. Verify VOD and clip chat replay remains synchronized after pause, seek, and playback-speed changes.
7. Verify clip/video previews and player controls.
8. Restart KOMOO and confirm the extension remains enabled; test disable, update, and rollback without losing its settings.
9. Run a privacy check: no developer telemetry by default where configurable, no credential leakage, and no chat/page content sent to KOMOO.
10. Run exact-head Windows Build and Real App tests before considering the feature complete.

## Current status

- Standalone Kick Chat window: removed from the active candidate branch.
- Download Manager: retained in the active candidate branch and under CI.
- WesUtil: identified as the likely existing add-on; package acquisition and exact WebView2 compatibility validation remain outstanding. It is **not** yet installed or claimed to work in KOMOO.
- Do not ship a partial hand-built chat substitute if the extension cannot run. In that case, resolve the browser-host architecture (full Chromium/Brave) rather than misrepresenting the feature as complete.
