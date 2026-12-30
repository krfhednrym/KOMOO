# KOMOO Roadmap — Reconciled 2026-12-30

> This roadmap is ordered by dependencies and acceptance evidence, not by the historical M-number sequence. Exact state is in [PROJECT_STATUS.md](PROJECT_STATUS.md). Do not repeat merged work.

| Priority | Milestone | Current state | Accept when |
|---|---|---|---|
| P0-A | Recover project state and stop duplicate work | Reconciled snapshot, mindmap, feature matrix, checkpoint, and logs updated on PR #26 branch | Every session starts from current PR/CI state and does not repeat completed work |
| P0-B | Browser foundation decision | Current app is WPF + WebView2; Brave v1.101.68 + matching brave-core tag pinned; no source build yet | Dedicated Windows runner builds an unmodified Brave baseline reproducibly; licenses, toolchain, resource cost and module integration reviewed; explicit go/no-go |
| P0-C | Portable ZIP → managed updates | PR #26 adds migration UI and MSI test; Build #750 PASS for x64 MSI install to D:, profile/settings preservation before/after startup, managed UI recognition, and synthetic delta reconstruction. Build #761 adds explicit D: data-folder assertion; Build #774 validates focused managed UI refactor | First migration gates are green on Build #750; exact-head retests pending. Actual installed-app update/apply/restart/recovery is a separate P0-D gate |
| P0-D | Real core update acceptance | CI-only local-source test implementation in progress; exact-head validation pending | Installed app checks local feed, downloads the actual delta asset, applies/restarts to v2, verifies the new package/profile, then manually downgrades/restarts to v1. Add corrupted-package failure recovery and assess a production rollback control separately |
| P0-E | Production component updates | Engine/UI in PR #23; production public key is null and signing secret not provisioned | Public key pinned, matching secret configured, signed feed published, independent component update/disable/re-enable/history/rollback tested |
| M1 | Existing shell and browser baseline | Main; v0.1.1 user-tested | Maintain stable AR/EN, data folder, basic browsing, Home and controls on Windows 10 |
| M2 | Browser acceptance and missing browser basics | PR #23 integrated batch CI-green; user acceptance pending | Verify tab/session, bookmarks/history, Memory Saver, fullscreen and shortcuts; then plan missing private mode, tab groups, PIP, reading list, zoom/accessibility |
| M3 | Kick chat UI integration | Transport and panel component merged; panel not mounted in MainWindow | Display read-only chat in selected browser host, with reconnect/TLS and Windows 10 validation |
| M4 | Kick player/VOD/media | Mostly not implemented | Live/VOD playback controls, quality, resume, seek, mini-player, diagnostics and legally permitted recording/download acceptance |
| M5 | Usage monitor | UsageLedger/HLS estimator core merged; NetworkUsageTracker/UI absent | Controlled local HTTP test proves per-tab/per-host accounting, cache handling, no double count, retention and clear/export |
| M6 | Downloader | aria2 segmented engine merged; saved queue PR #19 open/unmerged; UI absent | Review/fix PR #19, integrate queue/UI, verify pause/resume after restart and byte integrity |
| M7 | Privacy and extensions | uBOL probe/runtime test only; general manager absent | Signed component, permissions, per-site controls, realistic limits and Windows 10 compatibility |
| M8 | Password manager and credential security | Not started | DPAPI/credential storage, origin-safe autofill, unlock and secret redaction tests |
| M9 | Subtitles/STT/translation | Not started | Existing captions first, then progressive audio STT, Arabic/target-language translation, timed SRT/VTT export and cost controls |
| M10 | Upscaling/interpolation | Not started | Benchmark maintained engines on GTX 1650 Ti; manual opt-in, latency/artifact controls |
| M11 | Eye comfort/reading and remaining Kick addendum | Not started / not confirmed | Compare against Master Prompt and Kick addendum; avoid duplicates and automatic purchases/claims |

## Execution rules
- No interim ZIPs or tiny user test cycles. Group changes into one coherent candidate.
- Keep CI and user acceptance separate; no CI pass implies user-PC pass.
- Work on independent tasks while a workflow is running; record the exact pending test.
- Do not merge PR #23/#26 until code review and acceptance gates pass.
