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




PR #17 initial Windows CI attempt — compile failure
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest, .NET SDK 10.0.405; PR #17 merge ref; run 52670199320; source head at run time 679e543744b004667f1d03af9f0674b1655510ad.
- Scenario: compile and execute the Core/test harness after introducing the component updater.
- Result: FAIL. tests/Komoo.Tests/Program.cs could not resolve ComponentUpdateManager because the new Komoo.Core.Updates namespace was not imported.
- Evidence / source: Build job 162999357342 log; failure occurred in the test project before app publish/smoke.
- Findings / defects: namespace import omission; no runtime behavior was exercised.
- Follow-up / status: fixed in commit a1eac4545ac8cb5273cadb9527a3c6ab28d4435f by importing Komoo.Core.Updates. Retest runs 52670330577 (push) and associated PR checks are pending. Preserve this failure record.

 
### 2026-12-30 — PR #17 updater security hardening — PENDING CI
- Tester / reviewer: automated regression tests authored; Windows GitHub Actions run not yet returned at time of entry.
- Environment / conditions: branch `chatgpt/modular-updater-core`; head `333510319f11b5a5dfc97dea7c324bb8f8b44b5d`.
- Scenarios added: duplicate component IDs differing only by case are rejected before package download; inverted application compatibility ranges are rejected; malformed active pointer JSON fails closed as InvalidDataException.
- Additional implementation guards: manifest/package redirects must remain HTTPS; component and manifest compatibility maximum versions cannot be lower than their minimum versions; malformed active pointer data is normalized to a controlled data error.
- Result: PENDING. These tests have not yet been executed by CI; do not mark them passed.
- Follow-up / status: inspect the next Windows Build run and fix any failures before proceeding to release-side signing and host integration.

 
### 2026-12-30 — PR #17 component lifecycle controls — PENDING CI
- Tester / reviewer: automated regression tests authored; GitHub Actions run 52687577204 is queued/in progress.
- Environment / conditions: Windows-latest, .NET 10; branch `chatgpt/modular-updater-core`; latest test head `914f5da3be3333690ecf3d93a0198bbeaf93bcf1`.
- Scenarios added: read installed component state; disable and re-enable a component while preserving its installed version/files; activate an installed rollback version only when its persisted metadata and app compatibility range are valid.
- Result: PENDING. Do not mark the new lifecycle tests passed until run 52687577204 completes successfully at this head.
- Earlier head `333510319f11b5a5dfc97dea7c324bb8f8b44b5d` passed complete Windows CI run 52687387681; that run does not cover lifecycle changes.

 
### 2026-12-30 — PR #17 component lifecycle controls — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest, .NET 10; test head `914f5da3be3333690ecf3d93a0198bbeaf93bcf1`; run 52687577204.
- Scenario: full Core/test harness, self-contained WPF publish, package listing, startup smoke, artifact uploads. Includes component disable/re-enable and compatible rollback API tests.
- Result: PASS. All build job steps succeeded.
- Evidence / source: GitHub Actions run 52687577204.
- Findings / defects: no failures. Release job skipped as expected for a branch build.
- Follow-up / status: later shortcut content-reader implementation/tests are not included in this run and await their own CI.
 
### 2026-12-30 — PR #17 data-only shortcut content reader — PENDING CI
- Tester / reviewer: automated regression tests authored; run for the latest content-reader commit has not yet appeared.
- Environment / conditions: branch `chatgpt/modular-updater-core`; test head `5443b1e71b48aa751145cb61298ce92c8de0644d`.
- Scenarios added: load a validated shortcut JSON package while enabled; return the built-in fallback while the component is disabled.
- Result: PENDING. Do not claim these latest tests passed until the corresponding Windows Build run completes.
- Follow-up / status: wire this reader into the Home page only after the active MainWindow ownership is reconciled; retain a fallback if content is unavailable.

 
### 2026-12-30 — PR #17 shortcut consumer tests — TEST STEP PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: head `5443b1e71b48aa751145cb61298ce92c8de0644d`; run 52687787421.
- Scenario: validated shortcut component content is loaded when enabled and built-in fallback is returned when disabled; full test harness and app publish.
- Result: Core test step PASS; app publish and package listing PASS. Startup smoke/artifact steps were still in progress at last check, so the full workflow is not yet marked complete.
- Follow-up / status: a stronger install-1.0.0 → install-1.1.0 → rollback-to-1.0.0 test was added at head `843ed9843c5f87b4e1062e7473aeaa6cd1d4151e`; run 52687886660 is pending/in progress.

 
### 2026-12-30 — PR #17 real component upgrade/rollback scenario — TEST STEP PASS, WORKFLOW IN PROGRESS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: test code head `843ed9843c5f87b4e1062e7473aeaa6cd1d4151e`; run 52687886660.
- Scenario: install 1.0.0, upgrade to 1.1.0, confirm both versions retained, disable/re-enable without removing files, roll back to compatible 1.0.0; also validate shortcut content enabled/disabled behavior.
- Result: Core test step PASS. Self-contained app publish is in progress; package listing, startup smoke, and artifact uploads are not complete yet.
- Evidence / source: GitHub Actions run 52687886660.
- Follow-up / status: wait for the complete Build job before recording an overall CI pass. No user-PC test or release is requested.

 
### 2026-12-30 — PR #17 disabled runtime access guard — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: head `ba7180e50b066933b71e564a5ba96911565fb34e`; run 52688667718.
- Scenario: disabled component cannot be read through ComponentContentStore or GetActiveComponentDirectory; lifecycle upgrade/rollback and other Core tests remain covered.
- Result: PASS. Full Windows Build succeeded: Core tests, app publish, package listing, startup smoke, and artifacts.
- Evidence / source: GitHub Actions run 52688667718.
- Follow-up / status: release signing script and its PowerShell CI test were added after this run and await run 52688891939.

 
### 2026-12-30 — Component release signer PowerShell test — FAIL, FIXED CANDIDATE PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest; initial run 52688891939 and follow-up run 52689029088.
- Scenario: create ephemeral P-256 key, package a small shortcut payload, generate manifest/signature, verify signature and package metadata, reject unsafe package path.
- Result: FAIL. First attempt surfaced a null-key cleanup error; follow-up identified the actual cause: PowerShell/.NET did not resolve `ECCurve.NamedCurves.nistP256` as expected, yielding a default/null curve. Updated test and local key-generation helper to use `ECCurve.CreateFromFriendlyName('nistP256')`.
- Evidence / source: Windows job 163060459474 and 163061069454 logs.
- Follow-up / status: candidate fix is at commit `b99bf734fa7885bb2fac63106004f87a26c2e853`; Windows run 52689141168 is queued/in progress. Do not mark signer test passed until this run completes.

 
### 2026-12-30 — Component release manifest signing tool — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: candidate commit `b99bf734fa7885bb2fac63106004f87a26c2e853`; run 52689141168.
- Scenario: create ephemeral P-256 signing key, package shortcut content, generate signed manifest, verify signature over exact emitted bytes, compare package byte count and SHA-256, check immutable release asset URL, reject unsafe package path.
- Result: PASS. The complete Windows Build also passed Core tests, app publish, package listing, startup smoke, and artifact uploads.
- Evidence / source: GitHub Actions run 52689141168.
- Follow-up / status: release script has no production private key configured; actual release signing remains disabled until maintainer adds the documented Actions secret and app pins the matching public key.
 
### 2026-12-30 — Component check / selected component update APIs — PENDING CI
- Tester / reviewer: automated tests authored; Windows CI run 52689412329 queued.
- Environment / conditions: branch `chatgpt/modular-updater-core`; test head `428e757a5773f6fc706f749976e89358f55d85d9`.
- Scenarios added: verify signed manifest and enumerate available components without downloading packages; apply only the selected component and assert no other component is downloaded or activated.
- Result: PENDING. Await full Windows Build before marking pass.
- Follow-up / status: these APIs are the host integration surface for the independent component update UI.

 
### 2026-12-30 — Signed manifest check and independent component apply — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: test head `428e757a5773f6fc706f749976e89358f55d85d9`; run 52689412329.
- Scenarios: signed manifest check lists available components/release notes without downloading package payloads; selected-component apply downloads exactly one ZIP and leaves other components inactive.
- Result: PASS. Full Windows Build passed Core tests, signer tests, WPF publish, package listing, startup smoke, and artifact uploads.
- Evidence / source: GitHub Actions run 52689412329.
- Follow-up / status: host UI integration is in progress and requires a separate build/smoke validation; production public key/feed remains unconfigured.
 
### 2026-12-30 — Component Updates WPF host integration — PENDING CI
- Tester / reviewer: automated Windows Build; runs 52689686795 and 52689742672.
- Environment / conditions: branch `chatgpt/modular-updater-core`; initial integration commit `9c670f86da2a52061e54c951b1e1d0e245322e11`, follow-up hardening commit `d53bba0cd5e31207f0c3bc22e7dd478b134c566a`.
- Scenarios: WPF app compiles with integrated Update window; Core Update remains a distinct Velopack action; component UI fails closed without pinned key/feed; signed component list exposes update, disable/re-enable, history, rollback, and selected package download.
- Result: PENDING. Await full Windows Build and startup smoke before marking pass.
- Follow-up / status: no production key has been pinned and no release manifest has been published; do not request user testing yet.

 
### 2026-12-30 — Component Updates window first publish — FAIL, FIXED CANDIDATE PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: initial host integration run 52689686795; follow-up hardening run 52689742672.
- Scenario: compile/publish the WPF app after wiring the Update button to the new Core/Components window.
- Result: FAIL at app publish because `ComponentUpdatesWindow.cs` used `InvalidDataException` and `MemoryStream` without importing `System.IO`. Core tests and component release signer tests passed before publish.
- Evidence / source: Build job 163063223430 log.
- Follow-up / status: added `using System.IO;` in commit `afb5726a067ae184401d389bc5c0707afbae27fb`; Windows Build run 52689827203 is pending. Do not claim host UI build passed until that run completes.

 
### 2026-12-30 — First Component Updates host integration — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: app/UI head `afb5726a067ae184401d389bc5c0707afbae27fb`; run 52689827203.
- Scenario: Core tests and signer tests; self-contained WPF publish; package listing; app startup smoke; artifact uploads.
- Result: PASS. Full Windows Build succeeded. This validates compilation and startup, not interactive clicking/visual behavior of the new modal window.
- Evidence / source: GitHub Actions run 52689827203.
- Follow-up / status: later clean release-signer script at `18698269bc2a78c2ef531b24c5e803c92827a6e3` also passed full run 52690178667. Home page component consumption and malformed-pointer fallback tests were added after those runs and await latest CI.

 
### 2026-12-30 — Home page shortcut consumer fallback — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: commit `d73b2c6223b787fe65d2968395e90aff6168090a`; run 52690465244.
- Scenario: full Core tests including malformed active-pointer rejection and ComponentContentStore fallback, WPF publish, package listing, startup smoke, artifacts.
- Result: PASS. Full Windows Build succeeded.
- Evidence / source: GitHub Actions run 52690465244.
- Follow-up / status: later stronger installed-old-app/user-data-preservation test added at `43f2eca6fa8dd1b5ece5ff499fe162ac6aa96db6`; run 52690749352 pending.
 
### 2026-12-30 — Component release signer validation hardening — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: clean signer implementation commit `18698269bc2a78c2ef531b24c5e803c92827a6e3`; run 52690178667.
- Scenario: sign a generated manifest with ephemeral P-256 key; verify exact bytes; verify ZIP size/SHA-256/release URL and release notes; reject unsafe package path.
- Result: PASS. Full Windows Build also passed WPF publish, package listing, startup smoke, and artifacts.
- Evidence / source: GitHub Actions run 52690178667.
- Follow-up / status: actual production signing awaits repository secret and pinned public key.

 
### 2026-12-30 — Component-only older-install fixture acceptance — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: test head `43f2eca6fa8dd1b5ece5ff499fe162ac6aa96db6`; run 52690749352.
- Scenario: simulate an older installed app at version 0.1.1 with sentinel app binary, settings, and browser-profile files; apply one selected component from a signed manifest containing two components.
- Result: PASS. Exactly one component ZIP was downloaded; reported bytes equal the package byte length; only manifest + selected package were requested; unselected component remained inactive; app binary, settings, and browser data sentinels remained unchanged. Full Windows Build, signer test, publish, package listing, startup smoke, and artifacts all passed.
- Evidence / source: GitHub Actions run 52690749352.
- Findings / defects: none.
- Follow-up / status: this is a CI fixture, not a real installed-old-app network acceptance test. Production public key, Actions secret, published component feed, and actual installed-app byte measurement remain required before release.

 
### 2026-12-30 — Bilingual Home page content component — PENDING CI
- Tester / reviewer: automated Windows Build.
- Environment / conditions: Home page content test commit `858e887f7bb5d2a2de6701e09ddacd43d3f17aea`; run 52691871193.
- Scenarios: load enabled bilingual heading/subtitle content; disabled component falls back; overlong content falls back; existing shortcut reader and HomePage rendering compile.
- Result: PENDING. Core test step is running; await full build and startup smoke.
- Follow-up / status: later reparse-point metadata/pointer guards are at commit `56b04a07fdf98f9f82e94e07f772ddc31128f93f`, run 52691923850.

 
### 2026-12-30 — Initial shortcuts release package and release workflow — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: run 52691923850, branch `chatgpt/modular-updater-core`; included commit `1bd911441537a8a081f49cedf86f6ba2a2e3980a`.
- Scenarios: Core updater tests, component signer tests, self-contained WPF publish, package listing, app startup smoke, artifact uploads. This run included the initial shortcuts JSON source, manifest draft, and release workflow package-build path.
- Result: PASS. All Build steps completed successfully; Release job correctly skipped on the feature branch.
- Evidence / source: GitHub Actions run 52691923850.
- Follow-up / status: production signing is still disabled until the repository secret and matching pinned public key are configured. Latest UI byte/status persistence correction is in run 52692089700 and remains pending.

 
### 2026-12-30 — Bilingual Home page component and data validation — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: test head `858e887f7bb5d2a2de6701e09ddacd43d3f17aea`; run 52691871193.
- Scenarios: load enabled bilingual Home page text; disabled component fallback; overlong text fallback; shortcut consumer and HomePage compile; signer, WPF publish, package listing, startup smoke, artifacts.
- Result: PASS. Full Windows Build succeeded.
- Evidence / source: GitHub Actions run 52691871193.
 
### 2026-12-30 — Component store reparse-point and trust-input guards — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: test head `56b04a07fdf98f9f82e94e07f772ddc31128f93f`; run 52691923850.
- Scenarios: all Core tests including oversized signature rejection before network; release signer tests; WPF publish; package listing; startup smoke; artifact uploads.
- Result: PASS. Full Windows Build succeeded.
- Evidence / source: GitHub Actions run 52691923850.
- Follow-up / status: independent component release channel workflow changes are in run 52692135355; actual release publishing remains unexecuted until a signed manifest draft and repository secret exist.

 
### 2026-12-30 — Independent component-release workflow syntax/build — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: workflow commit `1dff64f4363f8948a0b74d13d4be390b4913b327`; run 52692135355.
- Scenario: parse and execute updated Build workflow with separate `component-release` job, run Core tests and signer tests, publish WPF app, package listing, startup smoke, artifacts.
- Result: PASS. Build succeeded; app release and component-release jobs correctly skipped on a feature-branch push. The actual `main` release-upload branch was not executed because this was not a main push and no manifest draft exists.
- Evidence / source: GitHub Actions run 52692135355.
- Follow-up / status: immutable versioned package filename validation/test was added afterward and awaits CI.

 
### 2026-12-30 — Component release workflow reconciliation — PENDING CI
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: workflow commit `df9f703b140835d631f3697268c0a5a5abb73424`; run 52692620639.
- Scenarios: Core tests; standalone signer tests; repository payload packaging test using the shared Build-ComponentPackages script; WPF publish; package listing; startup smoke; artifact upload.
- Result: PENDING. Previous malformed workflow run 52692339528 failed before job creation; workflow has now been rewritten as one clean YAML file.
- Follow-up / status: confirm the shared package builder and payload test pass, then inspect the component-release branch conditions. On a feature branch, both publishing jobs must skip.

 
### 2026-12-30 — Component release signer parser regression — FAIL, FIX CANDIDATE PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: workflow repair commit `df9f703b140835d631f3697268c0a5a5abb73424`; run 52692620639.
- Scenario: full Core tests then PowerShell signer regression test.
- Result: Core tests PASS; signer script failed during PowerShell parsing at the path-containment boolean expression. The app publish and later steps were skipped.
- Follow-up / status: grouped the `StartsWith` method-call expressions explicitly in both signer and package-builder scripts. Candidate fix `ca1fdb6372f548799885c90aa6ff2d5ef876db4f`; run 52692784309 pending.

 
### 2026-12-30 — Component release signer duplicated tail — FAIL, TRUNCATED FIX PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: workflow head `ca1fdb6372f548799885c90aa6ff2d5ef876db4f`; run 52692784309.
- Scenario: Core tests and PowerShell signer test.
- Result: Core tests PASS; signer test failed to parse because an obsolete duplicated fragment remained after the valid final `Write-Host` statement. The earlier path-expression grouping fix was valid; the failure was trailing duplicate text appended after the script body.
- Follow-up / status: truncated the signer script to its complete valid 118-line body and rechecked that the file ends at the single final status line (119 lines including terminal newline). Fix commit `e5885474962318252229fb4c36092bfc25f71b8f`; run 52693130578 pending.

 
### 2026-12-30 — Transactional live component runtime lifecycle — PENDING CI
- Tester / reviewer: Windows GitHub Actions Build.
- Environment / conditions: latest runtime registry/Core/UI/test head `462c2ad46e8b45a1e66f777e8a1e710732477a05`; run 52693446584.
- Scenarios: runtime handler enable/disable; failed runtime activation restores previous component active pointer; async disable/re-enable invokes runtime handler with active directory; per-component runtime calls serialized; signer and payload builder scripts; full WPF publish/startup smoke.
- Result: PENDING. Earlier run 52693130578 failed due duplicate test variable names and mismatched runtime handler fixture names from parallel edits; these were reconciled before the latest run.
- Follow-up / status: await full Windows Build. Do not claim live runtime disable for uBOL until Claude's WebView2 adapter registers `IComponentRuntimeHandler` and its own profile-level tests pass.

 
### 2026-12-30 — Merged-main integration and repository component payload pipeline — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: synchronized branch head before the final runtime compensation refinement; run 52694207037.
- Scenarios: Core updater/runtime tests; Usage test project; signer script tests; repository package builder + payload/signature validation; WPF self-contained publish; package listing; startup smoke; artifacts.
- Result: PASS. All build steps succeeded. Both app and component release jobs correctly skipped on the feature branch.
- Evidence / source: GitHub Actions run 52694207037.
- Follow-up / status: final runtime compensation test changes are in run 52694413272; await that full run before claiming the latest branch head is green.

 
### 2026-12-30 — Integrated updater, runtime lifecycle, and component release pipeline — PASS
- Tester / reviewer: GitHub Actions Windows runners.
- Environment / conditions: runtime compensation run 52694413272; final integrated UI head `2e57447cb00dfadf54688f1207ac65400339daa9`; Build run 52694518714; app integration run 52694518738.
- Scenarios: Core component updater/runtime tests; Usage tests; signer tests; repository component package builder + exact size/hash/signature validation; self-contained WPF publish; dependency listing; startup smoke; artifact upload; separate app test exercising startup and Home/tab navigation.
- Result: PASS. Run 52694413272 passed all Build steps including runtime compensation tests. Run 52694518714 passed all Build steps on the integrated UI head. Run 52694518738 passed app publish and app-test.ps1.
- Evidence / source: GitHub Actions runs 52694413272, 52694518714, 52694518738.
- Findings / defects: none in these runs.
- Follow-up / status: both release jobs skipped on the feature branch. Production signing key/secret and real installed-old-app network-byte acceptance remain release blockers; do not request user testing yet.

 
### 2026-12-30 — Transactional runtime failure compensation — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: run 52694413272.
- Scenario: fail a live runtime activation once during component update; restore previous active pointer and reapply prior runtime state; then disable/re-enable through async lifecycle APIs; full Usage, signer, package builder, publish, package listing, startup smoke, artifacts.
- Result: PASS. Full Build succeeded.
- Evidence / source: GitHub Actions run 52694413272.
- Follow-up / status: sync lifecycle mutators were made private after this pass; run 52694705754 validates that API cleanup. Real app test 52694708566 is separately exercising tabs/home/restart.

 
### 2026-12-30 — Real WPF app tabs/Home/restart test — PASS
- Tester / reviewer: GitHub Actions Windows UI Automation runner.
- Environment / conditions: PR head `749978a34eccea612291f18adadf16f8852bb543`; run 52694708566; Windows-latest, self-contained WPF publish.
- Scenarios: first tab shows Home page; app starts with one tab; second tab opens and shows Home; second tab closes and returns to first; app closes; app restarts and Home page loads again.
- Result: PASS. The published app passed every UI Automation scenario.
- Evidence / source: GitHub Actions run 52694708566 (Real app test).
- Follow-up / status: this verifies tab/Home/restart behavior, not the interactive Component Updates window or actual signed feed installation.

 
### 2026-12-30 — Updater modal UI automation — PENDING CI
- Tester / reviewer: GitHub Actions Windows UI Automation runner.
- Environment / conditions: app-test commit `505cf5f8772b5edfe575229966ef3370212411cc`; Real app test run 52695150180.
- Scenarios: existing Home/tab/restart checks plus opening the toolbar Update action, verifying separate Core and Components sections, check/install actions, fail-closed feed-not-configured message, and closing the modal.
- Result: PENDING. The published app build is running; the UI Automation step has not started yet.
- Follow-up / status: no signed production feed is required for this test; it only verifies the UI surfaces and safe unconfigured state.

 
### 2026-12-30 — Language-independent updater modal UI test — PENDING CI
- Tester / reviewer: GitHub Actions Windows UI Automation runner.
- Environment / conditions: commit `55de06b48b8dc2f7a4f693783ab265a388fe2a54`; Real app test run 52695888283.
- Scenarios: after existing Home/tab/restart tests, find toolbar Update and the modal via stable AutomationIds; assert Core/Components headers, Core check/install buttons, Component check button, and visible component status; close modal.
- Result: PENDING. Previous run 52695532954 failed only at the new toolbar button lookup after all existing Home/tab/restart checks passed; the test has been changed to use stable AutomationIds instead of visible localized text.
- Follow-up / status: await run 52695888283; no production feed or signing key is required.

 
### 2026-12-30 — Pinned uBOL component payload packaging — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: branch head `7c89173b36a0c15bd0fbbd882b413cbf45a38f40`; run 52696029564.
- Scenarios: Core updater and runtime lifecycle tests; Usage tests; signer tests; repository package builder downloads pinned uBOL Chromium ZIP, validates exact size/hash/manifest identity, packages GPL-3.0 license and notice; WPF publish; package listing; startup smoke; artifacts.
- Result: PASS. Full Windows Build succeeded.
- Evidence / source: GitHub Actions run 52696029564.
- Follow-up / status: this proves package creation/provenance checks in CI, not runtime installation of the extension into a real WebView2 profile. Real-app modal UI test 52696033809 remains in progress.

 
### 2026-12-30 — Updater modal localized title lookup — FAIL, FIX PENDING
- Tester / reviewer: GitHub Actions Windows UI Automation runner.
- Environment / conditions: Real app test run 52696033809.
- Scenario: existing Home/tab/restart assertions passed; Update button was located by AutomationId and clicked; top-level modal lookup expected English title only.
- Result: FAIL at the dialog-open assertion because the runner displayed the Arabic title. This was a test localization issue, not an app failure.
- Follow-up / status: test now accepts both English `KOMOO Updates` and Arabic `تحديثات KOMOO`; commit `f6b5d7a8cbd8bbdabf9e827e4219558dec9cd679` awaits a new Real app test run.

 
### 2026-12-30 — Component retention/reuse regression — PASS; signer duplicate-tail — FAIL, FIX PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: run 52697193017.
- Scenarios: verify retained version reactivation without package download; fail runtime activation once, restore previous pointer, retry update, retain only active plus immediate rollback version; full Core and Usage tests.
- Result: Core and Usage suites PASS. Diagnostic values: reactivation used 1 manifest request, 0 package bytes, active 1.1.0; retry resulted in active 1.2.0 and installed versions 1.1.0/1.2.0.
- Failure: signer script parser failed due an appended duplicate fragment after the final valid body.
- Follow-up / status: signer file is now one clean body with stable `components` tag validation; run 52697347470 is pending full Build, signer, payload, live WebView2 probe, publish, and app UI test.

 
### 2026-12-30 — Latest Build component payload pipeline — PARTIAL PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: run 52697347470.
- Scenarios completed: Core updater/runtime tests PASS; Usage tests PASS; component manifest signer tests PASS; repository payload builder/signing PASS including pinned uBOL archive and provenance validation.
- Result: all completed steps passed. Live WebView2 extension runtime probe is currently in progress; app publish/smoke/UI test remain queued.
- Follow-up / status: wait for the real WebView2 probe and final app UI test before recording the overall Build as PASS.

 
### 2026-12-30 — WebView2 uBOL probe timeout hardening — PENDING CI
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: new probe commit `12d7a8274644aa22c4b776922c8c0c9ac24f45a8`.
- Scenario: live extension probe loads several external script hosts to observe block/unblock behavior.
- Change: each injected script now resolves on load/error or an 8-second timeout; DevTools evaluation has a 15-second timeout. This prevents a blocked/black-holed network request from stalling the six-minute probe watchdog.
- Result: PENDING. Await a new Build run after the bounded-wait change.

 
### 2026-12-30 — Live uBOL WebView2 lifecycle probe — PASS
- Tester / reviewer: GitHub Actions Windows runner, real WebView2 profile.
- Environment / conditions: run 52697347470; official pinned uBOL package version `2026.1228.1533`; temporary WebView2 user-data profile.
- Scenarios: external script loads before extension; extension activation blocks at least one candidate; disable restores script loading; re-enable blocks again; switch to new immutable extension folder/version; rollback to previous folder/version and verify behavior.
- Result: PASS. The real WebView2 probe completed successfully.
- Evidence / source: GitHub Actions run 52697347470.
- Follow-up / status: this validates live WebView2 adapter behavior; it does not yet prove the signed production feed's installed-old-app network acceptance path. Remaining run steps: package listing, startup smoke, and updater modal UI automation.

 
### 2026-12-30 — Updater modal UIA invocation blocking — FAIL, FIX PENDING
- Tester / reviewer: GitHub Actions Windows UI Automation runner.
- Environment / conditions: run 52697347470; existing app navigation and tab checks passed; live uBOL WebView2 probe passed.
- Scenario: open the modal through the Update toolbar button.
- Result: the UIA Invoke call blocked because the WPF click handler uses synchronous `ShowDialog()`, preventing the test controller from inspecting/closing the modal.
- Follow-up / status: test now invokes the button in a background PowerShell job while the controller inspects and closes the dialog, then joins the job. App code is unchanged. Fix commit `9b246875610683e37ebf7b822c7924ef99f61e2e`; new run pending.

 
### 2026-12-30 — WebView2 lifecycle synchronization-context preservation — PENDING CI
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: PR #17 head `5a384583c797e333a96986ead5b17e91bc6bc753`; Build run 52698153442.
- Scenario: preserve the WPF synchronization context through runtime registry serialization and through rollback compensation so WebView2 profile operations are not resumed on a thread-pool context after a handler fault.
- Result: PENDING. Earlier run 52697994872 passed Core updater tests, Usage tests, signer tests, and component payload packaging; its live WebView2 lifecycle probe was still running when checked.
- Follow-up / status: await the current run; PR #17 is 4 documentation commits behind main and GitHub reports mergeable=false, so branch synchronization/conflict resolution is required before merge.

 
### 2026-12-30 — Updater UI test PowerShell parser — FAIL, FIXED / RETEST PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: run 52698153442, commit 5a384583c797e333a96986ead5b17e91bc6bc753.
- Scenarios completed before failure: Core updater/runtime tests PASS; Usage tests PASS; manifest signing PASS; component payload packaging PASS; live uBOL WebView2 enable/disable/version-switch/rollback PASS; WPF publish PASS; package listing PASS; startup smoke PASS.
- Failure: final real-app UI script did not parse because the multiline modal-detection condition was syntactically invalid PowerShell.
- Follow-up / status: corrected in commit 772d78036fc332cf6083ef7f418b364ae8622e9a; retest run 52698501288 is in progress. Overall Build 52698153442 is recorded as FAIL, not PASS.

 
### 2026-12-30 — Contended runtime gate dispatcher-context regression — PENDING CI
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: test commit `f9e8e46411db6cb1f5a21fe739dfaa005875dcb5`.
- Scenario: first runtime handler call holds the per-component semaphore; a second call queues under a UI-like synchronization context; first call completes on a worker thread; assert second handler starts with the captured context.
- Result: PENDING. This test targets the dispatcher-thread regression found during review of WebView2 runtime lifecycle compensation.
- Follow-up / status: await Core test and full Build result.

 
### 2026-12-30 — Concurrent same-component update serialization — PENDING CI
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: test commit `3708f72cd8f20103fe873e4038c685f00f33f32e`.
- Scenario: block the first update after its manifest request while its package download is pending; start a second update for the same store/component; release the first; assert only one package ZIP is downloaded and the active version is correct.
- Result: PENDING. Per-component in-process serialization was added to prevent version-directory and active-pointer races. Different component IDs use independent gates.
- Follow-up / status: await Core test and full Windows Build.

 
### 2026-12-30 — Runtime-context + concurrent-update regression tests — CORE PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: run 52698842966, commit 3708f72cd8f20103fe873e4038c685f00f33f32e.
- Scenarios: (1) contended runtime gate preserves UI-like SynchronizationContext for the second WebView2 handler invocation; (2) concurrent same-component update attempts serialize and only one component ZIP is downloaded.
- Result: PASS. The complete `tests/Komoo.Tests` step passed.
- Follow-up / status: full Build 52698842966 was still running component payload tests and later integration checks. Canonical path-key cleanup is covered by newer full Build run 52698910185.

 
### 2026-12-30 — Signer key-pair correspondence — FAIL, FIXED / RETEST PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: runs 52699338820 and 52699352477.
- Scenario: require the signer to compare the public key derived from the private PEM with the app-pinned public key before writing a signed manifest.
- Result: signer unit test passed, including rejection of a mismatched private key. The payload test failed because its ephemeral test key setup supplied the private PEM but omitted the expected public PEM.
- Follow-up / status: payload test now supplies the matching ephemeral public key and clears it after test completion (commit `a44e301acfd4e90b201084b6a2743bdae49749b6`). Retest pending. No production secret or key was added.

 
### 2026-12-30 — Clean-base PR #20 and signer key matching — PARTIAL PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: PR #20 head tree; run 52699517412.
- Scenarios completed: Core tests PASS (including component concurrency and UI-context regressions); Usage tests PASS; signer tests PASS including rejection of a private key that does not match the pinned public key; repository component packaging and signed-manifest payload tests PASS.
- Result: PARTIAL PASS. Live WebView2 lifecycle probe is running; publish, startup smoke, and real-app updater UI test remain queued.
- Follow-up / status: PR #20 is based directly on current main and mergeable. PR #17 was closed as superseded. Production key provisioning and real installed-old-app byte acceptance remain outstanding.

 
### 2026-12-30 — Signer key matching and repository payload retest — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: run 52699517412.
- Scenarios: sign and verify a manifest with matching ephemeral key pair; reject mismatched private/public key; build all repository component ZIPs, sign the generated manifest, verify exact package size and SHA-256.
- Result: PASS. Both manifest signing tests and repository payload packaging/signing tests passed.
- Follow-up / status: Core and Usage tests also passed; live WebView2 probe is still in progress, with app publish/smoke/UI checks queued.

 
### 2026-12-30 — Component status highlighting and per-component UI Automation IDs — PENDING CI
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: commit `18f402bcf07657977f90a1be34694f4e3559e580`.
- Scenario: build the WPF updater window after adding a gold update-available status and stable AutomationIds for component status, update, toggle, version selector, and rollback actions.
- Result: PENDING. Full UI interactions remain blocked from production-feed testing until a matching signing key/feed is provisioned.
- Follow-up / status: await Windows Build; modal shell automation already exists independently of production feed.


### 2026-12-30 — Updater modal process-owned window discovery — PENDING CI
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: commit `ccf485112fc463d36f8890ae68e705f7552da3b9`; Build run `52701690355`.
- Scenario: open the WPF updater modal through the toolbar Update button. The previous UIA controller searched exact top-level window names/AutomationIds and timed out after navigation, tab lifecycle, restart, and startup checks all passed.
- Change: enumerate all top-level UI Automation windows owned by the KOMOO process, then match the updater by AutomationId or bilingual title. On timeout, include process window names, AutomationIds, class names, main-window title, and click-job state in the failure output.
- Result: PENDING. Core tests, Usage tests, manifest signer tests, and repository component payload/signing tests have passed in run `52701690355`; live WebView2 lifecycle probe is in progress.
- Follow-up / status: await the WebView2 probe, WPF publish, startup smoke, and real-app updater UI check. Do not mark the modal test as passing until the updater dialog contents and close/return path are verified.


### 2026-12-30 — Real-app updater UI automation — FAIL, harness correction committed
- Run: Real app test #64, run ID 52701695971, merge checkout for PR #20 head `ccf485112fc463d36f8890ae68e705f7552da3b9`.
- Passed before failure: app launch/home page, one-tab startup, second-tab creation, renderer count increase, close-tab renderer cleanup, app shutdown/restart, and page reload.
- Publish succeeded. Core tests, Usage tests, manifest signer tests, repository package/signing tests, and live uBOL WebView2 lifecycle probe also passed in the paired Build run.
- Failure: the background PowerShell job completed its UI Automation Invoke call, but no updater modal window appeared. The process exposed only its main window. This narrows the issue to the UIA invocation path; it does not yet prove the application click handler is broken.
- Corrective harness change committed as `7c8200c2e43143b0a9b4193d8dca6049c7765c4d`: inspect visible bounds and send a real Win32 mouse click to the toolbar Update button rather than relying on cross-process UIA InvokePattern. New CI is required to validate this correction.
- User-PC test remains outstanding; no release or production-ready claim.


### 2026-12-30 — Updater modal input routing — FAIL, controller-thread fix PENDING CI
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: runs `52701695971`, `52701916545`, and `52702381601`; the last run used the physical-input fallback.
- Scenario: invoke the toolbar Update button and verify the owned WPF update dialog plus its Core/Components controls.
- Findings: process-window diagnostics showed only the main KOMOO window. The background PowerShell job completed after UIA Invoke / synthetic mouse input, but neither input route raised the WPF button click on the hosted desktop. This is an automation-input routing problem, not evidence that the app's updater dialog itself is broken.
- Change: invoke the Update button from the same controller process/thread used by the passing tab-button UIA checks; run a separate observer job to detect the modal, validate all required AutomationIds and populated feed status, then close it so the synchronous ShowDialog call can return.
- Result: PENDING. New commit `1c03d8ab12c4bd1e6a4de41d6b3de449ea6646c8`; await the new Build and Real app test workflows.


### 2026-12-30 — Updater modal controller-thread invocation — FAIL; app diagnostics capture PENDING
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: run `52702834027`, commit `1c03d8ab12c4bd1e6a4de41d6b3de449ea6646c8`.
- Scenario: invoke Update from the controller thread while a background observer searches for and closes the WPF modal.
- Result: FAIL. The controller returned without a modal; the observer timed out. This disproves the assumption that only background-job input routing caused the problem. App-side updater diagnostics are now captured by the test on timeout to establish whether the WPF click handler ran and whether dialog construction/ShowDialog was reached.
- Follow-up / status: new test commit `3b3741fd6a5f6159ad2faa74eff5b5123150b34e`; await CI for diagnostic output before changing app runtime code.


### 2026-12-30 — Updater modal controller-thread UIA — FAIL, diagnostic follow-up pending
- Run: Real app test #72, run ID 52702866825, merge checkout for PR #20 head `fab658611d76adb85519df36c87813a8d6d9f6d9`.
- Passed: publish, startup/home page, tab creation/close, renderer lifecycle, shutdown, and restart/page reload.
- Failure: the controller-thread UIA Invoke call did not result in the observer completing within its 20-second wait. The observer was stopped before its 60-second discovery timeout, so this run does not yet establish whether the app click handler ran or whether the modal was missed by window enumeration.
- App diagnostics were added around the toolbar click handler and `ShowDialog` lifecycle. Follow-up test commit `c264d0565aef8957d1dc5db1fff4ad30b2cfc50f` clears the diagnostic log before launch, waits for the observer's full timeout, and includes app-side diagnostic lines in the failure report.
- Result: PENDING CI. Do not claim updater modal verification until the observer finds the dialog, validates all required AutomationIds and populated feed status, and closes it successfully.


### 2026-12-30 — Updater modal observer hardening — PENDING CI
- Test follow-up commit: `aa5e02e58b32d52b74afb4d2d8f0a5a7cea34208`.
- Replaced UIA desktop-child enumeration with Win32 `EnumWindows` + `GetWindowThreadProcessId` to find every visible top-level HWND owned by KOMOO, then inspect each via UI Automation. This avoids relying on the provider's desktop tree to expose WPF owned modal windows.
- Passed the diagnostic-log path explicitly into the observer job (the prior version referenced it from a child job without passing it).
- Wrapped control verification in `finally` so a discovered modal is closed even if a required AutomationId is missing, releasing the synchronous `ShowDialog` call.
- CI runs: Build `52703409778`, Real app test `52703409815`. Result pending. Do not mark the updater UI test passing until all controls/status are found and the modal closes.


### 2026-12-30 — Updater modal native HWND observer — PENDING CI
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: follow-up to run `52703133320`; controller-thread UIA invocation no longer failed immediately, but the observer did not complete within its 20-second watchdog. The run was still in progress when inspected.
- Change: replace UIA RootElement-only top-level discovery with native Win32 `EnumWindows` + process-ID filtering and title matching. The observer inspects the dialog through UIA after obtaining its HWND, verifies all required update controls and feed status, then closes it. A timeout reports all visible process-owned HWND titles and attempts to close unexpected extra owned windows to release a blocked ShowDialog call.
- Result: PENDING. Commit `a145d69908d053ec4be9082831ed5c63db1c4461`; await Build and Real app UI runs.


### 2026-12-30 — Updater click handler and modal creation confirmed — UIA observer limitation
- Tester / reviewer: GitHub Actions Windows runner; Real app test run `52703133320`, job `163107115800`.
- Scenario: click the Update toolbar button and detect the resulting owned WPF dialog.
- Result: the app-side log conclusively shows `Toolbar Update click received`, `Updater window construction started`, `Updater window constructed; ShowDialog starting`. Thus the real toolbar click handler runs, the dialog is constructed, and `ShowDialog` is entered. The earlier failure was not a missing click handler or constructor failure; the observer failed to discover/close the owned modal through UIA RootElement enumeration.
- Follow-up / status: native Win32 top-level HWND enumeration is now implemented in test commit `a145d69908d053ec4be9082831ed5c63db1c4461`. Await the corresponding real-app run before marking the modal test PASS.


### 2026-12-30 — Updater modal observer diagnostics — FAIL, harness variable-scope issue identified
- Run: Real app test #74, run ID `52703168491`, merge checkout for PR #20 head `c264d0565aef8957d1dc5db1fff4ad30b2cfc50f`.
- App publish and navigation/tab/restart checks passed. Updater modal assertion failed because the observer background job referenced `$diagnosticsPath` without receiving it as an argument; PowerShell raised `Test-Path: Value cannot be null` while constructing the intended diagnostic failure. This is a test-harness defect, not evidence of an app runtime failure.
- Corrected in `aa5e02e58b32d52b74afb4d2d8f0a5a7cea34208`: pass the path explicitly, enumerate process-owned top-level windows through Win32 `EnumWindows`, and always close a discovered modal in `finally`.
- Validation: Build run `52703409778` and Real app run `52703409815` pending at the time of this entry.


### 2026-12-30 — Real-app updater modal UI — PASS
- Run: Real app test #77, run ID `52703409815`, merge checkout for PR #20 head `aa5e02e58b32d52b74afb4d2d8f0a5a7cea34208`.
- Passed: publish; home page; initial single tab; second-tab creation; renderer count increase; closing the second tab and renderer cleanup; app shutdown/restart/page reload; opening the updater modal from the actual toolbar Update button; all required Core/Components AutomationIds; populated component-feed status; and modal close/return.
- Required controls verified: `KOMOO.CoreUpdateHeader`, `KOMOO.CoreInstalledVersion`, `KOMOO.ComponentUpdateHeader`, `KOMOO.CheckCoreUpdate`, `KOMOO.InstallCoreUpdate`, `KOMOO.CheckComponents`, and `KOMOO.UpdateStatus`.
- Result: PASS. This verifies the updater modal shell and visible status UI in CI; it does not validate a signed production feed or real component download/install from production.
- Paired Build run `52703409778`: Core/Usage tests, manifest signing tests, component package/signing tests passed; live WebView2 probe still running at time of entry.


### 2026-12-30 — Component lifecycle operation serialization — PENDING CI
- Code commit: `1be1b586dbecde2c61914dcfd770317f0a244441`.
- Review found a race: update operations used a per-component semaphore, but disable/re-enable and rollback changed the active pointer outside that semaphore. A disable issued during a package download could be overwritten by the update's stale Enabled flag during activation.
- Fix: centralize gate lookup by normalized component-store path and use the same gate for apply/update, disable/re-enable, and rollback. Rollback now also verifies the retained installed content hash before switching the active pointer.
- Regression test commit: `720938f14dfcb02dd5241891839518b251969331`. It starts a blocked update of the currently active component, requests disable while download is blocked, then asserts disable waits and the final newly updated version remains disabled.
- CI: Build `52703973607`, Real app test `52703973698`; pending.


### 2026-12-30 — Integrated updater Build workflow — PASS
- Run: Build #597, run ID `52703409778`, merge checkout for the updater UI harness revision.
- Passed: Core tests; Usage tests; manifest signer tests; component payload packaging/signing tests; live WebView2 uBOL enable/disable/update/rollback probe; WPF win-x64 self-contained publish; dependency/package listing; app startup smoke; real-app navigation and updater UI test; both artifact uploads.
- Real-app modal test independently passed in Real app run #77 (`52703409815`), including all required Core/Components controls, populated status, and modal close.
- Result: full Build workflow PASS. This is not yet validation of the later shared lifecycle gate change (commits `1be1b586` / `720938f`); their dedicated CI is `52703973607` and `52703973698`, still pending.
- Production signing/feed and installed-old-app byte acceptance remain blockers.


### 2026-12-30 — Shared lifecycle gate regression + Real app test — PASS
- Core regression suite in Build #612 (`52704137078`) passed, including the new disable-during-update serialization case. Earlier Build #608 (`52703973607`) also passed Core/Usage, manifest signing, package/signing, and live WebView2 probe steps; WPF publish and remaining checks were still running at this entry.
- Real app test #88 (`52704137082`) completed SUCCESS on the path-preflight hardening commit. Publish, home page, tab lifecycle/renderer cleanup, restart, toolbar Update click, updater modal, all required Core/Components AutomationIds, populated status, and modal close passed.
- Implementation includes shared per-component gate for update/disable/rollback, content-hash verification before rollback, and reparse-point checks before reading rollback state.
- Full latest Build #612 still pending; do not claim the entire current HEAD is green until that workflow completes.


### 2026-12-30 — Shared component lifecycle gate — FULL BUILD PASS
- Run: Build #612, run ID `52704137078`, merge checkout for the implementation including rollback path preflight checks.
- All steps passed: Core tests (including disable/update race regression), Usage tests, manifest signer tests, component payload packaging/signing tests, live WebView2 uBOL lifecycle probe, self-contained WPF publish, dependency listing, app startup smoke, real-app navigation/updater modal test, and artifact uploads.
- Paired Real app test #88 (`52704137082`) also passed: toolbar Update opens the modal; Core/Components controls and populated status are visible; modal closes cleanly.
- Result: FULL CI PASS for the shared lifecycle gate + rollback path validation code. PR #20 remains open/unmerged. Production signing key/public key/feed and older-installed-app byte acceptance remain external blockers.


### 2026-12-30 — WebView2 UI Automation transient provider error — FIX APPLIED, CI PENDING
- Failed Real app test run: `52704398015`, job `163111225406`, on merge checkout for PR #20 head `3253ae912a2487219ecc7b06a9e4187457ca6a1d`.
- Publish succeeded; initial home-page and one-tab assertions passed. The next UIA tree query failed with COM error `Unrecognized error.` from `AutomationElement.FindAll` while the browser was changing tabs. This is a test-controller/UIA provider failure; it does not establish an application crash.
- Harness fix committed as `ed095904d2d806764232edd837c1c04e674b25bb`: transient UIA COMException / ElementNotAvailableException in the polling helper now counts as a temporary “not found” result so the existing bounded Wait-For loop can retry.
- Validation: Build run `52704680670` queued for the fix; a newer branch head now exists, so confirm CI is attached to the latest head before treating the test as validated.


### 2026-12-30 — Shared lifecycle gate and rollback preflight — FULL BUILD PASS
- Environment / conditions: Build run `52704398072`, head `3253ae912a2487219ecc7b06a9e4187457ca6a1d`.
- Core tests PASS, including the disable-during-update race regression; Usage tests PASS; manifest signer tests PASS; repository component package/signing tests PASS; live WebView2 uBOL lifecycle probe PASS; WPF self-contained publish PASS; package listing PASS; startup smoke PASS; real-app navigation/tab/restart/updater modal test PASS; both artifacts uploaded.
- Result: FULL BUILD PASS. Release and component-release jobs were skipped as expected (no VERSION change and no production signing key/public key configured).
- Paired real-app run `52704137082` also passed after the shared lifecycle gate and rollback path preflight changes.


### 2026-12-30 — Rollback retained-content tamper rejection — PENDING FULL BUILD
- Test commit: `5ce0889497256d5316db43db59d4ff9d02dca039`.
- Added a regression that alters a retained, previously installed component file, attempts rollback to that version, verifies rollback rejects the content-hash mismatch and preserves the current active pointer, then restores the original bytes so the retained-version reuse test can continue.
- In latest Build run `52704636027`, Core tests, Usage tests, manifest signing tests, component payload/signing tests, and live WebView2 lifecycle probe have passed; publish and remaining integration steps are still running.
- Latest Real app run `52704636022` passed the full browser/tab/restart/updater modal UI test.


### 2026-12-30 — Signing key generator hardening — PENDING CI
- Implementation commit: `f70b32f89bd4e5b01f98262db4a37021672210f0`.
- Review found two key-generation hazards: Windows paths are case-insensitive but collision detection used case-sensitive equality; and if private-key ACL restriction failed, the generated private file remained on disk.
- Fix: compare normalized key paths with OrdinalIgnoreCase, create both files with CreateNew to prevent overwrites/path races, apply the private-key ACL before writing the public file, and remove partial key files on any failure.
- Regression tests added in `59ba203271ff38a669db10ad6a9a1ad7ca4fadc9`: generate and verify a matching ECDSA pair; reject a case-only path collision without leaving files.
- CI: Build `52704942962`, Real app `52704942969`; pending.


### 2026-12-30 — Signing key generator hardening — FULL CI PASS
- Build #623, run ID `52704942962`, completed SUCCESS on key-generator hardening and regression tests.
- Passed: Core tests; Usage tests; manifest signing tests (including ECDSA key-pair generation and case-insensitive path-collision rejection); component package/signing tests; live WebView2 uBOL lifecycle probe; self-contained WPF publish; package listing; startup smoke; real-app navigation/updater modal UI; artifact uploads.
- Real app test #95, run ID `52704942969`, completed SUCCESS: publish, browser/tab/restart checks, updater modal opening, all required Core/Components controls, populated status, and modal close.
- Result: FULL CI PASS for the current functional/security changes. PR #20 remains open/unmerged. Production signing secret + matching pinned public key, signed production feed, and real older-installed-app network-byte acceptance are still outstanding.


### 2026-12-30 — Preserve component action feedback after refresh — PENDING CI
- Code commit: `fde12a279142ee7bb8a72cb1874dffc10c0d144b`.
- Review finding: ToggleComponentAsync and RollbackComponentAsync wrote success/failure feedback to the status label, then immediately called RefreshAsync, which replaced that message with the feed-refresh status. Users could not see the result of disable/re-enable or rollback.
- Fix: capture the outcome, refresh the component list/state, then restore the action outcome message. This preserves success and recovery/error feedback without sacrificing the refreshed version/status display.
- Result: PENDING. Build runs `52706095086` / `52706085989` and Real app run `52706095048` are in progress.


### 2026-12-30 — User manual acceptance — KOMOO test package 3253ae9 — PARTIAL
- Tester: User.
- Environment / conditions: User's Windows PC; self-contained test package `KOMOO-test-build-3253ae9.zip` (Build #613, source commit `3253ae912a2487219ecc7b06a9e4187457ca6a1d`). Exact Windows build/device conditions not re-recorded in this report.
- Scenario: startup, primary navigation, restart, updater UI, component-management UI, and general browser usability.
- Result: PARTIAL. The app opens without errors; main window and sections render; navigation is smooth; close/reopen succeeds; no blank screen; updater window works; Core update section shows installed version and supports checking/downloading/installing a core update; Arabic/English UI works.
- Confirmed unavailable/not testable in this package: component updates are explicitly disabled because no component update source/signing key is configured; no installed components are listed for the user; component update, disable/re-enable, history, and rollback controls cannot be exercised. uBlock Origin Lite is not exposed as a user-testable installed component in this build, so the user could not identify or test it.
- User-reported functional/UI defects and product-direction feedback:
  1. User expected KOMOO to be based on a customized Chromium/Brave open-source browser foundation, retaining desired browser functionality while removing unnecessary features—not a browser-like shell rebuilt from scratch. Current build does not meet that expectation; clarify and align the product architecture before expanding UI polish.
  2. Fullscreen/immersive mode has no clear in-app way to exit; user currently must close/reopen the app. After maximizing and then restoring, the window becomes too small rather than returning to its previous normal bounds.
  3. Browser chrome layout needs correction: new-tab button should be adjacent to the last tab; Home and other top-level controls/order are misplaced; Enter/Go navigation control should sit within the address bar.
  4. Memory Saver currently exposes timed 5-minute/15-minute behavior that the user does not want. User wants a global enable/disable control and per-tab enable/disable (not forced timed activation and not floating/always-on behavior).
  5. Favorites/bookmarks management is inadequate: user needs a practical view and the ability to edit/manage saved favorites.
  6. Home/shortcut area lacks an option to add shortcuts.
  7. User reports that the history/recording list area (the exact section name is unclear from the voice report) lacks expected organization and basic management actions, including delete. Confirm which list/screen is meant before implementing; do not assume this is account registration.
- Findings / defects: Core shell and Core updater smoke checks PASS by user. Components updater is NOT TESTED because the feed/signing configuration is intentionally absent, not because the user observed a runtime failure. Browser UX/product requirements above are user-reported FAIL/PARTIAL and require implementation/design follow-up.
- Follow-up / status: Treat this as acceptance feedback, not a pass of the whole product. Record these requirements in the product backlog/known issues, inspect current architecture and relevant PRs, and implement in priority order. Do not ask the user to test component lifecycle until a signed test feed and visible component catalogue are available. Do not claim that KOMOO is already a customized Chromium/Brave fork; verify the actual repository architecture and resolve the mismatch with the user's expectation.


### 2026-12-30 — Acceptance fixes integrated with modular updater — CI pending
- Combined branch: `chatgpt/integrated-acceptance-updater`, based on PR #20 head `7704098b3dd29b1dfd421b1201ae753dc9dc8929`.
- Integrated PR #22 acceptance fixes into the modular updater host while preserving the component updater, WebView2 extension runtime, and component-driven Home page content.
- PR #22's standalone base-main Build run `52709064413` passed Core tests, Usage tests, WPF publish, package listing, startup smoke, and artifact upload. It did not run the real-app UI automation because it was based on main rather than PR #20's workflow.
- PR #20 Build run `52707994549` and Real app test run `52707994524` passed on its own head. These are separate validations, not proof of the combined branch.
- Combined branch has new Core tests and needs its own full Windows CI + real-app updater UI automation before acceptance.


### 2026-12-30 — Integrated acceptance + modular updater — Windows CI PASS
- Integrated head: `5f2c99c150c9500b1a1b4d5d0d149fc7ce796b5d`.
- Windows Build run `52709803636` (run #678): PASS — Core tests, Usage tests, component manifest signing tests, component package/signing tests, live uBOL WebView2 enable/disable/update/rollback probe, self-contained win-x64 publish, package listing, startup smoke, real-app navigation + updater UI automation, and artifact uploads.
- Dedicated Real app test run `52709803596` (run #111): PASS — first home page, one tab, second tab, renderer count, close tab, restart/session restoration, Core/Components updater controls/status, and modal close.
- Artifact: `KOMOO-integrated-acceptance-5f2c99c.zip`, GitHub artifact ID `18222953928`, 66,127,825 bytes; local SHA-256 `0562d3a662cfef5463b8de8bc1deefc3addd3eb245ed007b21f86c4a3cf37f44`. Contains `KOMOO.exe`; self-contained win-x64 publish.
- Status: CI PASS, but not yet tested on the user's PC. The user-testable browser fixes are present in this artifact.
- Component updates remain intentionally unavailable in this build until a reviewed public key is pinned and matching Actions private-key secret/signed feed are configured; do not report component lifecycle as user-tested.
- Architecture remains WPF + WebView2, not a Brave fork. See `docs/BROWSER_FOUNDATION_ASSESSMENT.md`.


### 2026-12-30 — Portable ZIP to managed updater transition — implementation checkpoint
- Tester / reviewer: ChatGPT source review; automated CI not yet reported for this branch.
- Environment / conditions: GitHub branch `chatgpt/portable-to-velopack-transition`, based on PR #23 head `178a1d4244b78b2e3429fb0a22cedc4ae62af49e`.
- Scenario: Detect a Velopack-managed install and expose a one-time installer handoff for portable ZIP builds; preserve existing user profile by installing the managed app separately.
- Result: PARTIAL / NOT TESTED.
- Evidence / source: Commit `51ee5faf171a8af688ada410e0b07d639818dd79` adds the bilingual one-time installer action and release-page handoff; `87841802027c8dce3d76efce50830355395c30ca` passes the managed-install detection into the updater window; `21b46d5417bf7f1f94b1fdaf2fae441f6bbef00a` adds the UI automation assertion.
- Findings / defects: This is a guided one-time MSI migration, not a silent in-place conversion of the extracted ZIP. The release workflow already packages a Velopack MSI on main releases. User profile/settings remain in the existing AppData locations; the old extracted ZIP is not deleted. Future in-app updates still require launching the MSI-installed copy. No claim is made that the MSI is published or migration has passed end-to-end.
- Follow-up / status: Await Windows CI on this branch; then add/execute a dedicated Windows MSI install + same-profile preservation + delta-upgrade test before declaring migration complete. Do not issue an interim ZIP or request user testing.


### 2026-12-30 — Portable-to-managed migration UI — Real App PASS; full Build pending
- Tested commit: `9202d3caaca61655ce50ec2bc89083daf3fd3365` (PR #26 head).
- Dedicated Real app test #116, run `52713312668`: PASS. Self-contained publish completed and `tests/app-test.ps1` passed, including the updater dialog and portable-mode assertions: exactly one enabled `KOMOO.InstallManagedBuild` action, and `KOMOO.CheckCoreUpdate` present but disabled.
- Paired Build #689, run `52713312453`: Core tests, Usage tests, manifest signing tests, and component package/signing tests passed. The live WebView2 uBOL lifecycle probe was still in progress at the latest inspection; publish, startup smoke, integrated app test, and artifact upload had not started.
- Result: PARTIAL. The exact PR #26 head now has a successful dedicated real-app UI run, but the full Build workflow is not yet green. No MSI install/profile-preservation/delta-upgrade test has run; this PR remains a guided MSI handoff only.


### 2026-12-30 — Portable-to-managed migration UI — exact-head Windows CI PASS
- Tested PR #26 head: `5b83c4da7ebc9f5fbfb23232e69b59be09e01c35`.
- Build #690, run `52713545004`: PASS. Core tests, Usage tests, component manifest signing, component package/signing, live WebView2 uBOL enable/disable/re-enable/version-switch/rollback probe, self-contained win-x64 publish, package listing, app startup smoke, integrated navigation/updater UI automation, and both artifact uploads all completed successfully.
- Dedicated Real App #117, run `52713545002`: PASS. Self-contained publish and `tests/app-test.ps1` passed on the same exact head.
- Artifacts from Build #690: `komoo-win-x64` ID `18225861393`, 66,128,642 bytes, SHA-256 `d2db0c71e75e1a7abe50e0b37052a2d2d98c5d76538f60306bb41204bd8eb756`; `smoke-screenshot` ID `18225442578`, 223,538 bytes. Artifacts expire 2027-01-06.
- Result: PASS for PR #26 build and portable-mode UI acceptance. This does NOT prove MSI installation, preservation of a pre-existing profile, or an actual delta update. The Build workflow does not currently package/install MSI on pull requests; release and component-release jobs were skipped as expected.
- Next validation: add a safe Windows-runner MSI packaging/install/profile-preservation/two-version delta-update test before calling portable-to-managed migration complete. Do not publish a public release or install anything on the user's PC as part of CI.


### 2026-12-30 — PR #23 integrated acceptance branch — latest-head Windows CI PASS
- Tested base PR #23 head: `178a1d4244b78b2e3429fb0a22cedc4ae62af49e`.
- Build #679, run `52710548595`: PASS — Core/Usage, component manifest signing, package/signing tests, live WebView2 uBOL lifecycle, self-contained publish, package listing, startup smoke, integrated real-app navigation/updater UI automation, and artifacts.
- Dedicated Real App #112, run `52710548587`: PASS — self-contained publish and `tests/app-test.ps1`.
- This establishes successful Windows CI for the exact PR #23 base head on which PR #26 is stacked. Release and component-release jobs were correctly skipped for the pull request; no public release or production signed component feed was published.


### 2026-12-30 — PR #26 latest branch-head CI confirmation
- Environment / conditions: GitHub Actions Windows-latest; PR #26 branch head `ee0f3b0b8ec7625e5eee02dcfcd03c84a05d8aa6` (documentation-only commits after implementation head `5b83c4da7ebc9f5fbfb23232e69b59be09e01c35`).
- Scenario: latest Build workflow and dedicated Real app workflow on the current PR #26 branch head.
- Result: PASS. Build #692, run `52714226599`, completed successfully: Core/Usage tests, manifest and component package/signing tests, live WebView2 uBOL lifecycle probe, self-contained win-x64 publish, package listing, startup smoke, integrated navigation/updater UI automation, and artifact uploads. Dedicated Real app #119, run `52714226801`, also completed successfully with publish and `tests/app-test.ps1`.
- Evidence / source: GitHub Actions run records and job-step summaries for runs `52714226599` and `52714226801`.
- Findings / defects: Release and component-release jobs were skipped as expected for pull requests. These workflows do not exercise MSI installation, preservation of a pre-existing profile, a real two-version delta upgrade, applying/restarting the update, or rollback after a failed update.
- Follow-up / status: PR #26's current branch head is CI-green, but the migration remains PARTIAL until a dedicated isolated Windows MSI install/profile-preservation/delta-update test passes. No public release and no installation on the user's PC.


### 2026-12-30 — Cross-session audit and new PR #26 MSI migration test
- Tester / reviewer: ChatGPT repository audit; no CI result for the newly added test yet.
- Environment / conditions: branch `chatgpt/portable-to-velopack-transition`; new code commit chain after previously passing Build #692 / Real App #119.
- Scenario: Extend real-app automation to distinguish portable from managed installs. Add a Windows CI scenario that packages two local Velopack versions, installs v1 MSI into an isolated path, checks managed-install updater UI, preserves the existing portable run's AppData settings/data folder with a SHA-256 marker, generates a v2 delta, applies the delta to reconstruct the full package, and verifies exact SHA-256 equality.
- Result: PENDING CI. Implementation has been added to `tests/app-test.ps1`, `tests/velopack-msi-migration.ps1`, and `.github/workflows/build.yml`; exact-head CI must complete before any pass is recorded.
- Evidence / source: GitHub commits `3a309a66886612f5a2d8634fead6e2d1490c2b14`, `a96038608dc87587ca562b65e6348a234b6432a6`, and `dc43f4289d1a7cd2b4fe60bb2cc1fd74169e9396`.
- Findings / defects: This test deliberately does not claim actual installed-app delta download/apply/restart/rollback. Delta reconstruction is a package-integrity test, not a live UpdateManager test.
- Follow-up / status: Inspect exact branch-head Windows CI; fix issues without publishing a release or installing on the user's PC. Keep the remaining live update/apply/restart/rollback gate open.

### 2026-12-30 — PR #19 Claude saved download queue — cross-session status confirmation
- Tester / reviewer: GitHub Actions Windows runner; PR #19 is Claude-owned.
- Environment / conditions: PR #19 head `a3b04a52b9d31365dedb30f75e3c35b34220cfa7`.
- Scenario: Build, dedicated real-app test, and Download engine tests.
- Result: PASS — Build run `52696221451`; Real App run `52696221386`; Download engine run `52696221478`.
- Evidence / source: GitHub Actions workflow run records for the exact PR head.
- Findings / defects: Saved queue core and tests are not wired to the UI; PR remains open/unmerged and reviews list is empty.
- Follow-up / status: Review the diff and integration design before merging; do not rerun identical green workflows without a code change or explicit reason.


### 2026-12-30 — PR #26 Build #699 migration-test partial result and correction
- Tester / environment: GitHub Actions Windows-latest; Build #699 run `52716448991`, job `163151200223`; executable code commit `dc43f4289d1a7cd2b4fe60bb2cc1fd74169e9396`.
- Scenario: package local KOMOO 0.1.1 and 0.1.2 releases, generate a delta, reconstruct the target full package, then install the v1 MSI and verify profile preservation/managed UI.
- Result: PARTIAL / FAIL at test harness path assertion. All earlier Build #699 steps passed (Core/Usage, component signing/package, live WebView2 uBOL lifecycle, publish, package listing, startup smoke, portable app navigation/updater UI). The new test successfully packed both releases, generated a `140,270`-byte delta against a `68,369,149`-byte full package, and `vpk delta patch` reconstructed the exact target package SHA-256. MSI creation itself succeeded for both versions.
- Failure detail: Velopack 1.2.161 names the MSI `KOMOO-win.msi`, not `KOMOO-0.1.1.msi`; the script expected the wrong name and failed before MSI installation/profile checks. The log also warned that no `--runtime` was specified and Setup packaging defaulted to x86.
- Correction: commit `722e432839f17997c48272525c34448ef7582ee8` now copies the v1 `KOMOO-win.msi` before v2 overwrites it and uses the actual emitted name; commit `cc99a0996b5fe45bcb9e531f3daed71790c2ced8` pins `--runtime win-x64` in the release workflow. The test pack command also specifies `--runtime win-x64`.
- Evidence / source: Build #699 log; Velopack CLI output explicitly reported `MSI created 'KOMOO-win.msi'`, delta output `KOMOO-0.1.2-delta.nupkg`, and exact delta reconstruction completion.
- Follow-up / status: retest the corrected branch head. MSI installation, existing profile preservation, managed-install UI, and D: install-path override remain untested because the first run stopped before MSI install. Actual installed-app delta download/apply/restart/rollback remains a separate gate.


### 2026-12-30 — PR #26 managed-mode UI automation harness correction
- Tester / reviewer: static review of the new PowerShell UI Automation test; Build #714 was already running on the prior test script.
- Environment / conditions: `tests/app-test.ps1` managed-mode branch.
- Scenario: pass the expected install mode into the background PowerShell job that discovers and inspects the updater modal.
- Result: harness defect found and corrected before accepting Build #714. The outer script's `$ManagedInstall` switch was not automatically visible inside `Start-Job`'s isolated script block, so the observer would incorrectly execute the portable assertions for an MSI-installed app.
- Evidence / source: commit `738e552c667e6a00c74c04f389f2587d40f2d872` passes `[bool]$ManagedInstall` as an explicit job argument and checks `$isManagedInstall` inside the observer.
- Follow-up / status: Build #714 still runs the earlier script revision; record its exact result, then use the next exact-head CI run to validate this correction. No MSI/user installation or release.


### 2026-12-30 — Managed MSI UIA process attachment hardening
- Tester / reviewer: static review of the managed-install automation path.
- Environment / conditions: Velopack MSI installs a root-level execution stub and the actual app binary under `current\\KOMOO.exe`.
- Scenario: ensure UI Automation attaches to the actual WPF process launched by the root stub, not to a short-lived launcher process.
- Result: harness hardening added; CI pending. `tests/app-test.ps1` now resolves the real process by exact executable path under the install's `current` directory when `-ManagedInstall` is set, and uses that process for page/tab/updater automation.
- Evidence / source: commit `80aa05cb773edc58d65c21fe4ac247649b6ad178`.
- Follow-up / status: wait for exact-head CI. Build #714 uses the pre-fix harness; Build #725 includes explicit mode propagation but predates the real-process attachment hardening. Do not claim managed install UI PASS until a run containing this commit passes.


### 2026-12-30 — PR #26 Build #714 MSI install succeeded; managed app UI harness failed
- Tester / environment: GitHub Actions Windows-latest; Build #714 run `52717361170`, job `163154248313`; code commit `cc99a0996b5fe45bcb9e531f3daed71790c2ced8`.
- Scenario: rerun the corrected MSI filename/x64 runtime test, install MSI into an isolated D: runner path, then launch the managed app and verify updater UI/profile preservation.
- Result: PARTIAL. Both MSI packages were built; vpk generated the v1→v2 delta and reconstructed the exact target package. Delta was 140,270 bytes; target full package was 68,721,632 bytes. MSI installation succeeded at `D:\\a\\_temp\\KOMOO-Velopack-Migration-Test\\managed-install`; the test verified root `KOMOO.exe`, `Update.exe`, `current\\KOMOO.exe`, and `current\\sq.version`.
- Failure detail: after MSI install, `app-test.ps1` attached to the root-level Velopack launcher stub. That process exited normally with code 0 before UIA could see the WPF main window. This is a test harness/process-selection defect, not an MSI installation failure.
- Evidence / source: Build #714 job log explicitly shows `PASS MSI installed into isolated runner path`, followed by `KOMOO exited with code 0` in the app-test.
- Correction: `tests/app-test.ps1` now launches the root stub but resolves the actual managed app process by exact executable path under `current\\KOMOO.exe`; commit `80aa05cb773edc58d65c21fe4ac247649b6ad178`.
- Follow-up / status: Build #725 (`52718041573`) includes the explicit managed-mode flag but predates process attachment hardening; Build #732 (`52718289776`) and Real App #152 (`52718289866`) include the process fix and are pending. Profile marker preservation and managed updater UI are not yet verified. Actual installed-app update/apply/restart/rollback remains separate.


### 2026-12-30 — Real App #152 exposed Start-Job boolean serialization issue
- Tester / environment: GitHub Actions Windows-latest; Real App #152 run `52718289866`, job `163157379985`; commit `80aa05cb773edc58d65c21fe4ac247649b6ad178`.
- Scenario: run the standard portable app test after adding the managed-mode observer parameter.
- Result: FAIL in the test harness, not the app. The Start-Job observer received the false switch as a truthy serialized string and incorrectly ran managed-mode assertions during a portable-mode test, reporting that the migration action should be hidden.
- Correction: pass explicit `'true'` / `'false'` text based on `$ManagedInstall.IsPresent`, parse it with `String.Equals` in the job, and use the managed process resolver on both initial launch and post-restart launch.
- Evidence / source: commits `ddff5cc467620617b3e8210641d3cf6083f2f44c` and `8601d1c59f8da377a75adc8523870f624007a562`.
- Follow-up / status: exact-head Build and Real App workflows for the corrected script are pending. Build #732 uses the pre-fix script and may fail at the portable UI assertion. Do not count the managed UI test as passed.


### 2026-12-30 — MSI migration test isolation and profile assertions hardened
- Tester / reviewer: static review of the PowerShell migration test after the earlier harness failures.
- Environment / conditions: Windows-latest; runner temp is expected to be on D: and the test explicitly checks that.
- Scenario: make profile-preservation evidence independent of UIA success by checking the settings/data-folder marker immediately after MSI install and again after managed-app startup; assert the custom install root is on D:; correct PowerShell interpolation for stage labels.
- Result: implementation added; exact-head CI pending.
- Evidence / source: commit `e6382fa0a81ec13246c941603ca2462c683141ea`; Build #750 (`52718831899`) and Real App #166 (`52718831753`) are queued.
- Follow-up / status: the test must show two explicit profile-preservation PASS messages. Do not claim the profile gate complete until both checks pass on the exact head.


### 2026-12-30 — Real App #161 portable UI test PASS after mode serialization fix
- Tester / environment: GitHub Actions Windows-latest; Real App #161 run `52718617299`; commit `8601d1c59f8da377a75adc8523870f624007a562`.
- Scenario: standard portable app publish and full `tests/app-test.ps1` navigation/updater UI automation.
- Result: PASS. The explicit 'true'/'false' string mode passed to the background observer fixed the false-positive managed assertion; portable app test completed.
- Evidence / source: Real App #161 job step 5 completed successfully.
- Follow-up / status: This validates the portable mode only. Managed MSI UI and profile preservation still require the Build #743 / #750 migration step.


### 2026-12-30 — Require both installer and profile data to use D: in migration CI
- Tester / reviewer: test-design hardening.
- Environment / conditions: GitHub Actions Windows-latest with D: runner volume.
- Scenario: besides installing MSI to an explicit D: `VELOPACK_INSTALLDIR`, assert that the portable run selected a D: data folder before creating the preservation marker.
- Result: added; CI pending.
- Evidence / source: commits `a9daabef40cf958eb6040afe2a32f60f80ec8df0` and `846193db84b857794bc392378b1e6f7fd49e1b2c`. Build #761 (`52719223569`) and Real App #175 (`52719223589`) queued.
- Follow-up / status: exact-head test must prove both app install root and existing profile data root are on D: on the hosted runner; user-PC D: acceptance remains separate.


### 2026-12-30 — Replace managed-mode assertions in general app-test with focused UI probe
- Tester / reviewer: test architecture cleanup after multiple Start-Job/launcher process issues.
- Scenario: keep `tests/app-test.ps1` as the proven portable navigation/UI suite; move managed-mode detection into `tests/managed-install-ui.ps1`, which launches the Velopack root stub, resolves the actual `current\\KOMOO.exe` WPF process, opens the updater window, verifies Core update is enabled and the migration action is hidden, then closes the app.
- Result: implemented; exact-head CI pending.
- Evidence / source: commits `80beb27f291b72eac42ef42bed010c2926cb50c5` (restore the stable portable app-test), `87af85772f54b9a44db7f8d6a68bc74723bae611` (new focused managed UI probe), and `6d8a554311dd8cdc77e695b99ec045226f33302a` (migration script calls the new probe).
- Follow-up / status: older Start-Job mode serialization failures remain recorded as historical test-harness findings; current source no longer relies on that managed-mode Start-Job path. Verify the focused probe on the exact new branch head.


### 2026-12-30 — Focused managed UI probe exact-head CI queued
- Tester / environment: GitHub Actions Windows-latest; code commit `6d8a554311dd8cdc77e695b99ec045226f33302a`.
- Scenario: run the MSI migration script using the focused `managed-install-ui.ps1` probe, while the standard Real App test remains portable-only.
- Result: PENDING. Build #774 (`52719763372`) and Real App #183 (`52719763458`) queued; push Build #773 (`52719757928`) also queued.
- Follow-up / status: wait for Build #774 to complete the MSI step and for Real App #183 to pass the unchanged portable UI suite. The latest code is not validated until those runs finish.


### 2026-12-30 — PR #26 Build #750 complete migration first-gates PASS
- Tester / environment: GitHub Actions Windows-latest; Build #750 run `52718831899`, job `163159172778`; companion Real App #166 run `52718831753`, job `163159172174`.
- Scenario: package local versions 0.1.1/0.1.2 with x64 runtime, create delta, reconstruct target package, install v1 MSI to D:, preserve the actual portable profile, launch the managed install and verify updater mode.
- Result: PASS for the defined first migration gates. Build #750 completed all 13 test steps and artifact uploads; Real App #166 passed the standard portable app test.
- Evidence:
  - MSI install exit code 0; install root `D:\\a\\_temp\\KOMOO-Velopack-Migration-Test\\managed-install`.
  - Expected Velopack layout found: root `KOMOO.exe`, `Update.exe`, `current\\KOMOO.exe`, `current\\sq.version`.
  - Existing settings file `C:\\Users\\runneradmin\\AppData\\Roaming\\KOMOO\\settings.json` retained its data-folder selection; marker SHA-256 `9455094928E065A0A26CD725A68F7336DDFE0A54BFCCA9D9B11A0E86C58F1647` preserved both immediately after MSI install and after managed app startup.
  - Data folder selected by the app was `D:\\KOMOO-Data`; custom MSI install root was also on D:.
  - Managed UI PASS: `KOMOO.CheckCoreUpdate` enabled and one-time migration action hidden.
  - Delta package was 140,270 bytes against a 68,721,627-byte full package for the synthetic one-file payload; `vpk delta patch` reconstructed the exact target SHA-256 `889DD76AA4574BD9F44AAE75899F7CD1D313ADC5A5A4FAE09C0CBADD8783B05E`.
- Findings / limits: This proves MSI install, profile preservation, D: path override, managed-mode recognition, and delta package generation/reconstruction. The delta is synthetic and does not prove the installed app downloaded/applied it. Actual installed-app delta download/apply/restart/rollback remains NOT TESTED.
- Follow-up / status: first migration gates PASS. Keep live installed-app update/apply/recovery gate open; do not publish a release or install on the user's PC.


### 2026-12-30 — Real App #183 portable suite PASS after managed-test refactor
- Tester / environment: GitHub Actions Windows-latest; Real App #183 run `52719763458`; code commit `6d8a554311dd8cdc77e695b99ec045226f33302a`.
- Scenario: publish and run the standard portable `tests/app-test.ps1` after restoring it to the stable portable-only suite and moving managed-mode checks to a separate script.
- Result: PASS. Publish and full portable navigation/updater UI automation succeeded.
- Evidence / source: Real App #183 job completed successfully.
- Follow-up / status: Build #774 still needs to validate the focused managed-install UI probe and migration step; Build #761 still needs to finish its explicit D: data-folder assertion.


### 2026-12-30 — PR #26 Build #761 exact D: migration acceptance PASS
- Tester / environment: GitHub Actions Windows-latest; Build #761 run `52719223569`, job `163160482314`; companion Real App #183 run `52719763458`.
- Scenario: complete portable ZIP → MSI migration test with explicit D: assertions, profile preservation before and after managed startup, managed updater recognition, and local delta package integrity.
- Result: PASS. Build job completed all 14 steps, including artifact uploads; Real App #183 passed.
- Evidence:
  - MSI install exit code 0; install root `D:\\a\\_temp\\KOMOO-Velopack-Migration-Test\\managed-install`.
  - Required Velopack layout present: root `KOMOO.exe`, `Update.exe`, `current\\KOMOO.exe`, `current\\sq.version`.
  - Explicit D: assertions passed for both install root and existing data folder `D:\\KOMOO-Data`.
  - Existing `%APPDATA%\\KOMOO\\settings.json` and marker SHA-256 `C97B9186302B15AB09471FDD974675868FB4BA47CFDBA6358D6AF37AFA697D99` preserved immediately after MSI install and after managed app startup.
  - Managed UI PASS: Core update check enabled and migration action hidden.
  - Synthetic delta: 140,270 bytes vs 68,721,617-byte full package; reconstructed target SHA-256 `1F96527BBC6F17226216FB1AD5259346544C7A46639F728571FD8395D0F5AB4D` exactly matched the full target.
- Findings / limits: This closes MSI install, D: install/data paths, profile preservation, managed-mode recognition and delta package integrity. It still does not prove the installed KOMOO app downloads/applies the delta, restarts after update, or rolls back/recover after a failed update.
- Follow-up / status: Do not repeat these migration tests unless executable code changes. Next P0 is a separate live installed-app update/apply/restart/recovery test.


### 2026-12-30 — CI-only live installed-app update test implementation started
- Tester / environment: design and implementation review; hosted Windows runner only.
- Scenario: build separate test-only app variants 0.1.1/0.1.2 with a compile-time-only local Velopack source override; install v1 MSI, verify the installed app downloads the v1→v2 delta, applies it, restarts into v2, then use a v1-only local feed with `AllowVersionDowngrade` enabled in the test build to exercise manual downgrade/restart to v1.
- Result: implementation in progress; exact-head CI pending. The test source wraps `SimpleFileSource` and logs the exact asset file requested, so the test can distinguish delta download from full-package fallback.
- Evidence / source: `KOMOOEnableLocalUpdateTest` compile property, `CreateCoreUpdateManager`, `TracingUpdateSource`, and `tests/velopack-live-update.ps1`; workflow publishes two test variants and invokes the live update test from the migration harness.
- Follow-up / status: verify compile and the full update/downgrade path on Windows. Corrupted-package failure recovery and a user-facing production rollback control are still separate work; do not mark them complete from this test.


### 2026-12-30 — Real App #214 production build PASS with test-only updater hook present
- Tester / environment: GitHub Actions Windows-latest; Real App #214 run `52721713217`; code includes the compile-time-only local update source factory in MainWindow.
- Scenario: standard production (no test symbol) self-contained publish and `tests/app-test.ps1` portable navigation/updater UI.
- Result: PASS. The normal app build, which does not set `KOMOOEnableLocalUpdateTest`, published and passed the full portable app test. This confirms the default production path remains unaffected by the conditional test hook.
- Evidence / source: Real App #214 job steps 4–5 completed successfully.
- Follow-up / status: The separate test-symbol build and live local-feed update path still need the Build workflow to complete.


### 2026-12-30 — CI-only local update source compiles successfully
- Tester / environment: GitHub Actions Windows-latest; Build #812 run `52721713144`.
- Scenario: normal production publish followed by a second self-contained publish with `KOMOOEnableLocalUpdateTest=true`, compiling `SimpleFileSource`, `TracingUpdateSource`, and test-only downgrade options.
- Result: PASS for compilation/publish of the test-symbol variant (Build step 10 completed successfully). Core/Usage/component tests, uBOL probe, production publish, package listing and startup smoke also passed in this run; portable app UI step is still running.
- Evidence / source: Build #812 job `163168868638`, step 10.
- Follow-up / status: This does not yet exercise the local feed or installed-app update. The latest two-version live-update test is Build #832 and remains pending.


### 2026-12-30 — Exact-head live update/downgrade test run queued after process-restart correction
- Tester / environment: GitHub Actions Windows-latest; latest test-code commit `bccd9a3c749383974d34d77df1f109b35210c42b`.
- Scenario: use the corrected helper that waits for Velopack's automatic restart rather than launching a second root-stub instance; validate v1→v2 delta/apply/restart and v2→v1 downgrade.
- Result: PENDING. Build #834 (`52722738642`) and Real App #228 (`52722738635`) queued.
- Follow-up / status: Build #832 is an earlier run and does not include the latest process-restart helper correction. Only Build #834 can validate the current live-update test code.


### 2026-12-30 — Real App #228 production suite PASS; Build #834 live updater test running
- Tester / environment: GitHub Actions Windows-latest; Real App #228 run `52722738635`; Build #834 run `52722738642`.
- Scenario: standard production publish and portable UI suite; separate Build workflow compiles v1/v2 test variants and executes the local-feed installed-app update test.
- Result: Real App #228 PASS. Build #834 passed Core/Usage tests, manifest/package signing, live uBOL probe, production publish, both test-symbol v1/v2 publishes, package listing, startup smoke, and real-app UI automation; migration/live-update step 15 is currently running.
- Evidence / source: Real App #228 job completed; Build #834 job `163172309346` step 15 in progress.
- Follow-up / status: wait for Build #834 to report whether the installed app actually requested the delta asset, applied/restarted to v2, and downgraded/restarted to v1.


### 2026-12-30 — PR #27 download queue review fixes CI PASS
- Tester / environment: GitHub Actions Windows-latest; PR #27 merge test commit `a6df6380e3a3ec81d98607d61e0b547346bd66c7`.
- Scenario: download-engine tests, general Build workflow, and Real App portable UI automation for the stacked PR #27 over PR #19.
- Result: ALL PASS.
  - Download engine #8 run `52724097607`, job `163176889310`: all prior downloader tests plus new cancellation/Pause/CloseAsync, unexpected OCE, persistence failure, last-good-file preservation, and save retry tests passed.
  - Build #850 run `52724097603`, job `163176889749`: Core/Usage tests, publish, package listing, startup smoke and artifacts passed.
  - Real App #238 run `52724097615`, job `163176889457`: publish and portable app-test passed.
- Evidence / source: Download engine log ends with `ALL PASSED`; all three workflow jobs completed with conclusion `success`.
- Follow-up / status: PR #27 remains Draft and stacked on PR #19. The original PR #19 branch was not modified. Review the combined diff before accepting; the queue remains core-only and is not yet wired into the downloader UI.


### 2026-12-30 — Build #834 live-update harness locator failure; correction queued
- Tester / environment: GitHub Actions Windows-latest; Build #834 run `52722738642`, job `163172309346`.
- Scenario: v1/v2 test packages, MSI install/profile preservation, then open the installed app's updater window to start the live delta update.
- Result: PARTIAL. v1/v2 test builds compiled; MSI packages and 141,143-byte delta were generated; exact delta reconstruction passed; MSI installed on D:, profile marker preserved, and managed updater UI test passed. The new live-update script then timed out locating the updater top-level window before it could check/download/apply an update.
- Root cause: the helper relied on the WPF top-level window's AutomationId; the UIA root did not expose it reliably even though the window's title is stable (`KOMOO Updates` / Arabic equivalent).
- Correction: commit `844119af9dddc6c395a0549ed860935b67e196c3` makes the helper find the updater by process + window title, with AutomationId as a fallback.
- Follow-up / status: Build #863 (`52725034725`) is running the corrected script. This is a test-harness locator failure, not evidence that the app's update engine failed; no live update was attempted in Build #834.


### 2026-12-30 — Live updater window discovery hardened with Win32 enumeration
- Tester / environment: GitHub Actions Windows-latest; Build #863 (`52725034725`) is still running step 15; latest test-code commit `8edbca7a79d1d8a46964929b5955fb844b3765f2`.
- Scenario: avoid potentially blocking UIA root enumeration by using `EnumWindows` + `GetWindowThreadProcessId` to locate the app's updater and confirmation windows, then attach UI Automation to the discovered HWND.
- Result: correction committed; exact-head Build #873 (`52725756666`) queued. Build #863 remains in progress and uses the earlier title-filtered UIA-root lookup.
- Follow-up / status: only the native-enumeration Build #873 can validate this newest helper. The live delta apply/restart/downgrade gate remains unproven until a complete PASS.


### 2026-12-30 — Build #863 title-filtered UIA root lookup still timed out
- Tester / environment: GitHub Actions Windows-latest; Build #863 run `52725034725`, job `163180090066`.
- Scenario: retry live updater window discovery using process-filtered UIA root enumeration plus stable English/Arabic title matching.
- Result: FAIL in test harness, still before any update check/download/apply. MSI install, D: profile preservation, managed updater UI, v1/v2 package creation and exact 141,135-byte delta reconstruction all passed.
- Root cause: UIA root `FindAll(TreeScope.Children)` did not surface the updater window in this harness; title matching on those elements therefore never ran successfully.
- Correction: latest script replaces UIA-root enumeration with native Win32 `EnumWindows` + process ID filtering, then attaches UI Automation to the HWND.
- Follow-up / status: Build #873 (`52725756666`) is the first run testing native HWND discovery. No live update has yet been attempted successfully.


### 2026-12-30 — User merged PR #19 and PR #27; post-merge validation
- Merge events: PR #19 merged by repository owner at `2026-12-30T09:59:47Z`, merge commit `3544d86fefb244000c7b840002a68f8953a52206`; PR #27 merged by repository owner at `2026-12-30T10:00:20Z`, merge commit `9d78bd15f6d8ac21620649964ec2895cd3e9cb27`.
- Result on PR #19 merge commit: Download engine #9 (`52726297528`) PASS; Real App #268 (`52726297543`) PASS; Build #882 (`52726297611`) queued.
- Result on PR #27 merge commit / current main: Download engine #10 (`52726395142`), Real App #271 (`52726395202`), and Build #885 (`52726395191`) were in progress at the time of this snapshot.
- Scope: persisted DownloadQueue plus defensive cancellation and persistence error reporting are now in main. This does not include downloader UI wiring or end-user download UI acceptance.
- Follow-up / status: check all three post-merge runs before claiming the main-branch merge fully validated; do not reimplement the queue.


### 2026-12-30 — Build #873 native window discovery passed; delta-plan assertion failed
- Tester / environment: GitHub Actions Windows-latest; Build #873 run `52725756666`, job `163182514839`.
- Scenario: locate updater via native Win32 HWND enumeration, open updater, check the v1→v2 local feed, and assert the plan selects exactly one delta.
- Result: PARTIAL. The updater window was successfully located and the update check reached the plan assertion (unlike Builds #834/#863). The test then failed because the observed plan did not match the expected `downgrade=False; deltaCount=1`; the old script did not print the exact plan or installed package-cache inventory.
- What passed again: both test builds, MSI install on D:, profile preservation, managed UI, v1/v2 package creation and exact delta reconstruction (141,135 bytes).
- Correction: commit `86f670cae7225acad8af4ef93be8a73c82addf00` adds the exact plan line, source trace, local `.nupkg` cache inventory, and feed manifest to CI output when delta selection differs.
- Follow-up / status: next Build run must determine whether the base package is missing from the managed install cache or whether feed/plan metadata differs. No download/apply/restart has yet been attempted.


### 2026-12-30 — Main branch post-merge CI ALL PASS after PR #19 + #27
- Tester / environment: GitHub Actions Windows-latest; current main HEAD `9d78bd15f6d8ac21620649964ec2895cd3e9cb27`.
- Result: ALL PASS on the final main merge commit:
  - Download engine #10 run `52726395142`: PASS.
  - Real App #271 run `52726395202`: PASS.
  - Build #885 run `52726395191`: PASS (Core/Usage tests, production publish, package listing, startup smoke, artifact uploads; release job skipped as expected for a branch push).
- Earlier PR #19 merge commit `3544d86fefb244000c7b840002a68f8953a52206` also passed Download engine #9 (`52726297528`), Real App #268 (`52726297543`), and Build #882 (`52726297611`).
- Follow-up / status: PR #19/#27 download queue code is now in main and post-merge CI is green. It remains core-only; downloader UI wiring and end-user workflow tests are still required.


### 2026-12-30 — Build #910 diagnostic retest for missing delta selection
- Tester / environment: GitHub Actions Windows-latest; commit `86f670cae7225acad8af4ef93be8a73c82addf00`.
- Scenario: rerun the installed MSI v1→v2 update check after adding diagnostics for the actual `UpdateInfo` plan, local package cache, and release-feed manifest.
- Result: PENDING. Build #910 (`52727284545`) has passed Core/Usage and component signing tests and is currently in the live uBOL probe before the MSI migration step.
- Follow-up / status: inspect the emitted `base`, `deltaCount`, `.nupkg` cache inventory, and feed manifest. Do not claim delta download/apply until the source wrapper records the actual delta asset.


### 2026-12-30 — Build #52727517243: MSI migration and package preparation PASS; live UI activation PARTIAL/FAIL
- Tester / environment: GitHub Actions Windows-latest; Build run `52727517243`, job `163188423192`; tested commit `83e03023bae148207e29dc042396e653f8f34975`.
- Scenario: build three isolated versions, create MSI v1 install on D:, verify AppData/profile marker, then open the installed app updater to bootstrap v2, require a v2→v3 delta, and downgrade to v1.
- Result:
  - PASS: Core/Usage, component signing/payload tests, uBOL lifecycle probe, production publish, v1/v2/v3 test publishes, startup smoke and managed updater UI.
  - PASS: MSI installed under D:, existing AppData settings and D: data marker preserved; normal tab/navigation automation passed.
  - PASS: v2 and v3 delta packages generated and reconstructed byte-for-byte (141,136 bytes and 141,134 bytes respectively) against their 68.7 MB full packages.
  - PARTIAL: actual installed-app updater opened and correctly planned v1→v2 as a full-package bootstrap (`deltaCount=0; downgrade=False`), which is allowed for the first MSI handoff.
  - FAIL: test attempted `GetCurrentPattern(InvokePattern)` on a WebView2-hosted DOM updater control; UIA reported `Unsupported Pattern` before the download/apply/restart began. No live update was downloaded or applied.
- Root cause: WebView2 DOM controls expose AutomationIds but may not expose the UIA InvokePattern. The test harness incorrectly assumed every such control supports InvokePattern.
- Correction: commit `22db9b1777c3716f140e561a9d48e970772f2a70` uses `TryGetCurrentPattern` for Invoke/LegacyIAccessible, then focuses the element and sends Enter as the WebView2 keyboard activation fallback.
- Follow-up / status: exact-head Build retest is queued after this correction. No live apply/restart or downgrade PASS is claimed.


### 2026-12-30 — PR #31 Real App #52728852193: aria2 runtime PASS; Kick Chat UI discovery FAIL
- Tester / environment: GitHub Actions Windows-latest; Real App run `52728852193`, job `163192942588`; tested PR #31 head `4b54413f79cbee34177d7996fe5531a4be953d84`.
- Scenario: publish app, download/verify pinned aria2 1.37.0 runtime, run the real app UI suite including browser navigation, updater UI, Kick Chat, and Download Manager.
- Result:
  - PASS: pinned aria2 archive hash verification and `aria2c.exe --version` reported 1.37.0.
  - PASS: app startup, tabs, restart, navigation, updater UI, and component feed status.
  - FAIL: test clicked the Kick Chat toolbar button but did not discover a Kick Chat top-level window within the timeout; only the main `KOMOO 1.0.0` window was reported. This run predates the latest app-side lifecycle logging commit, so it cannot distinguish a missing click event from a window creation/display failure.
  - Download Manager UI checks were not reached because Kick Chat is tested first.
- Correction / follow-up: latest combined PR #31 head adds logs for toolbar request, constructor, Show(), Loaded, and Closed, and includes diagnostics in the UI-test failure message. Exact-head Build #52729297334 is queued.
- No claim that Kick Chat or Download Manager UI passed yet.


### 2026-12-30 — PR #31 Download Engine #52728852266 PASS (previous combined head)
- Tester / environment: GitHub Actions Windows-latest; run `52728852266`, job `163192944402`; tested PR #31 head `4b54413f79cbee34177d7996fe5531a4be953d84`.
- Scenario: retrieve official aria2 1.37.0 for the engine test, then run the full persistent queue + aria2 integration test program.
- Result: PASS. Runtime retrieval succeeded and `tests/Komoo.Downloads.Tests` completed successfully.
- Evidence: all workflow steps, including the download-engine test command, concluded success.
- Follow-up: the queue/engine source did not change after this head; exact-head Build #52729297334 will compile and test the combined UI. The latest close-handler change is UI lifecycle code and still needs combined Build validation.


### 2026-12-30 — Build #52730155142: updater plan PASS; fallback type load failed before download
- Tester / environment: GitHub Actions Windows-latest; Build run `52730155142`, job `163197346276`; tested commit `22db9b1777c3716f140e561a9d48e970772f2a70`.
- Scenario: rerun the three-version MSI/bootstrap/delta/downgrade acceptance after the WebView2 UIA activation fix.
- Result:
  - PASS: all core, usage, signing, uBOL, publish, v1/v2/v3 package, delta reconstruction, MSI D: install, profile preservation, and managed updater UI steps.
  - PASS: updater CheckCoreUpdate and InstallCoreUpdate controls were activated using UIA InvokePattern; the observed v1→v2 plan correctly chose a full bootstrap package with `deltaCount=0`.
  - FAIL: after invoking InstallCoreUpdate, the PowerShell fallback attempted to resolve `System.Windows.Automation.LegacyIAccessiblePattern`, which is unavailable in the runner's UIAutomation assemblies. The failure occurred before confirmation/download/apply.
- Correction: commit `11eac5db8e121dd19bc1ce9776426b246603274a` removes the unavailable LegacyIAccessible type; the fallback now focuses the exact element and sends Enter if InvokePattern is absent.
- Follow-up: Build #52731348938 is running the corrected exact-head test. No live package download/apply/restart has passed yet.


### 2026-12-30 — PR #31 Build #52730543011: compile failure in Kick diagnostics; fixed
- Tester / environment: GitHub Actions Windows-latest; Build run `52730543011`, job `163198683926`; tested PR #31 head `e778b8c4112dc01c32ca6432cde704baa64bd84e`.
- Scenario: combined Kick Chat + Download Manager Build, including Core/Usage tests, component signing/payload tests and live uBOL probe.
- Result: Core, Usage, component signing and payload tests passed. The WebView2 uBOL probe failed at compile time because diagnostic code referenced `KickChatWindow.IsSourceInitialized`, which is not a WPF Window property. No publish or app UI tests ran.
- Correction: commit `4160b6d8b2d79f30e37fcd6153cdc3cdeb27defd` removes that unsupported diagnostic property and retains the visible-state log.
- Follow-up: exact-head Build #52731571604 is queued. This is a compile fix; no Kick Chat or Download Manager UI PASS is claimed.


### 2026-12-30 — PR #23 Build #52731074479 PASS: local component inventory core/UI
- Tester / environment: GitHub Actions Windows-latest; Build run `52731074479`, job `163200504357`; tested PR #23 head `7c4bb008f114000edd9680be7b159678c231fc99`.
- Scenario: compile and test the integrated candidate after adding local installed-component inventory and offline management controls.
- Result: ALL PASS — Core tests (including inventory visibility and disabled-state retention), Usage tests, component manifest signing, repository component packaging/signing, live uBOL lifecycle probe, production publish, package listing, startup smoke, and real-app navigation/updater UI.
- Evidence: all 15 build steps succeeded. Component-release and public-release jobs were correctly skipped for a pull-request build.
- Follow-up: PR #31 contains the same local inventory code plus UI fixtures to assert the friendly uBlock Origin Lite label and local disable/rollback controls in the combined app test. Exact-head Build #52732142555 is queued.


### 2026-12-30 — PR #26 — Real MSI migration, delta apply/restart, and manual rollback — PASS
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: run 52736194282, tested commit b64a86baf46b07a5b384e44072d37c040ae63915; Windows x64, Velopack 1.2.161, isolated D: install root, portable source profile in D:\KOMOO-Data.
- Scenario: Install the v1 MSI, verify managed install and preserved AppData settings/data marker, run the installed app, bootstrap to v2, update from v2 to v3 through a real downloaded delta, restart, then manually downgrade to v1 and restart.
- Result: PASS. Build workflow completed successfully. MSI install exit code 0; settings and D:\KOMOO-Data marker preserved. Initial v1-to-v2 migration correctly used the full package because the MSI bootstrap did not have a cached base nupkg. The subsequent v2-to-v3 update selected exactly one delta: 141,136 bytes versus a 68,722,186-byte full package; the installed app downloaded, applied, restarted, and reached v3. Manual downgrade to v1 also completed and restarted successfully.
- Evidence / source: workflow run 52736194282; migration result JSON in the run log. v2 and v3 delta packages reconstructed byte-for-byte to the expected full package SHA-256 values.
- Findings / defects: UI automation required a native mouse fallback for WebView2 controls without a focusable UIA node. This was included in the successful run. A later parallel run 52736179891 failed at PowerShell parse time before the live update stage; diagnostic interpolation was simplified in follow-up commit cc5ab41471e92254695be445b8ccd656812c63ba.
- Follow-up / status: The successful run proves managed MSI bootstrap, real delta apply/restart, and manual downgrade. Retest the latest branch head cc5ab41471e92254695be445b8ccd656812c63ba. Failed/corrupt-package recovery remains NOT TESTED. Production signed component feed remains blocked until its public key, Actions private-key secret, and signed feed are configured.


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


### 2026-12-30 — PR #26 exact-head managed MSI migration and updater acceptance — PASS
- Tester: GitHub Actions Windows runner; source head `1a4b52063911225b09c0df087c2bc66497892b33`.
- Build run: `52741823114` (job `163236667785`) — PASS. Real App run: `52741823033` (job `163236667072`) — PASS.
- Managed-install UI acceptance: PASS. The installed MSI was discovered as a managed install; the Core updater controls were enabled and the Components feed status was visible. The earlier timeout at `tests/managed-install-ui.ps1:18` is not reproduced on this exact head.
- Data preservation: PASS. Existing AppData settings and the `D:\\KOMOO-Data` marker were preserved after MSI install and managed-app startup.
- Bootstrap behavior: PASS. Initial MSI install bootstrapped v1→v2 using the full package as expected when no delta base was cached.
- Delta behavior: PASS. Installed v2→v3 update downloaded/applied a 141,141-byte delta instead of a 68,726,277-byte full package, restarted, and reached v3. Both delta reconstructions matched target full-package SHA-256 (v2 delta 141,144 bytes; v3 delta 141,141 bytes).
- Recovery: PASS for explicit manual downgrade v3→v1 followed by restart. Corrupted/failed-package recovery remains NOT TESTED; a production user-facing rollback control remains separate work.
- Evidence: workflow logs for Build run `52741823114`; migration result recorded `managedInstallUi=PASS`, `profilePreservation=PASS`, `deltaGenerationAndReconstruction=PASS`, `actualInstalledAppBootstrapAndSecondDeltaApplyRestart=PASS`, `manualDowngradeRecovery=PASS`, `failedUpdateRecovery=NOT TESTED`.
- Follow-up: retain the fail-closed component signing/feed gate; integrate this validated migration path with the final PR #23 + PR #32 candidate and rerun the integrated acceptance suite. No release, merge, or user-PC install is claimed.


### 2026-12-30 — PR #32 — Download Manager / standalone Kick Chat removal — first exact-head CI result
- Tester / reviewer: GitHub Actions Windows runner.
- Environment / conditions: Windows-latest; PR #32 head 850dc9588623dcfe20f08cd7b38365895dbb5f7b; aria2 1.37.0 downloaded from the official upstream release and archive SHA-256 verified by workflow.
- Scenario: Build/startup smoke, real-app navigation/updater UI, aria2 runtime verification, persistent Download Manager UI, and download engine tests.
- Result: PARTIAL. Download engine tests PASS (run 52730547588). Build run 52730547591 and Real app run 52730547571 FAIL at the same test assertion: the app printed `aria2 version 1.37.0`, but the PowerShell assertion rejected it.
- Evidence / source: workflow logs for runs 52730547591, 52730547571, 52730547588.
- Findings / defects: This was a brittle test assertion / native-command exit-code capture issue, not evidence that aria2 failed to start. The UI had already passed home, tab lifecycle, restart/session, and updater modal checks before the assertion.
- Follow-up / status: Fixed in commit b97185a765eb6a6a6a1c43fc71c17d3cc25c3880 by capturing `$LASTEXITCODE` immediately and comparing the trimmed exact version string. Retest is pending on later PR #32 head; original failure retained.

### 2026-12-30 — PR #32 — Kick Augmenter scope correction and local playback-memory bridge
- Tester / reviewer: ChatGPT code review; GitHub Actions exact-head checks pending.
- Environment / conditions: Branch `chatgpt/remove-separate-kick-chat`; current code head at time of entry d0aadee8770ba8b5d84354c77d99c0016a26fa9c, with documentation commits following.
- Scenario: Static review of WebView2 injection, Kick-only origin guard, channel/VOD route filtering, local JSON persistence, safe message parsing, and JS syntax validation added to the real-app test script.
- Result: NOT TESTED by CI yet; exact-head Build run 52735039276 and earlier related Real app / Download engine checks were queued/in progress at last check.
- Evidence / source: `src/Komoo.App/KickPlaybackMemory.cs`, `src/Komoo.App/MainWindow.cs`, `tests/app-test.ps1`, `docs/KICK_EXTENSION_INTEGRATION.md`.
- Historical finding from the initial playback-memory snapshot (before later PR #32 commits): stores per-channel volume and per-VOD position/playback rate; quality memory and reward monitoring were not yet implemented at that SHA. Later PR #32 entries below supersede that feature-status statement. No cookies, chat messages, page content, or network calls are included in the injected script.
- Follow-up / status: Await exact-head CI; then add automated storage/restore tests and continue Kick Monitor. No user-PC test, merge, or release.


## 2026-12-30 — PR #32 active-tab Kick Monitor refinement
- Change: Kick reward-dialog monitoring is now enabled only in the selected browser tab; toolbar preference changes are propagated to every open WebView.
- Added static test in `tests/app-test.ps1` to reject an implementation that leaves reward monitoring enabled in background tabs.
- Status: awaiting exact-head Windows Build and Real app test. Not live-tested against Kick; no user-PC acceptance claimed.


## 2026-12-30 — Kick VOD Undo and downloader progress UI (PR #32)
- Added a 10-second VOD resume Undo control and static test asserting it restores the previous currentTime.
- Reward-popup daily guard now uses profile localStorage rather than tab-local sessionStorage; static test checks the shared marker and UTC date.
- Download Manager now displays a per-item progress bar and aria2 segmented connection count; static test checks both UI elements are present.
- Status: exact-head Build, Real app, and Download engine tests pending. Live Kick behavior remains unverified.

## 2026-12-30 — aria2 source archive packaging test (PR #32)
- Build and Real app workflows now fetch official aria2 1.37.0 source tarball and verify SHA-256 `8e7021c6d5e8f8240c9cc19482e0c8589540836747744724d86bf8af5a21f0e8`.
- Real app test asserts the source archive exists beside the packaged aria2 executable and independently verifies its checksum.
- Status: pending exact-head Windows CI; source/license obligations for any statically bundled third-party libraries still require release review.


## 2026-12-30 — remove obsolete standalone Kick Chat implementation (PR #32)
- Removed KickChatPanel, Pusher service/resolver/message parser, PusherClient package reference, third-party PusherClient notices, live chat probe project/workflow, and obsolete chat parser/resolver tests.
- Added no replacement chat UI or transport; native Kick chat remains in the WebView2 Kick page.
- Historical correction at the earlier reviewed SHA: quality memory was not implemented at that point. Superseded by the later PR #32 Node behavior-tested implementation; exact-head CI and live Kick validation remain required.
- Awaiting exact-head Windows Build and remaining CI checks.


## 2026-12-30 — Download Manager failure reason visibility
- Added Arabic/English outcome labels for `FileExists`, `DifferentSource`, `DiskFull`, `CannotResume`, `NotFound`, `Busy`, and `EngineMissing`.
- Failed rows show the specific outcome after the state label. Completed and paused rows do not show redundant outcome text.
- Static acceptance guard checks the UI source exposes progress bars, connection count, and representative actionable failures. Exact-head CI pending.


## 2026-12-30 — Kick quality memory and VOD resume behavior (PR #32)
- Added per-channel quality preference using a KOMOO-namespaced key in the WebView2 profile and Kick's native `sessionStorage.stream_quality` key. Only trusted native `menuitemradio` clicks are accepted; selecting Auto removes the override.
- Added Node VM behavior tests for channel isolation, restoring a previous channel's quality, preserving the value when Kick clears/removes its key, Auto handoff, and ignoring synthetic clicks.
- VOD resume now has a 10-second Undo affordance; existing static acceptance guard checks that it restores the previous playhead.
- Status: source and tests added; exact-head Windows CI and live Kick validation still pending. Do not call the feature complete until both pass.


## 2026-12-30 — Network Usage Monitor WebView2 integration (PR #32)
- Core tests cover same CDP request ID in separate tabs, response-host normalization, cache exclusion, failed request cleanup, and tab-close cleanup.
- WPF adapter subscribes to five CDP Network events per CoreWebView2 and stores only host/byte totals. No full URLs, query strings, headers, cookies, or request bodies are persisted.
- Real-app UI test opens the Usage Monitor and verifies its clear-history control.
- Status: exact-head Build / Usage tests / Real App pending. Controlled local HTTP payload and redirect/cache acceptance remains open.


## 2026-12-30 — uKick-derived KOMOO Kick Tools package and WebView2 probe (PR #32)
- Pinned upstream uKick 4.0.0.0 source commit: `1f8549494986ee0d1f548dda85ad6c0e45c004cb`, Apache-2.0. The source license and attribution are included in `release/third-party/uKick-APACHE-2.0.txt` and `release/third-party/uKick-NOTICE.txt`.
- `tools/KickExtension/Build-KickTools.ps1` clones the exact commit, packages the extension, restricts host access/content matches/web-accessible resources to HTTPS Kick domains, removes background/options/popup/native-messaging/alarms/remote-list surfaces, disables TV redirection and uKick auto-quality, and raises the DOM observer debounce to 100ms. It validates required chat/player modules and logs exact package size (expected roughly 0.37 MiB).
- Real-app acceptance checks package license/notice, sanitized manifest and feature files, then exercises the `K+` toolbar toggle to disable and re-enable the WebView2 extension.
- `tests/Komoo.AdBlockProbe` now installs a test copy with a loopback-only test host, navigates three local pages, and checks that uKick's web-accessible modules inject the expected style marker while enabled, stop while disabled, and return when re-enabled.
- Status: these package/runtime/probe changes are committed, but exact-head Windows execution is still pending. The last full CI pass was on earlier code head `7d99189`; do not treat it as validation for this new extension integration. Live Kick validation also remains open.


## 2026-12-30 — code-equivalent current-head Real App validation
- Real App workflow run `52744217430` passed on CI branch commit `91d4d4c07ab5f9ad28a07503bb815620684043a5`, which contains the current PR #32 source tree plus a test-only comment in `tests/app-test.ps1`.
- The run successfully published the app, packaged and verified aria2 source, installed/enabled KOMOO Kick Tools in WebView2, disabled/re-enabled it through the `K+` toolbar, opened/closed the Network Usage Monitor, and passed Download Manager queue persistence/UI checks.
- Kick playback Node behavior tests, active-tab reward-monitor guard, VOD Undo, and updater UI checks also passed.
- This validates the app package/runtime toggle on code-equivalent source, but does not prove the Kick Tools content script executes on a page. The separate Build workflow's loopback content-script probe is still running; do not claim the full extension probe passed until its run completes.


## 2026-12-30 — current Kick Tools code-equivalent Windows CI PASS
- CI branch `claude/ci-kick-tools-fix-9365` ran commit `10031372af3c09dd70b6b40f0e0f8fad68814e8a`, which is PR #32 head `9365bf2ca073b041f400e529554ca25b6c5b696b` plus a test-only comment in `tests/app-test.ps1`.
- Build run `52744739177` — **PASS**. Core tests and Usage tests passed; component manifest/package signing probes passed; uBlock runtime probe passed; KOMOO Kick Tools package builder passed at **391,987 bytes**; WebView2 loopback probe passed content-script + module injection, disable, and re-enable; `dotnet publish`, aria2/source packaging, smoke test, and real-app navigation/updater UI passed.
- Real App run `52744739184` — **PASS**. Verified bundled Apache-licensed Kick Tools package is sanitized and enabled, `K+` toolbar disable/re-enable, Usage Monitor UI/clear-history action, Download Manager valid/invalid URL handling, pause/resume/remove, queue persistence after manager close/reopen, Kick playback tests, reward-monitor active-tab guard, VOD Undo, and updater UI.
- The earlier Download Engine run `52740423032` also passed on head `7d99189`; no DownloadQueue/Aria2Downloader core changes were made after that run. Current Real App tests also revalidated the queue UI/persistence.
- Result: the new Kick Tools extension integration is now validated in the Windows WebView2 runtime on code-equivalent current PR #32 source. Live Kick account/page validation remains outstanding. No merge, release, or user-PC installation.


### 2026-12-30 — PR #37 integrated managed updater + uBOL lifecycle — exact-head CI
- Tester: GitHub Actions Windows runners.
- Environment / conditions: PR #37 combined candidate, exact code head `8f66ed21597b9de3981ed6711419e6c1ee0711e2`.
- Scenario: full Windows Build and Real App acceptance, including component package/signature checks, live WebView2 uBOL enable/disable/update/rollback probe, managed MSI migration, D: data/profile preservation, delta reconstruction/apply/restart, and manual downgrade/restart.
- Result: PASS — Build run `52837226655`; Real App run `52837226928`.
- Findings / defects: previous failures in managed tool path, persistent Download Manager queue assertions, and launcher-stub process tracking were resolved in earlier exact-head fixes. This exact-head run completed the MSI acceptance step successfully and the live uBOL lifecycle probe passed.
- Follow-up / status: no user-PC install, production signed feed, live Kick account validation, or corrupt-package recovery is claimed. New fullscreen airspace regression coverage was added after this tested head and is awaiting its own CI.

### 2026-12-30 — PR #37 fullscreen exit control — root-cause fix and regression test queued
- Tester / reviewer: ChatGPT code review; GitHub Actions Windows runner.
- Environment / conditions: root-cause fix commit `89bb220aed7bea35244b306c0e002b30457781d7`; regression-test commit `57d691565cad54445239c7110d3c6d812f78ce48`.
- Scenario: enter immersive fullscreen, reveal the toolbar, verify the exit button is actually hit-testable above WebView2 content, click it, and verify normal chrome returns.
- Result: PENDING at register time. Earlier isolated real-app run `52838307354` passed the same fix on branch `claude/ux-fixes`; PR #37 now contains the ported fix and test, with exact-head Build/Real App runs `52839088719`, `52839084891`, and `52839084874` queued/in progress.
- Findings / defects: prior Grid-row relocation did not fix the defect. The actual cause was WebView2's native child HWND occluding WPF overlays (airspace). The exit button is now a child of the toolbar DockPanel, not a floating overlay.
- Follow-up / status: do not mark PR #37 fullscreen fixed until the exact PR #37 regression-test commit passes Real App and Build.


### 2026-12-30 — PR #37 fullscreen airspace regression — Real App retest
- Tester: GitHub Actions Windows Real App runner.
- Environment / conditions: integrated PR #37 code/test head `57d691565cad54445239c7110d3c6d812f78ce48`; later docs-only head `87120d50af8040f2708bc753e80abdf4c0ce1c30`.
- Scenario: enter immersive fullscreen, reveal toolbar, hit-test the exit button against the actual on-screen WebView2 content, invoke it, and verify normal chrome returns.
- Result: PASS — Real App run `52839088423` passed on exact code/test head `57d6915`; Real App run `52839423344` also passed on later docs-only head `87120d5`. Build run `52839088719` remains in progress on `57d6915`; Build run `52839423343` was pending at last check.
- Findings / defects: the old WPF overlay was occluded by the WebView2 native child HWND. Moving the button into the toolbar DockPanel solved the hit-testing failure; the actual click and exit path now pass in real-app automation.
- Follow-up / status: mark the fullscreen fix Real-App-verified, but not fully exact-head green until Build completes. User-PC acceptance remains outstanding.


### 2026-12-31 — PR #38 queue recovery and component ZIP hardening — exact-head validation pending
- Review scope: compared the DownloadQueue repair and component archive extraction guards against the existing PR #37 base and prior test register. Duplicate/empty DownloadItem ID normalization was not present in the queue loader; existing tests covered restart persistence but not duplicate IDs or Guid.Empty. A regression test already covered ZIP path traversal, but no direct symbolic-link rejection test was present.
- Queue change: after loading persisted entries, regenerate empty/duplicate IDs before any resume operation and normalize stale Running/Queued states to Paused. Added a second-restart assertion proving repaired IDs were saved by CloseAsync and remain unique.
- Archive change: replace additive expanded-size checks with subtraction-based bounds to avoid overflow-prone accounting.
- Archive regression: added a ZIP symbolic-link entry test that requires rejection before component activation. Existing path-traversal test remains unchanged and continues to cover the previously implemented traversal guard.
- Result: source changes committed on PR #38 head facf5f1b5e52697b44f9959f33dcf7e042a40890. Build run 52852857507, Download Engine run 52852857614, and Real App run 52852857558 are pending. Earlier runs on intermediate heads were cancelled by newer commits and are not counted as validation.
- Follow-up: do not mark this group green until all three workflows pass on the exact head. PR #38 remains stacked on PR #37 and is not merged into main.


### 2026-12-31 — Additional component ZIP path validation gap found
- Re-review of the existing Windows reserved-name check found that it rejected CON/PRN/AUX/NUL and COM1–9/LPT1–9, but did not cover the Windows superscript aliases COM¹/²/³ and LPT¹/²/³ or CONIN$/CONOUT$. The existing downloader filename validator is broader, but its coverage did not automatically protect component ZIP extraction.
- Expanded the ZIP segment guard to cover those reserved aliases and added a signed-package regression test using COM¹.txt. The already-added symbolic-link test and the pre-existing traversal test remain in place.
- Exact current PR #38 code/test head: 11514eec0c2361af198c1c48f6b781550d1fb463. This is a new change after the previous CI submission; all earlier queued/cancelled workflow results are stale for this head. Await a fresh exact-head Build, Download Engine, and Real App run before marking it passed.
