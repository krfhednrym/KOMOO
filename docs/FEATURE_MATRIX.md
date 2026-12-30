# Feature Matrix — Current Status

> هذه الصفحة تعرض الحالة الحالية. سجل المقارنة التفصيلي لإضافات Kick في [ADDENDUM_KICK_FEATURES.md](ADDENDUM_KICK_FEATURES.md)، والحالة الدقيقة والاختبارات في [PROJECT_STATUS.md](PROJECT_STATUS.md) و[TESTING_REGISTER.md](TESTING_REGISTER.md).

| Feature | Current repository state | User / production status |
|---|---|---|
| Windows shell, AR/EN, data folder | Main | General browsing and YouTube tested on v0.1.x; not full acceptance |
| Browser tabs/session, bookmarks/history, Memory Saver, fullscreen, Home shortcuts | Main (#8); current refinements in PR #23 | CI pass on #23; user acceptance of integrated candidate pending |
| Brave/Chromium browser foundation | Issue #24 research only | P0 architecture gap; no Brave source/build/integration |
| Core updater + portable MSI handoff | Core updater in #23; guided handoff in #26; CI-only local-source live-update harness | MSI install/profile/D: paths/delta integrity PASS Build #761; actual installed-app delta/apply/restart/downgrade test is in CI retest after an updater-window locator failure; failed-package recovery still open |
| Signed modular component updater | PR #23 | CI pass; production feed disabled until keys + signed feed are provisioned |
| uBOL ad-blocking | Probe #11 + runtime lifecycle test in #23 | Narrow technical proof only; not a production ad-block guarantee |
| Kick read-only chat transport | Main (#13–15) | Live Windows runner smoke PASS; user PC not tested |
| KickChatPanel | Main (#16) | Compiled component, not yet wired into MainWindow |
| Kick video/player/VOD | Limited browser playback only | Major feature set not implemented |
| UsageLedger + HLS estimate | Main (#10) | Unit tests pass; no per-tab network tracker/UI or measured traffic validation |
| aria2 segmented downloader | Main (#12) | Engine tests pass; UI not wired |
| Saved download queue | PR #19 + PR #27 merged into main (commits `3544d86` + `9d78bd1`) | Download engine #8/Build #850/Real App #238 PASS; post-merge #9/#268 PASS; main-push Download engine #10/Build #885/Real App #271 ALL PASS | Core now in main; still not wired to downloader UI; no end-user download UI acceptance |
| Subtitles / translation | Not implemented | Planned |
| Passwords / privacy / security UI | Not implemented | Planned |
| Video upscaling / interpolation | Not implemented | Planned; GPU benchmarking pending |

## Kick addendum — implementation caution
- Mo'Kick / Kick Augmenter / Kick Monitor are separate references; their licenses/source availability must be verified before reuse.
- Reward/gift/package popup opening is an existing requirement. Do not duplicate it, and never auto-claim, purchase, subscribe, or click ambiguous actions.
- Reuse existing player/downloader/notifications/statistics modules instead of duplicating feature groups.
