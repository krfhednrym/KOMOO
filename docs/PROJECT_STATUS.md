# KOMOO — Reconciled Project Status
**Snapshot:** 2026-12-30 09:xx Cairo  
**Purpose:** One current, cross-session source of truth. This snapshot reconciles the repository, open/closed PRs, issues, releases, CI, collaboration log, and test register. Older checkpoint/roadmap entries are historical evidence, not current status.

## 1. Repository and release truth
- Repository: `krfhednrym/KOMOO`; default branch: `main`.
- `main` currently points to `d56a706a23b65b2cec760bb70f8369c0a4c2c362`. Its tree hash `df5bced9479cc5a1b980431fc0dc7854cad079bf` matches its pre-incident parent `b0402caeb6bbd72e3fc162930f0f5d38b1be5e7c` (which followed the README update from `3252fe71...`). A helper file was accidentally committed to default branch as `e9339b2...` and immediately deleted by `d56a706...`; the resulting tree is identical to `b0402ca...`, and the helper file is absent from main. This was a process mistake; no net file/code change remains on main.
- Latest public release is **v0.1.1** (published 2026-12-29). It includes a portable ZIP, Velopack Setup.exe, and full package assets. It predates today's integrated PR #23/#26 work.
- The user manually tested v0.1.0 and v0.1.1 in prior conversations. Confirmed: app starts, general browsing and YouTube work, Arabic/English works, Home icon works, and the selected data folder on D: remains configured. User-reported issues from v0.1.1: fullscreen did not fully cover the screen, and an update downloaded roughly 65 MB despite a much smaller delta asset being present. The earlier top control labelled “Kick” opened Home; this was corrected in merged PR #4 by renaming it to Home and in PR #5 by changing it to a house icon (Kick remains a Home shortcut), so do not treat that old label mismatch as an unimplemented feature. Kick playback at 720p was reported around 1 GB RAM / 27–40% GPU / about 10% CPU on the tested system. PR #23 includes fullscreen and Home/browser acceptance refinements, but those changes have not been user-tested yet. Actual delta byte behavior still needs explicit acceptance. This is not evidence that all planned features work.
- The latest integrated candidate is **not in main and not released**. Do not describe PR #23/#26 as installed or released.

## 2. Current pull-request map
| PR | State | What it contains | Verified state / next action |
|---|---|---|---|
| #26 | OPEN, Draft, stacked on #23 | Portable ZIP → managed MSI handoff; managed-install detection; isolated MSI/profile/delta CI test | Build #750 (`52718831899`) and Build #761 (`52719223569`) PASS the migration first gates; Build #761 additionally asserts both install root and data folder on D:. Real App #166 (`52718831753`) and #183 (`52719763458`) PASS. A focused UI-test refactor was discarded; current test files match the Build #761 tested files exactly. CI-only local-source live update/apply/restart/downgrade test is implemented. Build #834 reached MSI/profile/delta and managed-UI PASS but the test harness timed out locating the updater window before attempting an update; the locator was first changed to title matching (Build #863, `52725034725`, still in progress); a second hardening commit now uses native Win32 top-level window enumeration, with Build #873 (`52725756666`) queued. Neither live update attempt has yet completed. Corrupted-package failure recovery and a production rollback control remain untested. No formal review yet. Not merged. |
| #23 | OPEN, Draft, based on main | Integrated modular component updater + browser acceptance fixes | Build #679 + Real App #112 passed; later #26 Build #692/Real App #119 validated the stacked tree. Not merged. |
| #19 | OPEN, Ready for review | Claude M6 persisted download queue: saved list, pause/resume, concurrency limit | Build run 52696221451, Real App run 52696221386, Download engine run 52696221478 all PASS on Claude's original head. ChatGPT review found cancellation cleanup and silent persistence errors; follow-up PR #27 (Draft, stacked on #19) addresses both plus a debug UI-thread assertion. Download engine #8 (`52724097607`), Build #850 (`52724097603`) and Real App #238 (`52724097615`) ALL PASS. Core/tests only, not UI-wired or merged; combined diff still needs final review. |
| #11 | OPEN | uBlock Origin Lite/WebView2 capability probe | Probe CI passed. Review findings still matter: exact upstream asset/hash, successful baseline navigation, narrow ad-block claims, GPL-3.0 notices, WebView2 runtime/Windows 10 validation. Retain as evidence; production integration is being handled by signed component path in #23, not by merging this probe blindly. |

### Superseded / merged PRs — do not redo
- Merged: #1 initial shell; #3 address/Home UX; #5 Home icon + installer location; #8 browser state/fullscreen/data-migration safety/update diagnostics; #10 UsageLedger/HLS estimator core; #12 aria2 segmented download engine; #13 Kick read-only chat transport; #14/#15 confirmed Kick Pusher subscriptions/live smoke; #16 reusable Kick chat panel; #18 real-app UI test.
- Closed without merge as superseded: #2, #4, #6, #7, #9, #17, #20, #22. Their surviving code was consolidated into later merged PRs or #23; do not reopen or reimplement without a specific regression.
- PR #17's updater engine work flowed through #20 and is now represented in #23. Claude independently reproduced and retested the key version-directory retry/rollback defects; the fixes passed on commit e946c0d in that earlier branch. The integrated updater still needs production feed and installation acceptance.

## 3. Current architecture and product-direction decision
- Current executable host is **WPF / .NET 10 + Microsoft WebView2**. It is not a Brave fork and does not reuse the complete Brave browser application.
- The user expectation is a customized, existing Chromium/Brave browser foundation. This is a material P0 product requirement, not a cosmetic preference.
- Issue #24 tracks a Brave-derived feasibility spike. Candidate stable release investigated and source-pinned: Brave browser tag `v1.101.68` → commit `0c1f04c0229aec50ac924dd84273bc1508b05f83`; matching `brave-core` tag `v1.101.68` → commit `7f787fb072e48b9d49afea29a657e411b96e5d10`; bundled Chromium `159.0.8154.113`. The browser tag's package.json explicitly selects the same brave-core tag, and both annotated tags have verified Brave build signatures. This closes source pinning for the feasibility spike, but the tag-specific Windows toolchain, license/branding review, and high-resource runner feasibility remain unresolved. No Brave source has been downloaded, built, or integrated.
- Keep WebView2 as the existing fallback during the feasibility spike. Do not begin a full Chromium build on the user's HP (8 GB RAM, limited C: space, D: HDD).

## 4. Feature-by-feature status
| Area | Implemented in repository | CI / automated evidence | User / production acceptance |
|---|---|---|---|
| Shell, AR/EN, WPF, WebView2, data folder | In main | Multiple Windows builds and app-start tests | General shell/browser tested by user on v0.1.x; migration recovery not proven end-to-end |
| Browser tabs/session, bookmarks, history, Memory Saver, fullscreen, Home shortcuts | Main via #8; #23 adds current acceptance refinements (global + per-tab Memory Saver, tab placement, Go button, fullscreen exit/restore, bookmark/history management, editable shortcuts) | #23 Build #679 and Real App #112 PASS; stacked tree later revalidated in #692/#119 | No user acceptance on #23 candidate yet; actual RAM reduction and Windows 10 behavior not measured on new candidate |
| Core updater | Velopack integration and diagnostics exist; #23 adds integrated UI/check/download/apply; #26 adds portable-vs-managed gate and one-time MSI handoff plus CI-only local source test hook | Portable + managed UI automation pass; Build #761 proves MSI install, D: install/data paths, profile preservation, managed detection and delta package integrity | The first migration gates are proven on an isolated runner. Actual installed-app delta download/apply/restart/downgrade is in CI retest after a UIA locator issue; corrupted-package recovery and production rollback UI remain open |
| Component updater | Signed manifest engine, per-component update/disable/re-enable/history/rollback, safe package handling, runtime handlers, bilingual UI in #23 | Manifest/package signing tests and live WebView2 uBOL lifecycle probe pass in PR CI | Production feed intentionally fail-closed: no pinned production public key + matching GitHub Actions private-key secret + published signed feed. Not user-testable yet |
| Ad blocking / uBOL | WebView2 capability probe (#11); runtime lifecycle test in #23; component integration path | Probe/lifecycle CI passed | Not a production signed component; probe showed only 2/5 known scripts blocked. Never promise universal Kick/in-stream/server-side ad removal |
| Kick chat | Read-only resolver/Pusher transport in main; confirmed subscriptions and reusable WPF KickChatPanel component in main | Live runner smoke passed: public chatroom 668, all three channels subscribed, 15 messages/10 sec; build passed | Panel is not yet mounted in MainWindow; no visual integrated test or user-PC test. Kick video/player integration remains absent |
| Usage monitor | UsageLedger + HLS estimator core in main | Usage tests pass; fixes from Claude PR #10 were merged | NetworkUsageTracker/UI not confirmed in main. No controlled-WebView2 measured bytes test; HLS is estimate, not actual usage |
| Downloader | aria2 1.37.0 segmented/resumable engine merged in #12; saved DownloadQueue implementation in PR #19 | Download engine tests and PR #19 Build/Real App tests all pass | Queue PR #19 is not merged or wired to UI; no end-user download UI acceptance |
| Player/VOD | Basic browser playback only | No full player acceptance evidence | Quality memory, VOD resume, precise seek, live rewind, recording, player diagnostics and related addendum features largely missing |
| Subtitles / translation | No confirmed implementation | Not tested | Not implemented; page translation was absent in v0.1.0 |
| Passwords / privacy / security manager | No confirmed user-facing implementation | Not tested | Planned, not implemented |
| Upscaling / interpolation | No confirmed implementation | Not tested | Planned, not implemented; GTX 1650 Ti benchmark required later |
| Kick Monitor reward/gift popup opening | Requirement exists in Kick addendum | No verified implementation | Must not duplicate the feature or auto-claim/click/purchase; investigate original behavior and preserve user control |

## 5. Updater and migration acceptance gates
Issue #25 remains P0. Separate the gates; passing one does not imply the next:
1. **Portable UI gate:** PASS — portable build exposes a one-time MSI action and disables the managed Core update button (PR #26 UI automation).
2. **MSI packaging/install gate:** PASS in Build #761 (also Build #750). Velopack created the x64 MSI; `msiexec` installed it with exit code 0 into an explicit D: runner path; root stub, `Update.exe`, `current\\KOMOO.exe`, and `current\\sq.version` were verified. This proves the `VELOPACK_INSTALLDIR` custom-path override on hosted D:, not an interactive folder picker.
3. **Profile preservation gate:** PASS in Build #761 (also Build #750). The existing `%APPDATA%\\KOMOO\\settings.json` kept its D: data-folder setting, and the marker SHA-256 survived both immediately after MSI install and after managed app startup. Explicit D: data-folder assertion passed; observed path: `D:\\KOMOO-Data`.
4. **Delta package gate:** PASS for the synthetic one-file test payload in Build #761: generated a 140,270-byte delta for a 68,721,617-byte full package and reconstructed the exact target package SHA-256. This is a packaging-integrity proof, not a production update-size prediction or installed-app download/apply proof.
5. **Managed install UI gate:** PASS in Build #761 (also Build #750): Core update check enabled and one-time migration action hidden for the installed app.
6. **Actual installed-app update/apply/restart/downgrade gate:** implementation now in progress using a compile-time-only local source in CI test builds. It will install v1, verify the app downloads the actual delta asset, applies it, restarts into v2, then exercise a manual downgrade to v1. Exact-head CI is pending. Corrupted-package failure recovery and a user-facing production rollback control remain separate work.
7. **Production component feed gate:** BLOCKED on maintainer-controlled public-key pinning, matching Actions secret, and signed component release.

The migration test is isolated to an ephemeral Windows runner. It must not publish a public release or install anything on the user's PC.

## 6. Other-model / cross-session work recovered
- Claude's merged work: UsageLedger/HLS estimator (#10), aria2 segmented download engine (#12), Kick transport (#13–15), KickChatPanel component (#16), real-app UI automation (#18).
- Claude's open PR #19 is a separate saved download queue, not part of main and not yet UI-wired. ChatGPT's review comment #PRR_kwDOWm1Fb88AAAABht8cPw identifies cancellation cleanup and silent persistence-failure handling to address before merge.
- Claude's AI_COLLABORATION_LOG entry claims a branch `claude/core-features` for NetworkUsageTracker/Security/Subtitles. That branch is not present in the current GitHub branch listing, and there is no PR for it. Treat it as an unverified work claim, not delivered code, until a pushed branch/commit is found.
- Claude's old `claude/release-0.2.0` branch is obsolete relative to the multi-tab integration; do not merge it. Reuse no code from it without review. Its ad-block host integration is not the current path.
- The open probe PR #11 is evidence only and should not be confused with a production component implementation.

## 7. Stale documentation corrected by this snapshot
- The old `CHECKPOINT.md` 08:45 entry says 25% and describes PR #17 as current; that is obsolete.
- The old `NEXT_STEPS.md` top section refers to PR #8/#17 as active; obsolete.
- `docs/MINDMAP.md` / `MINDMAP.mmd` / `MINDMAP.svg` and the first table in `docs/FEATURE_MATRIX.md` did not reflect merged #8/#10/#12/#13–#16/#18 or current #23/#26.
- `docs/PROJECT_OVERVIEW.md`, `ROADMAP.md`, `TECHNICAL_DECISIONS.md`, `TESTING_STRATEGY.md`, `DEPENDENCIES_AND_LICENSES.md`, `KICK_INTEGRATION_RESEARCH.md`, `USAGE_MONITOR_INTEGRATION.md`, and `CHANGELOG.md` contained stale milestone/architecture claims; they have been reconciled on this branch. `ARCHITECTURE.md`, `ARCHITECTURE.mmd`, and `ARCHITECTURE.svg` now distinguish current WebView2 implementation from the unresolved Brave target decision.
- `KNOWN_ISSUES.md` still described address bar/Home/fullscreen and other fixes as pending in old PRs; the current state is now mapped here.
- This file is the authoritative current snapshot. Historical log/register entries remain preserved and must not be rewritten.

## 8. Priority order — avoid duplicated work
1. Migration first gates are complete: Build #761 PASS includes MSI install, D: install and data paths, profile preservation, managed UI recognition and delta package integrity. Do not repeat these tests unless executable code changes.
2. Validate the new CI-only live update test: local feed, exact delta asset download, ApplyUpdatesAndRestart, v2 verification, and manual downgrade/restart to v1. After that, add a corrupted-package failure/recovery test and decide whether production needs a user-facing Core rollback control.
3. Review Claude PR #19, preserving his ownership of Downloads paths; then decide how to integrate its saved queue UI without duplicate downloader work.
4. Continue Issue #24 feasibility: exact Brave + brave-core source tags are pinned; next validate tag-specific Windows toolchain, license/branding, runner cost/capacity, then an unmodified build spike. No full fork work before the go/no-go evidence.
5. After the browser foundation decision, integrate the existing Kick chat panel and the Usage tracker/UI into the chosen host, avoiding duplicate implementations.
6. Provision production component signing only when the maintainer can safely pin/store the keys; until then keep it fail-closed.
7. Complete remaining product modules from the master prompt/addendum in priority order. Do not inflate progress by counting disconnected core classes as completed user features.

## 9. Progress reporting
Do not use a single percentage until the feature weights and acceptance criteria are reconciled with the master prompt. Report separate counts/states: in main, open PR, CI passed, user verified, blocked, and not started. A feature is not complete merely because its core class compiles.
