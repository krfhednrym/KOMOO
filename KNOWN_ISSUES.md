# Known issues — reconciled 2026-12-30

For exact implementation state and CI evidence, see `docs/PROJECT_STATUS.md` and `docs/TESTING_REGISTER.md`.

| Issue / gap | Current state | Next action |
|---|---|---|
| Browser foundation strategy | Full Brave/Chromium fork deferred by user decision (2026-12-30). KOMOO remains WPF + WebView2 and will selectively reuse independently maintainable components. uBOL has a pinned release and passing WebView2 integration-candidate CI, but no production signed feed yet. | Follow docs/SELECTIVE_BROWSER_COMPONENTS.md; finish signed-feed setup and real-page validation for uBOL, then evaluate other components individually. Do not schedule a full Chromium build. |
| Managed updater failure recovery | MSI migration, profile/D: preservation, delta apply/restart and manual downgrade/restart passed on PR #26 exact head. Corrupt/failed package recovery remains untested. | Add failure/corrupt package recovery and rerun after PR #23 + #26 + #32 integration. |
| Production component feed | Component updater is deliberately fail-closed without production signing configuration. | Pin public key, configure matching Actions private-key secret, publish and verify a signed test feed. Never commit private keys. |
| Live Kick validation | Kick Tools package and Windows runtime lifecycle pass; no live Kick page/account acceptance yet. | Validate actual Kick UI with user-controlled account/session; weekly/event/Drops popup handling remains open. Never auto-claim or purchase. |
| Usage Monitor byte accuracy | Per-tab CDP tracker and UI are integrated; usage-byte controlled HTTP payload/redirect/cache validation remains open. | Verify exact payload accounting, cache/service-worker exclusion, redirects, parallel tabs and failures; do not equate browser encoded bytes with ISP billing. |
| Download Manager full lifecycle | Engine tests pass and real-app UI transfer SHA-256 check passes; final full-app restart persistence test is still in CI. | Require the completed restart test before release. |
| General Chrome extension management | Component framework exists, but import/compatibility UX for arbitrary Chrome extensions is incomplete. | Implement only after Brave/WebView2 foundation decision; show compatibility limitations. |
| Password manager and subtitles | Core files exist in PR #34 but are not connected to the application UI; PR review identified collection-mutability and WebVTT NOTE/STYLE parsing issues. | Fix review findings, add regression tests, then integrate UI and security review. |
| Video player/upscaling/FPS and translation | Not implemented as complete user-facing features. | Keep on roadmap; do not count disconnected classes as completed features. |
| User-PC acceptance | No integrated stable release has been installed/accepted on the user's PC. | Do not ask for interim builds; request one acceptance cycle only after release gates pass. |
| Fullscreen and D: installation | User reported fullscreen/taskbar and C:/D: preferences on older builds; recent candidate contains fixes and configurable data folder but is not yet user-verified. | Keep both as final acceptance checks. |

