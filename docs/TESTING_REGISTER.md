# Testing & Feedback Register

This file is the project's durable source of truth for test evidence and feedback across releases, branches, and AI reviewers. It prevents later work from repeating tests, overlooking known defects, or treating an untested feature as complete.

## Mandatory rules

1. **Record every meaningful test result** for every build/version, whether performed by the user, Claude, ChatGPT, another AI/model, or CI. Record both successes and failures.
2. Identify the exact subject whenever possible: release/version, branch, commit SHA, build/package, platform, and test environment. Never silently transfer a result from one build or commit to another.
3. For each test, record who/what tested it; exact build/version and commit SHA when available; environment and conditions; feature and scenario; observed result and evidence/source; status (**PASS**, **FAIL**, **PARTIAL**, or **NOT TESTED**); defects, severity/impact, and follow-up action.
4. Keep **implemented**, **built**, **automatically tested**, and **manually verified by the user** as separate states. Code existing or CI passing does not prove real-world behavior on the user's device.
5. When any AI/model reviews a build or test report, preserve its actionable findings here before the next implementation stage. Include reviewer identity if known; summarize evidence and findings rather than relying on chat history.
6. Before implementing or declaring a feature complete, all contributors and AI sessions must check this register and `KNOWN_ISSUES.md`. Do not repeat a test already recorded unless a new build, changed condition, regression, or explicit recheck justifies it.
7. When a defect is fixed, do not erase the original failure. Append a retest entry linked to the fix commit/build, and mark the earlier item resolved only when the retest passes.
8. Append entries; preserve history. Do not invent measurements, fill unknown fields by assumption, or mark untested behavior as passed.
9. Keep sensitive personal data, credentials, tokens, and private logs out of this file. Redact them from evidence.

## Entry template

### YYYY-MM-DD — <version/build/commit> — <feature or test>
- Tester / reviewer:
- Environment / conditions:
- Scenario:
- Result: PASS / FAIL / PARTIAL / NOT TESTED
- Evidence / source:
- Findings / defects:
- Follow-up / status:

## Non-blocking work rule (mandatory)

10. A pending test must never become a reason to stop project progress. While CI, automated tests, AI/model review, or the user's hands-on test is running or awaiting a result, continue the next independent task in the approved plan.
11. Keep pending work isolated: do not overwrite or assume success for an unverified change. Use a separate branch/PR or another independent task when needed. If the next task depends on the pending result, choose a different independent task instead of waiting idle.
12. When a result arrives—from the user, CI, ChatGPT, Claude, or another AI/model—review and record it promptly, fix or incorporate feedback, and update the plan. A pending user test is not a reason to pause unrelated development.
13. Never claim a pending feature passed. Record the exact commit/build and keep implemented, built, CI-tested, and user-verified states distinct.


### 2026-12-30 — PR #7 data-folder migration recovery — CI retest
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest; .NET 10; PR head `c1ae4dbf34cd08be2a4d3fd923e32bb52d099ce8`.
- Scenario: core tests, including persisted pending move retry, post-promotion restart recovery, and mismatched destination preservation.
- Result: PASS (run 52643146433 and pull-request run 52643153276 succeeded).
- Evidence / source: GitHub Actions Build run #35 / corresponding PR check.
- Findings / defects: The preceding head `4e24b1bb4f13481b79003fc0d95fa2ffc78161e5` failed because the test expected a pending move to be persisted without first calling `SettingsStore.Save`; the production UI already saves the user's pending request before restart.
- Follow-up / status: Corrected the test to persist the request before calling `Resolve`. The original failure is retained here; PR #7 still requires final review/mergeability review. No user-PC test.

### 2026-12-30 — PR #6 fullscreen — follow-up fix validation
- Tester / reviewer: GitHub Actions Windows runner; ChatGPT code review.
- Environment / conditions: Windows-latest; PR head `c056caffb20bc65e7230ba4fcc8e16ab3bed0180`.
- Scenario: Build, tests, and app startup smoke test after changing immersive bounds and differentiating toolbar icons.
- Result: PENDING.
- Evidence / source: GitHub Actions run 52643423890 in progress.
- Findings / defects: Original PR head `5f49ed73fecbe39e116eb18c4e5865cfdf1ec16d` passed run 52642104060. Code review found identical icons and a risk that borderless maximized WPF still respects the work area, leaving taskbar visible; follow-up now uses primary-screen bounds in immersive mode and saves/restores window bounds.
- Follow-up / status: Await CI; actual taskbar/video behavior remains unverified on the user's PC.

### 2026-12-30 — PR #8 M3 browser-state and memory-saver foundation
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest; PR head `f04719306b99b922e2bdce58a661cfe2885ceba0`.
- Scenario: Browser state persistence/validation, corrupt-file backup, active-tab bounds, and memory-saver exclusion rules.
- Result: PENDING.
- Evidence / source: GitHub Actions runs 52643290035, 52643314058 and earlier commit checks are in progress.
- Findings / defects: Not yet known.
- Follow-up / status: Await CI; visible tab UI, runtime media detection, and actual suspension are not implemented in this PR. Not tested on user's PC.

### 2026-12-30 — PR #9 updater diagnostics
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest; PR head `cd019f7bd1ee02cbd3e4ac69820052ad425c6b86`.
- Scenario: Build and tests for Velopack update-plan and download diagnostics.
- Result: PENDING.
- Evidence / source: GitHub Actions runs 52643384097 and 52643398603 in progress.
- Findings / defects: Not yet known.
- Follow-up / status: Await CI. Runtime delta/fallback behavior still requires a later installed-release update test; diagnostics do not force delta use. Not tested on user's PC.


### 2026-12-30 — PR #8 initial M3 core head — CI result
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest; head `f04719306b99b922e2bdce58a661cfe2885ceba0`.
- Scenario: Core test suite, Windows app publish, package listing, and startup smoke test.
- Result: PASS (runs 52643290035 and 52643314058).
- Evidence / source: GitHub Actions Build run #41 and PR check.
- Findings / defects: The follow-up head `9e04cda1c54027f8b58080c0e8c95f47113a0ca1` adds session lifecycle, history, and bookmark manager behavior and remains separately pending; this earlier pass does not validate those later changes.
- Follow-up / status: Await latest head CI before merge. Not tested on user's PC.

### 2026-12-30 — PR #9 updater diagnostics — CI result
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest; head `cd019f7bd1ee02cbd3e4ac69820052ad425c6b86`.
- Scenario: Core tests, Windows app publish, package listing, and startup smoke test.
- Result: PASS (push run 52643384097 and pull-request run 52643398603).
- Evidence / source: GitHub Actions Build workflow.
- Findings / defects: CI validates compilation and smoke startup only; it does not execute an installed update or prove delta selection/fallback behavior.
- Follow-up / status: Keep PR #9 open for review; validate updater behavior in a later integrated installed release using both KOMOO and Velopack logs. Not tested on user's PC.

### 2026-12-30 02:35 — integration of PRs #7 #8 #6 #9 — branch claude/integration-check @ 55b596a
- Tester / reviewer: GitHub Actions Windows runner; Claude (merge).
- Scenario: merged tree: core tests, publish, startup smoke test. Result: PASS (run 52646463607).
- Findings: no merge conflicts among these four. Does not test fullscreen, data move in the UI, or updating. Review findings are in AI_COLLABORATION_LOG.md and remain open. Not tested on user's PC.

### 2026-12-30 02:35 — PR #10 M5 data-usage core @ f40d734
- Result: PASS in CI (runs 52646566755, 52646572380); 14 new tests also pass on Linux.
- Not tested: not wired to the app, so no real traffic measured.

### 2026-12-30 02:50 — claude/adblock-probe @ 64aa1fb — uBOL 2026.1228.1533 in WebView2 158
- Tester: GitHub Actions Windows runner (run 52648699523).
- Result: PARTIAL. Extension loads and is enabled; Taboola and Criteo scripts blocked (2 of 5); normal script loads. Google adsbygoogle/show_ads and Amazon apstag still "load" (possibly uBOL stub replacements: not verified).
- Earlier FAIL (run 52647621215): single-URL probe used adsbygoogle.js; the probe could not tell a stub from the real script.
- Not tested: YouTube video ads, the app itself, user's PC.


### 2026-12-30 — ChatGPT review fixes — PR #6/#7/#8 latest heads
- Tester / reviewer: ChatGPT code review; GitHub Actions Windows runner.
- Environment / conditions: PR #6 commit 843d6e25b83130b0c13b6be61954621f99a7d5c1 (run 52651161750); PR #7 commit fdc660b754266113712ef95186766fb344ce1e3a (run 52651132532); PR #8 commit 05970979db73b0f51e84f1d2c8f3eb8f35519fc0.
- Scenario: preserve user-selected fullscreen modes and reveal toolbar at screen edge; stop repeating failed data-folder moves and permit canceling queued moves; preserve browser state when reads fail.
- Result: PARTIAL. PR #7 core test step passed; publish/smoke pending. PR #8 core test and publish/package steps passed; smoke pending. PR #6 core test step was still running at the last check. Do not treat any PR as fully CI-passed yet.
- Evidence / source: GitHub Actions runs 52651132532, 52651062758, and 52651161750.
- Findings / defects: no user-PC validation. Fullscreen cursor reveal and actual video fullscreen behavior still require later manual verification; data-move cancellation and browser-state IO recovery are covered by automated tests where noted.
- Follow-up / status: await complete workflow conclusions, inspect failures, then integrate only after review. No release or user test yet.


### 2026-12-30 — Follow-up CI for ChatGPT review-fix batch
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: PR #6 latest head e17cd172cbb2ccdaffb7100b54200a9fb89a30b7; PR #7 head fdc660b754266113712ef95186766fb344ce1e3a; PR #8 head 63ef3e8991fe69356c8406eecb1848c1f47bab71.
- Scenario: fullscreen mode/reveal and move-cancel UI build; data-folder permanent-failure handling/cancel API; browser-state read-failure handling and tab-strip control.
- Result: PASS for PR #7 run 52651126348 (core tests, publish, package listing, startup smoke); PASS for PR #8 run 52651328320 (same steps). PARTIAL for PR #6 at last check: core test and publish/package steps passed in runs 52651401018 and 52651407143; startup smoke was still in progress.
- Evidence / source: GitHub Actions run/job records for the listed IDs.
- Findings / defects: none reported by these completed workflows. No user-PC testing; Kick fullscreen/top-edge reveal and actual multi-tab interaction remain unverified.
- Follow-up / status: await final PR #6 workflow conclusion; wire BrowserTabStrip into MainWindow; do not publish until the integrated batch is complete.


### 2026-12-30 — Integrated PR #8 — browser/fullscreen/migration/update batch
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: integrated head 5f9e0e9ee16ee5c464bace9e2b1c2d796ddc921f; run 52652064092.
- Scenario: combined migration, browser-state, multi-tab MainWindow, fullscreen chrome, bookmark UI, and updater diagnostics build/test/smoke.
- Result: NOT TESTED / PENDING at record time; workflow had started but test/build/smoke steps had not completed.
- Evidence / source: GitHub Actions run 52652064092.
- Findings / defects: this combined head supersedes the earlier individual PR heads; their previous passing CI results do not validate this combined code.
- Follow-up / status: await the integrated workflow, fix any failures, and only then close superseded PRs #6, #7, and #9. No user-PC validation or release.


### 2026-12-30 — Integrated PR #8 — FINAL CI PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: integrated head 44b4e1e4560f8e1d8e1a89006d41080237852ed2; run 52652222422.
- Scenario: combined migration, browser-state, multi-tab MainWindow, fullscreen chrome, bookmark UI, and updater diagnostics build/test/smoke.
- Result: PASS. Core tests, Windows self-contained publish, package listing, app startup smoke test, and artifact uploads all passed.
- Evidence / source: GitHub Actions run 52652222422.
- Findings / defects: no CI failures reported. Actual multi-tab behavior, fullscreen interactions, and updater delta selection have not been tested on the user's PC.
- Follow-up / status: request Claude final review; keep PR #8 open until review. It supersedes PRs #6/#7/#9. No release or user-PC validation yet.


### 2026-12-30 — PR #8 native Memory Saver/history integration — PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: integrated head 3b9912dd8516b392af98394b3d5b6063335980ab; run 52654567786.
- Scenario: compile/test/publish/smoke for native TrySuspendAsync, searchable history, threshold menu, and tab activity tracking.
- Result: PENDING at record time; workflow queued/in progress.
- Evidence / source: GitHub Actions run 52654567786.
- Findings / defects: no final result yet; previous integrated head 44b4e1e4560f8e1d8e1a89006d41080237852ed2 passed complete CI, but does not include this latest memory saver/history integration.
- Follow-up / status: wait for CI, then final review; no user-PC test or release.


### 2026-12-30 — PR #8 Memory Saver integration — compile failure and fix
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: head 3b9912dd8516b392af98394b3d5b6063335980ab; run 52654567786.
- Scenario: core tests and WPF app publish after native TrySuspendAsync integration.
- Result: core tests PASS; app publish FAIL (CS0103: activity snapshot variable was not in scope in SuspendTabAsync). Smoke/package steps skipped.
- Evidence / source: GitHub Actions job 162947765005 logs.
- Findings / defects: SuspendTabAsync referenced the activity snapshot without receiving it as a parameter.
- Follow-up / status: fixed in head e540903faba9c5c8bbf318964cb07ddac13260fe by passing TabRuntimeActivity; rerun 52654716973 is queued. Await full publish/smoke result.


### 2026-12-30 — PR #8 native Memory Saver integration — FINAL CI PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: integrated head e540903faba9c5c8bbf318964cb07ddac13260fe; run 52654716973.
- Scenario: combined migration, browser state, multi-tab MainWindow, history search, native TrySuspendAsync Memory Saver, fullscreen chrome, bookmarks, and updater diagnostics build/test/smoke.
- Result: PASS. All core tests, Windows self-contained publish, package listing, app startup smoke test, and artifact uploads passed.
- Evidence / source: GitHub Actions run 52654716973.
- Findings / defects: earlier run 52654567786 had a compile failure from a missing activity parameter; fixed in e540903 and the full rerun passed.
- Follow-up / status: PR #8 is clean/mergeable and supersedes PRs #6/#7/#9. Await Claude final review before merge. No user-PC validation or release.


### 2026-12-30 — PR #8 merged — final Windows CI PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Integrated source head: 82d869d23d94d254378e34ae7e03ca1d49a0fbca; merge commit: 299de8c3267288a10a00468c85a9568c6c74c22e.
- Workflow run: 52655195349.
- Result: PASS. Core tests, Windows self-contained win-x64 publish, package listing, app startup smoke test, and artifact uploads all succeeded. Release job was skipped.
- Findings: final branch included duplicate-ID normalization and Memory Saver suspend-race hardening. Earlier intermediate CI run 52654567786 failed publish, corrected and superseded by green runs.
- Follow-up: PR #8 merged. PRs #6/#7/#9 closed as superseded. No user-PC testing and no distributable release produced by this workflow.


### 2026-12-30 — PR #8 integrated batch — FINAL PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: PR #8 final head 82d869d23d94d254378e34ae7e03ca1d49a0fbca; run 52655195349; merge commit 299de8c3267288a10a00468c85a9568c6c74c22e.
- Scenario: tests, self-contained Windows publish, package listing, startup smoke test, and artifact upload for the integrated M3/fullscreen/migration/updater batch.
- Result: PASS. All steps succeeded.
- Evidence / source: GitHub Actions run 52655195349.
- Findings / defects: no CI failures on final head. Earlier intermediate compile issue was fixed before this run.
- Follow-up / status: PR #8 merged. Main push build run 52655458758 is in progress. No user-PC validation or release yet.


### 2026-12-30 — PR #13 M4 Kick chat core prototype — PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: PR #13 head 7832359bfa5f94c13547a141b161403be5fe5633; run 52656781890.
- Scenario: restore dependencies, run core tests including Kick resolver/emote mapping, self-contained win-x64 publish, package listing, startup smoke test, and artifacts.
- Result: PENDING at record time; workflow in progress.
- Evidence / source: GitHub Actions run 52656781890.
- Findings / defects: no final result yet; incremental KickLib publish footprint not measured until publish/package-list step completes.
- Follow-up / status: await CI; review transitive dependencies and output-size delta before merge. No live Kick connection or user-PC test.


### 2026-12-30 — PR #13 direct PusherClient prototype — PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: PR #13 head 016dfbc54ee59cb6b9dbd3ba68e62349d3144107; run 52657635135.
- Scenario: restore PusherClient 2.2.1, run Core tests for Kick resolver/JSON message mapping/emote parser, publish win-x64, inspect package list/artifact size, startup smoke, artifacts.
- Result: PENDING at record time; workflow queued.
- Evidence / source: GitHub Actions run 52657635135.
- Findings / defects: previous full KickLib prototype passed CI but added 3,706,354 bytes and brought Puppeteer dependencies; rejected. New direct PusherClient footprint not yet measured.
- Follow-up / status: await CI and compare artifact size against 65,663,517-byte baseline. No live Kick connection or user-PC test.


### 2026-12-30 — PR #13 direct PusherClient prototype — FINAL PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: PR #13 head 016dfbc54ee59cb6b9dbd3ba68e62349d3144107; run 52657635135; merge commit 252c1a3f248f962076cb0630d0b3a60eb7f72ddd.
- Scenario: Kick chatroom resolver tests (v2/v1/manual fallback, slug validation, blocked endpoint), JSON message/deletion mapping, emote segmentation, Core tests, self-contained win-x64 publish, package listing, startup smoke, artifact uploads.
- Result: PASS. All CI steps succeeded.
- Evidence / source: GitHub Actions run 52657635135.
- Findings / defects: direct PusherClient artifact is 66,049,206 bytes vs 65,663,517 baseline (+385,689 bytes / ~0.59%). Full KickLib was rejected due Puppeteer dependencies and +3,706,354 bytes.
- Follow-up / status: merged; no live Kick connection test or user-PC validation. PusherClient 2.2.1 TLS/reconnect and chat UI remain pre-release work.


### 2026-12-30 — main after M4 merge — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: main merge commit 252c1a3f248f962076cb0630d0b3a60eb7f72ddd; push run 52657987678.
- Scenario: full main Build workflow after merging M4 Kick core; core tests, self-contained publish, package listing, startup smoke, and artifact uploads.
- Result: PASS. All build/test/publish/smoke/artifact steps succeeded; release job skipped because VERSION did not change.
- Evidence / source: GitHub Actions run 52657987678.
- Findings / defects: no CI failures. No release and no user-PC testing.


### 2026-12-30 — live Kick Pusher integration smoke — FINAL PASS
- Tester / reviewer: GitHub Actions Windows runner (windows-latest).
- Environment / conditions: PR #15 head 41dd77c58bf629c0dc1b1146fd3f9206b6903318; workflow run 52658840693; public Kick chatroom ID 668 (xQc channel).
- Scenario: connect via PusherClient 2.2.1, confirm all three public channel subscriptions, observe incoming chat for 10 seconds without logging message content, then disconnect.
- Result: PASS. Pusher connected; all three channels subscribed; 15 chat messages observed; clean disconnect.
- Evidence / source: GitHub Actions run 52658840693 logs.
- Findings / defects: no live transport/TLS failure on the GitHub Windows runner. This is not a Windows 10 user-PC test.
- Follow-up / status: PR #15 merged (6c196c94dffe88db478845227d5b679d64700f7b). Main Build run 52658840618 passed. MainWindow integration and user-PC validation remain pending.


### 2026-12-30 — PR #16 Kick chat panel build — FINAL PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: PR #16 head c405df001dff92b146ee0ba0a2e9cf9c7c873df0; run 52660294392; merge commit a131ac2d48dc84e48d6e80cf7475b737c0769899.
- Scenario: Core test suite, compile/publish WPF app with new KickChatPanel, package listing, startup smoke test, artifact upload.
- Result: PASS. All workflow steps succeeded.
- Evidence / source: GitHub Actions run 52660294392.
- Findings / defects: published artifact 66,058,765 bytes vs 66,049,206 transport-only build (+9,559 bytes). The panel itself was compiled but not instantiated in MainWindow, so visual behavior is not yet tested.
- Follow-up / status: merged; Claude owns MainWindow integration. No user-PC test requested.


### 2026-12-30 — main after KickChatPanel merge — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: PR #16 merge commit a131ac2d48dc84e48d6e80cf7475b737c0769899; push run 52660585034.
- Scenario: full main Build workflow after merging KickChatPanel; Core tests, self-contained win-x64 publish, package listing, startup smoke, and artifact uploads.
- Result: PASS. All workflow steps succeeded.
- Evidence / source: GitHub Actions run 52660585034.
- Findings / defects: no CI failures. The panel is compiled but not instantiated in MainWindow yet.
- Follow-up / status: MainWindow integration remains with Claude; no user-PC test requested.


### 2026-12-30 — Real app test on Windows CI — FAIL (test-tool defect), then PASS
- Tester: Claude via GitHub Actions windows-latest, WebView2 runtime 158. App code = main cfb14ce (unmodified).
- FAIL runs 52689672399, 52690367912, 52691103947: the test could not see pages; the WebView2 remote-debugging switch never reached the browser (env var and HKCU policy). A control variant failed identically. UI Automation dump showed "KOMOO Home - Web content", so the app was fine. Suspicion that a Collapsed WebView2 never initializes: NOT reproduced.
- PASS run 52691900507 (and on merged main 8a87cb8, run 52692789255): home page shown; second tab opens (renderers 1→2); closing it returns to 1 renderer; app closes; page loads after restart.
- Not covered: navigation to real sites, fullscreen, memory saver, user's Windows 10 PC.

### 2026-12-30 — Usage ledger and downloader after review fixes — PASS
- PR #10 head bcb733c: Build PASS; usage tests PASS (including wrong-shape file, clear, empty id, unwritable target).
- PR #12 head d03bde1: Build and Download engine tests PASS; real aria2 1.37.0 downloads (address binding, same-file concurrency, repeated kill then resume hash match, missing engine).
- Merged into main: 8235450, ff648d7; main CI PASS. Neither is wired into the UI. Not re-reviewed by ChatGPT after the fixes.
- Deferred: GPL notice + binary SHA-256 for aria2 (at packaging time).

### 2026-12-30 08:37 — Component updater (PR #17) review by Claude — FAIL (2 reproduced cases)
- Environment: Linux, .NET 10, ComponentUpdateManager + ComponentRuntimeRegistry from 4c4d5db/7c89173, in-memory signed feed. Not Windows, not the app UI.
- FAIL: update after rollback; retry after a failed activation (both: "Component version directory already exists").
- Found by reading only: publish tag rejected ('components' vs ^v); restore path may leave the UI thread. Details in AI_COLLABORATION_LOG.md.

### 2026-12-30 08:47 — Component updater retest at e946c0d (Claude) — PASS (the 2 reproduced cases)
- Same harness as the FAIL above (Linux, .NET 10, engine only). Update after rollback: PASS. Retry after failed activation: PASS.
- Not covered: Windows, app UI, real signed feed. PR #17 Windows CI for the newest heads still running at this time.


### 2026-12-30 — PR #31 Download Manager integration — PENDING / REVIEW COMMENT
- Tester / reviewer: ChatGPT code review; GitHub Actions Windows runners queued at check time.
- Environment / conditions: branch `chatgpt/download-manager-stacked2`, exact head `4b54413f79cbee34177d7996fe5531a4be953d84`; Build run 52728852199, Real App run 52728852193, Download Engine run 52728852266.
- Scenario intended: package pinned aria2 1.37.0, expose persistent queue through a bilingual WPF Download Manager, validate toolbar/UI automation and engine startup.
- Result: PENDING. All three exact-head workflows were queued; no pass is claimed.
- Findings: UI automation currently proves window/controls and rejection of unsupported FTP URLs, but not a valid end-to-end HTTP transfer, pause/resume, or queue persistence across app restart. GPL-2.0-or-later source compliance is not yet evidenced by the included license/notice alone.
- Follow-up: review comment 6558655206 requests deterministic local HTTP end-to-end coverage and corresponding-source/written-offer compliance. Do not merge or package for users until resolved and exact-head CI passes.


### 2026-12-30 — PR #28 Kick Chat real-app UI — FAIL; diagnostic follow-up queued
- Tester: GitHub Actions Windows Real App runner.
- Environment: PR #28 merge commit `a2313acb707c57e1222a6319a6129ec9c7b236fb`; run 52728464135.
- Result: FAIL at the Kick Chat window-opening step. Earlier checks passed: home page, tab open/close, app restart, updater UI. The app stayed alive, the Kick Chat button was found and invoked, but no Kick Chat top-level window appeared within 60 seconds; only the main KOMOO window remained.
- Follow-up: added stage-by-stage diagnostic logging to MainWindow.cs (commit `6bbca6ecf59810b16211e97c7eedfd29d069a014`) and diagnostic log-tail output to tests/app-test.ps1 (commit `f5bd25d2f981a308f98f530ef9ccae056023a4c7`). Build run 52729199285 queued. Underlying defect not yet diagnosed/fixed. PR review comment 6558674679.


### 2026-12-30 — PR #34 PasswordVault hardening — latest retest pending
- Tester / reviewer: ChatGPT security review; GitHub Actions Windows runners.
- Environment / conditions: PR #34 branch `claude/core-features`; hardening commit `6993a2018754365b97f2a09eb28ea2719fab3522` (superseded by test-only commit `b61749a1a13043632a9fb1e06e2d493243bbb693`).
- Scenario: reject oversized vaults before read/decryption; clear temporary secret/cipher buffers; dispose derived key after failed initial create; clean temporary writes; add oversized-file regression.
- Result: PENDING on the new exact head. Earlier head `1ea1439054c639b477f2a09eb28ea27102cd1729` passed Build run 52830215231, Feature core tests run 52830215244, and Real app test run 52830215334.
- Findings / defects: previous failed-save test could invoke Add twice; fixed at `1ea1439054c639b477f2a09eb28ea27102cd1729`. Further review found unbounded file reads and missing cleanup of temporary sensitive buffers; hardened in `6993a2018754365b97f2a09eb28ea2719fab3522` (see exact commit from PR history) and added oversized test in `b61749a1a13043632a9fb1e06e2d493243bbb693`.
- Follow-up / status: await exact-head CI; no UI integration, merge, release, or user-device validation.


### 2026-12-30 — PR #34 PasswordVault oversized-file regression — exact-head core test retest
- Tester: GitHub Actions Windows runner.
- Environment / conditions: exact head `b61749a1a13043632a9fb1e06e2d493243bbb693`; Feature core tests run 52833480737.
- Scenario: run the full feature-core suite including the new >16 MiB vault rejection test, existing encryption/wrong-password/tamper/origin checks, failed-save consistency, and SRT/VTT parsing.
- Result: PASS (run 52833480737).
- Findings / defects: no failures in the feature-core test job. This does not yet validate Windows app publish/startup or the final PR checks.
- Follow-up / status: Build run 52833480768 and Real app run 52833480764 were still in progress at the time of this entry; keep PR #34 unmerged until they complete and review the final head.


### 2026-12-30 — PR #34 app-test UI Automation transient failure — fix queued
- Tester: GitHub Actions Windows Real App runner; ChatGPT review.
- Environment / conditions: PR #34 merge test at head `b61749a1a13043632a9fb1e06e2d493243bbb693`; Real App run 52833480764.
- Scenario: app startup, first tab, add/close tab UI automation.
- Result: FAIL after the first-tab and one-tab checks passed; AutomationElement.FindAll threw COMException "Unrecognized error" during subsequent UI tree query.
- Findings / defects: this is a transient UI Automation provider error while WebView2 controls are attaching/detaching; the app remained alive. It is not a vault-feature test failure.
- Follow-up / status: added bounded four-attempt COMException retry to tests/app-test.ps1 in commit `9720d4c6e5119a0757b0f15fbf34b01ec90da6e3`. Await fresh exact-head Build/Real App CI; do not mark resolved until the rerun passes.


### 2026-12-30 — PR #34 PasswordVault hardening and UI Automation retry — CI retest
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest; .NET 10; code commit `9720d4c6e5119a0757b0f15fbf34b01ec90da6e3` on `claude/core-features`.
- Scenario: Windows app build/publish and real application smoke/automation test after adding bounded retry for transient WebView2 UI Automation COMException.
- Result: PASS — Build run `52833751166`; Real App run `52833751151`.
- Evidence / source: GitHub Actions exact-head runs for `9720d4c6e5119a0757b0f15fbf34b01ec90da6e3`.
- Findings / defects: The earlier Real App failure on `b61749a1a13043632a9fb1e06e2d493243bbb693` was a transient UI Automation provider COMException after the first two UI assertions, not a PasswordVault test failure. The retry fix passed the fresh Real App run. Feature core tests and Build had already passed on `b61749...`; do not transfer that feature-test result to later code changes without rerunning.
- Follow-up / status: PR #34 current head `06ca099b54dcd5221b04e0e65e4bf035c2110fe8` includes documentation commits after the tested code commit; the code under test is unchanged by those docs-only commits. PR #34 remains open and requires conflict/review reconciliation plus UI integration and security review. No merge, release, or user-PC acceptance is claimed.


### 2026-12-30 — PR #34 malformed authenticated vault payload validation — CI retest
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest; .NET 10; security implementation commit `921827c38d4ef28750fc8cc7f14a7920f2b68e50`, regression-test correction commit `21a853ad46530ebccceae2269cd051bc750c465c`.
- Scenario: Unlocking authenticated vault files containing a null credential entry or a non-canonical/look-alike origin; verify the vault fails closed. Also rebuild and run the real app after the origin-validation changes.
- Result: PASS — Feature core tests run `52836647713` and Build run `52836647685` passed on `21a853ad46530ebccceae2269cd051bc750c465c`; Real App run `52836617714` and Build run `52836617701` passed on the implementation commit `921827c38d4ef28750fc8cc7f14a7920f2b68e50`.
- Evidence / source: GitHub Actions exact-commit runs.
- Findings / defects: The first regression-test commit `87deb01aab59fd262ec60bf525620fabeb577bbe` failed to compile because the test JSON string was over-escaped; the same test syntax failure remained on `921827...`. Corrected the test payload to a C# raw string literal in `21a853...`; the Feature core suite then passed. These were test-source syntax failures, not production vault failures.
- Follow-up / status: Unlock now validates deserialized credential records and canonical HTTP(S) origins, rejects null/malformed records and excessive entry counts, and clears the derived key on every unsuccessful unlock path. Keep PR #34 open for further review and conflict reconciliation; no UI integration, merge, release, or user-PC acceptance is claimed.


### 2026-12-30 22:17 — Integrated candidate (PR #37, head 4eaac43) — PASS in CI
- Tester: GitHub Actions Windows runners (Claude reading logs).
- Build 52828861325 and 52828853668 PASS: unit tests, publish, app UI test, MSI install, profile/D: preservation, v2→v3 delta (158,758 bytes vs 74,882,566 full) apply/restart, downgrade to v1. Real App PASS.
- Earlier FAILs kept: 52754257418, 52754735877 (aria2 path), 52821015927 (second queue entry/add), 52823618000 (remove-button count), 52825760127, 52825752037 (launcher stub exit). All resolved by the passing retest.
- NOT TESTED: user's PC, corrupt-package recovery, live Kick, Download engine workflow on this head.


### 2026-12-30 — PR #34 subtitle timestamps beyond 24 hours — exact-head retest
- Tester / reviewer: GitHub Actions Windows runner; ChatGPT code review.
- Environment / conditions: .NET 10; source fix `33ca59ce7e26a037dca18801f919254f9bd4b65f`; regression test `d0cabb3349b47110476bdedd1566f117942800e4`.
- Scenario: parse a valid 30-hour subtitle timestamp and round-trip it through SRT serialization.
- Result: PASS — Feature core run `52838453622` and Build run `52838453637` passed on exact test commit `d0cabb3349b47110476bdedd1566f117942800e4`. Real App run `52838446888` passed on source-fix commit `33ca59ce7e26a037dca18801f919254f9bd4b65f`.
- Findings / defects: the parser's regular expression allowed hours up to 999, but the `TimeSpan(days,hours,...)` constructor rejected hour values greater than 23. This caused valid long-form subtitles to throw at runtime. Replaced the constructor with checked tick arithmetic and added a 30-hour SRT round-trip regression test.
- Follow-up / status: PR #34 now includes current `main` as its second merge parent in commit `e771369ef8e4f4423daf62d68f9811d282a4fe95`; GitHub reports mergeable/clean. CI for that merge commit is still running. No merge into main, UI integration, release, or user-PC validation is claimed.


### 2026-12-30 — PR #34 merge-base reconciliation — exact merge-commit CI
- Tester: GitHub Actions Windows runners.
- Environment / conditions: merge commit `e771369ef8e4f4423daf62d68f9811d282a4fe95`, with current main as second parent and the PR #34 feature branch as first parent.
- Scenario: rerun the feature-core tests, full Windows build/publish, and real-app acceptance after reconciling the branch with current main.
- Result: PASS — Feature core run `52838753784`, Real App run `52838753790`, and Build run `52838755544` all passed on the exact merge commit.
- Findings / defects: merge-base reconciliation preserved the PR #34 PasswordVault and subtitle changes plus the main-only PR #37 test record. GitHub reports PR #34 mergeable/clean after the merge commit.
- Follow-up / status: PR #34 remains unmerged because PasswordVault and SubtitleFile are not yet integrated into user-facing UI and require separate product/security review. No release or user-PC acceptance is claimed.
