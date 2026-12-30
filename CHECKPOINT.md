# KOMOO — Current Checkpoint
Last reconciled: 2026-12-30 11:58 Cairo

The canonical project map is `docs/PROJECT_STATUS.md`; test evidence is `docs/TESTING_REGISTER.md`; next actions are `NEXT_STEPS.md`. This file is the short current-state pointer, not a historical log.

## Repository and public release
- Repository: `krfhednrym/KOMOO`.
- `main` includes merged PR #19 and PR #27 (persistent download queue hardening).
- Current public release: **v0.1.1**. `VERSION` on main is still `0.1.1`.
- No v0.2.0 release has been published. Do not hand the user a CI artifact or a test-only build.

## Open integration work
- **PR #23** — integrated browser acceptance + component updater candidate; Draft, base `main`, head `178a1d4244b78b2e3429fb0a22cedc4ae62af49e`.
- **PR #26** — portable-to-managed MSI handoff and real updater acceptance; Draft, stacked on #23, latest docs head `4be4f8c54934b5060f553aed000cbecca34f281f`.
- **PR #31** — combined Kick Chat window + Download Manager UI, aria2 1.37.0 runtime (SHA-256 pinned) and license notices; Draft, stacked directly on #23, head `fc5ef8703c41bb6bc9d21ee3b485ba6b91d46792`.
- PR #28 was closed because its Kick Chat implementation is included in #31. PR #29 and #30 were closed as superseded.
- PR #19/#27 are merged; do not recreate their DownloadQueue work.

## Current CI state

| Work | Run | State / evidence |
|---|---:|---|
| Live updater MSI bootstrap → v2→v3 delta → v3→v1 downgrade | Build #52727517243 | MSI/profile preservation and v2/v3 delta reconstruction PASS; initial v1→v2 plan correctly chose Full. Test failed before download because WebView2 DOM button lacked UIA InvokePattern. Fixed via TryGetCurrentPattern/Legacy/Enter fallback; Build #52730155142 queued. No live apply/restart yet. |
| Combined Kick + Download Manager | Build #52732142555 | Queued after fixing a compile error in the Kick window diagnostic log and adding local component inventory UI fixtures; previous Build #52730543011 passed core tests but failed on nonexistent WPF property. |
| Kick Chat standalone retest | Build #52729199285 | Queued after adding app-side window lifecycle diagnostics. |
| Download Engine | #52728852266 | PASS on the immediately previous PR #31 head; queue core itself did not change afterward. |
| Real App | #52728852193 | Running on a previous PR #31 head; not final acceptance. |

Important updater test design: first MSI update v1→v2 may legitimately be Full if MSI did not seed a local base package; the harness accepts Full or Delta for that one bootstrap. It then requires an actual v2→v3 Delta asset download, apply, restart, and finally verifies explicit downgrade/restart to v1. No successful live end-to-end update has been recorded yet.

## Explicit blockers / scope limits
- Production component feed remains fail-closed until the matching public key is pinned and the private PEM is configured as GitHub Actions secret `KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM`. Never commit the private key or publish unsigned manifests.
- The current browser is WPF + WebView2 (Chromium/Edge), **not a Brave fork**. Do not describe it as Brave-based. Brave source/build adoption remains an architectural work item.
- A production Core rollback control and corrupted-package recovery are not yet proven.
- CI success on GitHub Windows runners is not the same as testing on the user's Windows 10 machine.

## Release gate
1. Pass the live MSI/update/restart/downgrade test.
2. Pass exact-head Build + Real App + Download Engine on the combined PR #31 tree.
3. Merge #31 into #23's branch; rerun #26 against the final combined tree.
4. Review and merge #23/#26 into main.
5. Bump `VERSION` to **0.2.0**, add release notes, and publish one official GitHub Release with MSI + Portable ZIP + Velopack update assets.
6. Verify the published assets, hashes, and upgrade path from v0.1.1 before giving the user the official release link.

## Operating rule
Claude is optional support, not a dependency. If Claude is silent/red, continue implementation and review without waiting. While one CI job is running, continue independent work. Do not stop at a test-only artifact; stop only when the official release is built and verified, or report the exact blocker and required action.


## 2026-12-30 13:10 Cairo — PR #26 managed updater acceptance
- Successful exact integration test: GitHub Actions run 52736194282 on commit b64a86baf46b07a5b384e44072d37c040ae63915.
- The Windows runner installed the v1 MSI into an isolated D: path, preserved `%APPDATA%\KOMOO\settings.json` and the `D:\KOMOO-Data` marker, started the managed app, bootstrapped v1→v2 with the full package, then performed a real v2→v3 delta update and restart. The selected delta was 141,136 bytes versus 68,722,186 bytes full. The app then manually downgraded to v1 and restarted successfully.
- Both v2 and v3 deltas reconstructed byte-for-byte to the target full package SHA-256. The initial full-package migration is expected because a fresh MSI install has no cached v1 nupkg; the subsequent update uses the delta as required.
- Manual rollback and profile preservation PASS. Corrupted/failed package recovery remains NOT TESTED.
- A later parallel run 52736179891 failed at PowerShell parse time before live-update testing. Diagnostics in `tests/velopack-live-update.ps1` were simplified in commit cc5ab41471e92254695be445b8ccd656812c63ba; latest-head retest is queued.
- Production signed component feed remains fail-closed until the public key, Actions private-key secret, and signed feed are configured. No merge/release authorized.


## 2026-12-30 12:xx — continuation: download UI review and current integration state
- Verified current main head: 9d78bd15f6d8ac21620649964ec2895cd3e9cb27. PR #19 (DownloadQueue core) is merged; PR #27 was also merged according to PR #26's updated description. The download engine is now present on main, but the browser UI integration is still a draft PR.
- PR #31 `chatgpt/download-manager-stacked2`, head `4b54413f79cbee34177d7996fe5531a4be953d84`, adds a bilingual Download Manager window, persistent queue wiring, and pinned aria2 1.37.0 packaging. Build run 52728852199, Real App run 52728852193, and Download Engine run 52728852266 were queued at the latest check; none is claimed as passed.
- PR #26 head `f833b28814870c6e4d97ed6a2ce96ef72e392ea5`: Build 52728922572 and Real App 52728922538 queued. PR #28 head `94029d1618c096b768d707a0b5bb5b0400b5e6b6`: Build 52728464093 and Real App 52728464135 in progress. All remain draft/unmerged.
- Reviewed PR #31. Posted review comment 6558655206: require a deterministic real HTTP transfer test through the UI (pause/resume/completion and queue persistence across restart), and provide GPL-2.0-or-later corresponding source or a compliant written source offer alongside the aria2 binary. The pinned SHA-256 was independently cross-checked against package metadata; checksum matches.
- Architecture blocker remains: issue #24's Brave-derived Chromium feasibility decision is still P0. Main remains WPF + WebView2; no Brave-derived build has been produced. Do not call this a completed browser foundation.
- No merge, release, or user-PC install/test was performed. Do not ask the user to test this partial candidate.


## 2026-12-30 12:xx — Kick Chat real-app failure isolated to window opening
- PR #28 Real App run 52728464135 failed at the Kick Chat UI test after app startup, tabs, restart, and updater UI checks passed. The test found and invoked the Kick Chat toolbar button, but no Kick Chat top-level window appeared within 60 seconds; the app remained alive. This is an app/UI behavior failure, not a compile failure.
- Added diagnostics on `chatgpt/kick-chat-window-integration`: commit `6bbca6ecf59810b16211e97c7eedfd29d069a014` logs click-handler/window-construction/Show/Loaded/Closed stages; commit `f5bd25d2f981a308f98f530ef9ccae056023a4c7` adds the app diagnostic tail to the failing test output. PR review comment 6558674679 records the failure and fix attempt.
- New Build run 52729199285 is queued. The underlying failure is not yet identified or fixed; do not count Kick Chat as accepted. PR #31 remains stacked on this branch and should not be considered ready until the base integration is green.


## 2026-12-30 12:50 Cairo — ChatGPT continuation, PR #32
- PR #32 remains Draft/open/unmerged; it is based on `chatgpt/integrated-acceptance-updater`. No release has been published and no user test is requested.
- Removed the separate Kick Chat window and toolbar button from the active branch; closed the earlier PR #31 as superseded. The replacement PR is #32.
- Corrected the selected Kick reference: it is **Kick Augmenter**, not WesUtil. User wants selected capabilities integrated directly into KOMOO, not a copied extension or a second chat UI. See `docs/KICK_EXTENSION_INTEGRATION.md`.
- Initial PR #32 snapshot: added `KickPlaybackMemory.cs` for per-channel volume and per-VOD position/rate. This early snapshot predates the later quality-memory and Daily Reward monitor commits documented below; it is historical, not the current feature state. The current source of truth is `docs/PROJECT_STATUS.md`.
- Connected the Download Manager toolbar/window and retained the aria2 1.37.0 pinned runtime/package work from the stacked branch.
- First exact-head CI at 850dc9588623dcfe20f08cd7b38365895dbb5f7b: Download engine tests PASS (52730547588); Build and Real app failed only at a brittle aria2 version assertion after the binary printed the expected version. Fixed the assertion in b97185a765eb6a6a6a1c43fc71c17d3cc25c3880.
- Latest code head before docs-only updates: d0aadee8770ba8b5d84354c77d99c0016a26fa9c. Build run 52735039276 and associated exact-head checks were queued/in progress at last check; no green result claimed.
- Next: resolve exact-head CI findings, finish PR #26 managed-update migration/rollback acceptance, complete controlled local HTTP usage validation and live Kick validation, then finish integrated updater/security review. Weekly/event/Drops detection remains open. User testing stays deferred until the stable original app and update path are proven.


## 2026-12-30 — active-tab Kick Monitor safety refinement (PR #32)
- Updated `MainWindow` so the reward monitor is enabled only for the selected Kick tab. Switching tabs disables popup monitoring in background tabs; selecting the Kick tab again re-applies the saved user preference.
- The toolbar toggle now updates all open tabs through one helper rather than only the currently active WebView. This prevents a previously enabled background Kick tab from continuing to surface reward dialogs.
- Added a static acceptance guard to `tests/app-test.ps1` requiring the active-tab gate. Exact-head CI has been triggered by the code/test commits; no pass is claimed yet.
- No merge, release, or user test requested. Continue with exact-head CI review and the next Kick Augmenter capability batch.


## 2026-12-30 — Kick playback and downloader UX refinements (PR #32)
- Added a user-visible 10-second Undo action after automatic VOD resume; it restores the exact pre-resume playhead position.
- Changed the daily reward marker from tab-local sessionStorage to Kick-profile localStorage, enforcing one open per UTC day across tabs and browser restarts.
- Added per-download progress bars and segmented connection counts to Download Manager rows.
- Added static acceptance checks for VOD resume Undo, shared daily reward marker, active-tab gating, and downloader progress UI. Exact-head CI pending; no live Kick test or user-PC acceptance claimed.

## 2026-12-30 — aria2 corresponding-source packaging (PR #32)
- Added official upstream aria2 1.37.0 source archive download to both Windows packaging workflows, with SHA-256 verification (`8e7021c6...a21f0e8`). The source archive is copied into `publish/tools/aria2-1.37.0-source.tar.gz` alongside `aria2c.exe`, COPYING and NOTICE.
- Updated the third-party notice with the official source URL and archive hash; added a real-app test that checks source archive presence and checksum.
- Rationale: the bundled aria2 executable is a separate GPL-2.0-or-later process. Include corresponding source rather than only a license text. Final transitive-library/source compliance review remains before public release.
- Exact-head CI pending; no merge/release/user test.


## 2026-12-30 — remove obsolete Kick Chat code, not just its toolbar (PR #32)
- Deleted the unused `KickChatPanel`, Pusher chat service, chatroom resolver, chat message/parser models, live Pusher probe project/workflow, and vendored PusherClient notices.
- Removed the `PusherClient` NuGet dependency from `Komoo.Core` and removed its resolver/parser tests. This eliminates the unused transport dependency rather than merely hiding its UI.
- Reconciled per-channel quality memory after reviewing the latest branch commits: a first-party candidate now stores trusted per-channel menu selections under a KOMOO-namespaced WebView2-profile key and uses Kick's `sessionStorage.stream_quality` contract. Added Node behavior tests for channel isolation, switching back, Auto, and synthetic-click rejection. It does not use Kick cookies, private APIs, or a player-store prototype hook. Live Kick validation remains outstanding. Restored a concise MIT attribution notice (`docs/KICK_QUALITY_LICENSE_NOTICE.md`) for the adapted storage-layer technique; KOMOO does not include the reference extension's UI or broader player-store hook.
- Exact-head CI is required to confirm the dependency removal and remaining app build. No merge/release/user test.


## 2026-12-30 — Download Manager error visibility
- Download Manager rows now show actionable reasons for failed aria2 transfers (existing file, wrong partial source, disk full, cannot resume, missing engine, etc.) instead of a generic Failed label.
- The real-app static acceptance guard now requires the progress bar, segmented connection count, and key failure reasons.
- Exact-head Build / Real App / Download engine validation is pending; no user test requested.


## 2026-12-30 — Network Usage Monitor integration (PR #32)
- Added `NetworkUsageTracker` in Core: per-tab CDP request IDs, host-only storage, cache/service-worker exclusion, bounded pending-request map, failed-request cleanup, and per-tab cleanup.
- Added `WebView2UsageAdapter` attaching Network.requestWillBeSent / responseReceived / requestServedFromCache / loadingFinished / loadingFailed before navigation; it records `encodedDataLength` and throttles writes to at most once every five seconds during sustained traffic, plus shutdown save.
- Added bilingual Usage Monitor UI with session/today/7-day/30-day/lifetime totals, top hosts, and user-confirmed clear-history action.
- Added Core tests and real-app UI automation. Exact-head Windows Build, Usage tests, and Real App checks pending; controlled local HTTP byte-count acceptance still remains.


## 2026-12-30 — KOMOO Kick Tools extension integration
- Added a reproducible builder for uKick 4.0.0.0 pinned at `1f8549494986ee0d1f548dda85ad6c0e45c004cb` (Apache-2.0). The package is trimmed to HTTPS Kick-only access and removes background/native-messaging/alarms/remote-list/options/popup surfaces; it retains in-page chat filtering/quick-block, layout, danmaku, active users, volume/theme and screenshot modules.
- KOMOO disables uKick TV redirect and auto-quality to avoid conflicting with first-party Kick playback memory, and increases the DOM observer debounce to 100ms. The upstream tree is ~483 KiB; expected trimmed package is ~0.37 MiB and the builder logs exact bytes.
- Added persisted `KickEnhancerEnabled` preference, WebView2 extension runtime handler, `K+` toolbar toggle, and stored extension path state so disable/re-enable survives restarts without removing the installed extension.
- Added package/manifest/module checks and real-app enable/disable UI assertions. Extended the WebView2 extension probe to install a test copy on loopback and verify content-script module injection, disable, and re-enable.
- Code-equivalent Windows CI passed on branch commit `10031372` (PR #32 code head `9365bf2` plus a test-only comment): Build `52744739177` PASS, Real App `52744739184` PASS. The loopback WebView2 probe verified content-script/module injection, disable, and re-enable; package size was 391,987 bytes. Download Engine run `52740423032` remains PASS on earlier head `7d99189`, with no download-core changes since. Live Kick page/account validation remains outstanding.
