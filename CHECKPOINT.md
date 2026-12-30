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
