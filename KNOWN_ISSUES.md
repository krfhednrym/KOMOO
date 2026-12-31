# Known issues and risks
| Issue | State |
|---|---|
| Address field has no visible Go/arrow button; selecting/replacing the full URL is inconvenient | implementation proposed in PR #3; pending CI/review; Enter navigation works |
| Home control navigates to Kick; user wants a useful start page with shortcuts and search | implementation proposed in PR #3; fixed default shortcuts for now; pending CI/review |
| Page translation is absent in v0.1.0 | not implemented; planned feature, not a test failure |
| User-created D: data folder: exact path and selection/migration route not confirmed | open: confirm and verify safely |
| Cloud session cannot run/test a Windows GUI; user must test each release | open |
| Kick's private web APIs may change or reject non-browser requests (not tested) | open: test in M3 |
| User's laptop had VIDEO_TDR_FAILURE blue screens (Nov 2026); confirm fixed before GPU features | ask user |
| WebView2 supports only a subset of extension APIs; TubeSize may not run | plan: native port |
| Windows 10 support horizons (WebView2 updates to Oct 2028 per Microsoft) | watch |
| First update (delta) not exercised until a second release | open |
| Setup.exe installs under C: by default; use the Portable zip on D: | documented |
| Builds are unsigned: Windows SmartScreen may warn | expected |
| Actions v4 warn about Node 20 deprecation | open, harmless now |
| Top navigation button says Kick but opens Home | fix proposed in PR #4; awaiting CI |
| Kick video fullscreen leaves KOMOO toolbar and Windows taskbar visible | open: implement two explicit fullscreen modes |
| In-app updater downloaded ~65 MB although a 146,775-byte v0.1.1 delta asset exists | open: inspect Velopack delta selection/fallback; user-observed size is approximate |
| Fullscreen: two switchable modes (with / without taskbar), app toolbar hidden in both, slides down when mouse hits top edge (user requirement) | open: #6 lacks the reveal; video fullscreen overrides the immersive mode |

| Ad blocking is not in main; proven only in probe (#11) and the unmerged claude/release-0.2.0 build (2 of 5 test ad scripts blocked in the probe) | open: ship as signed component |
| Legacy standalone Kick Chat transport/panel | removed from PR #32 candidate along with PusherClient dependency; native Kick chat remains inside the normal Kick website |
| Network Usage Monitor | PR #32 connects the UsageLedger to every WebView2 tab and adds a bilingual UI; exact-head CI is running and controlled local HTTP payload/redirect/cache acceptance remains open |
| Download engine existed without UI in main | PR #32 adds Download Manager UI and pinned aria2 runtime; exact-head CI pending, not released |
| Partial downloads are bound to the exact URL; a re-signed URL (new token) returns DifferentSource | open: offer restart/re-link in UI |

| Kick Augmenter reference features | PR #32 now bundles a trimmed Apache-2.0 uKick derivative as KOMOO Kick Tools for in-page chat filtering/quick-block, layout, danmaku, active-user, volume/theme and screenshot features; KOMOO playback memory adds per-channel quality/volume and per-VOD position/rate with Undo; Daily Reward dialog auto-opens once per UTC day without auto-claim. Package/runtime tests are added but the current head still needs Windows CI and live Kick validation; weekly/event/Drops popup handling remains open |


## 2026-12-31 — Global user-reported acceptance failure
The user reports that none of the functionality delivered so far is actually working for them. Exact installed build, individual scenarios, and logs were not provided, so this is recorded as a global user acceptance failure rather than attributing invented causes to individual features. Treat all existing feature claims as not user-verified. Freeze new feature expansion and follow docs/REUSE_MIGRATION_AUDIT.md. Do not ask for repeated intermediate test builds; first establish the modular upstream-backed architecture and a coherent stable candidate.
