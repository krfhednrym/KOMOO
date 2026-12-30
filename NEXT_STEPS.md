# التالي (محدّث 2026-12-30 08:45 — Claude)
1. (تمت المراجعة، النتائج في AI log) إعادة اختبار PR #17 بعد إصلاح ChatGPT للمشاكل الأربعة.
2. (يبنيه ChatGPT داخل PR #17 — لا تكرره) حجب الإعلانات كأول مكوّن موقّع `adblock` (uBOL 2026.1228.1533، SHA-256 DF2DA56B58A3322DF722771CAAD81FDF334A482F44254F9F010956D978A7DAF0، GPL-3.0) بعد ثبات واجهة المكوّنات. EnableAsync/RemoveAsync، بدون الكتابة فوق الملفات.
3. بعد تحرير MainWindow: تركيب KickChatPanel (SetLanguage + DisposeAsync)، ثم زر حجب الإعلانات.
4. واجهة التحميل (Aria2Downloader) وتضمين aria2c 1.37.0 كمكوّن مع رخصته وSHA-256.
5. واجهة مراقبة الاستهلاك حسب docs/USAGE_MONITOR_INTEGRATION.md.
6. لا نشر نسخة ولا طلب اختبار من المستخدم قبل اكتمال التحديث من داخل البرنامج.

---

# Next steps

The project uses non-blocking progress: never wait idle for a pending test. Continue independent work and process each result when it arrives. See `docs/TESTING_REGISTER.md`.

## Active review / implementation
1. **Integrated PR #8 — browser/fullscreen/migration/update batch:** head 44b4e1e4560f8e1d8e1a89006d41080237852ed2 passed complete Windows CI run 52652222422 (tests, publish, package listing, startup smoke, artifact uploads). GitHub reports clean/mergeable. Await Claude review before merging; no user test until integrated release.
2. Data-folder migration safety is included in integrated PR #8; old PR #7 is superseded. Close #6/#7/#9 only after PR #8 review/merge; do not merge them separately.
3. Updater diagnostics are included in integrated PR #8. Do not force delta use; explain the user's earlier ~65 MB observation only after an installed-release log confirms what happened.
4. M3 browser-state and MainWindow tab integration are in PR #8. Verify integrated build, startup/session restore, multi-tab lifecycle, and bookmark UI; actual WebView2 suspension remains deferred.
5. After integrated PR #8 passes CI, review it and request Claude's final integration review. Then continue actual WebView2 memory suspension only after runtime media/audio/download detection is reliable. Never suspend active, pinned, protected, audible, media-playing, or downloading tabs.
6. Review and reconcile PR branches against current main; resolve conflicts without force-pushing. Close superseded duplicate PR #2 only after PR #7 is safely merged.
7. Once the agreed batch is complete and CI passes, prepare the next integrated release (version increment and MSI/portable assets verification). Only then ask the user for one hands-on test cycle and record all feedback.

## Parallel Claude work (2026-12-30)
- PR #10 M5 usage core CI passed; review issue sent to Claude: valid JSON with null Days/Lifetime must not leave UsageLedger.CanSave=true.
- PR #11 uBlock Origin Lite WebView2 probe passed its dedicated CI workflow; app integration is still pending.
- Claude owns branch `claude/downloader` and its new Downloads source/tests/workflow. ChatGPT must not edit those paths.

## Later roadmap
- M4: Kick module + player; guest live stream with chat.
- M5: TubeSize-inspired per-site/per-tab data monitor; clearly separate measured bytes from estimates.
- M6: downloader with pause/resume across restart.
- M7: passwords/privacy with encrypted local secrets.
- M8: subtitles and translation.
- M9: video upscaling/interpolation with measured GTX 1650 Ti benchmarks.

## Build / release
- CI: `dotnet run --project tests/Komoo.Tests`, Windows publish, package listing, startup smoke test.
- Release: update `VERSION` and merge the approved integrated batch to `main` (.github/workflows/build.yml).
- Never claim the user's device or real Kick playback was tested by cloud CI.


## Additional parallel work (2026-12-30)
- M4 Kick integration research is complete in docs/KICK_INTEGRATION_RESEARCH.md. No dependency is selected; use official API for documented actions and evaluate a small isolated read-only realtime chat transport before implementation.
- M5 WebView2 integration plan is in docs/USAGE_MONITOR_INTEGRATION.md. Wait for Claude to fix/review PR #10 UsageLedger schema, File.Exists, Clear dedupe and nested dictionary handling; then build the separate per-tab NetworkUsageTracker and UI.
- Downloader engine comparison is in docs/DOWNLOAD_ENGINE_COMPARISON.md. Keep aria2 1.37.0 for the lightweight MVP unless Claude's pause/resume reliability test justifies a separate aria2-next prototype. Do not silently replace the state model.
- PR #12 review items: graceful pause/control-file durability, stronger resumed-range assertion, and cancellation race around Process.Kill. Do not wire into UI/package until these are addressed or explicitly deferred.
- PR #8 merged as 299de8c3267288a10a00468c85a9568c6c74c22e after final head 82d869d23d94d254378e34ae7e03ca1d49a0fbca passed complete Windows CI run 52655195349. Main push build 52655458758 is in progress. Memory reclamation is best effort and must be measured on the target PC after release.


## 2026-12-30 — Next after PR #8 merge
1. PR #8 is merged as 299de8c3267288a10a00468c85a9568c6c74c22e. Claude can now start the previously deferred ad-block integration in MainWindow.cs on a separate claude branch; ChatGPT will not edit MainWindow while Claude owns that integration.
2. Review Claude's PR #10 (UsageLedger/HLS estimator) for schema integrity, path handling, and deduplication before merge. ChatGPT's separate NetworkUsageTracker/UI work must wait until PR #10 is merged, then use separate files/adapters.
3. Review PR #12 segmented aria2 downloader for pause/resume durability, resumed-range verification, and cancellation races before any UI integration.
4. Continue M4 Kick work in separate src/Komoo.Core/Kick/* and tests/Komoo.Kick.Tests/* files; do not touch Claude-owned UsageLedger or MainWindow files while his ad-block integration is active.
5. Do not ask the user for incremental tests. Build one integrated release candidate and then request a single user validation pass.


## Post-merge coordination
- PR #8 is merged; PRs #2/#4/#6/#7/#9 are closed as superseded.
- Claude may now integrate uBlock Origin Lite into MainWindow on a separate branch; ChatGPT will avoid MainWindow during that work.
- ChatGPT owns M4 Kick prototype files only after declaring a separate branch in the collaboration log. Claude retains UsageLedger/HLS files and tests until PR #10 review findings are fixed.

- PR #13 M4 Kick chat core prototype is open; Windows CI run 52656781890 is in progress. Review the publish-size delta and dependency tree before deciding whether to keep full KickLib 1.16.1 or switch to the smaller KickLib.Client source subset.

- PR #13 now uses direct PusherClient 2.2.1 instead of full KickLib (rejected due Puppeteer dependencies and +3.7 MB output); latest Windows CI run 52657635135 is queued. Measure artifact-size delta and inspect dependencies before merge.

- PR #13 merged as 252c1a3f248f962076cb0630d0b3a60eb7f72ddd. Core type `Komoo.Core.Kick.KickChatService` is ready for MainWindow integration; Claude owns MainWindow and should wire the chat panel after his ad-block integration. ChatGPT will not touch MainWindow. Live Pusher TLS/reconnect validation on Windows 10 remains a pre-release requirement.

- Main push run 52657987678 passed all build/test/publish/smoke/artifact steps after PR #13; release was skipped because VERSION was unchanged. Continue M5/M6 fixes and adblock/Kick UI integration; no user testing yet.

- PR #15 merged as 6c196c94dffe88db478845227d5b679d64700f7b (includes PR #14). Live Kick Pusher smoke run 52658840693 passed: chatroom 668, all three channels subscribed, 15 messages/10s, no content logged. Main Build run 52658840618 passed. Claude can now wire Komoo.Core.Kick.KickChatService into MainWindow after ad-block integration; ChatGPT will not touch MainWindow. Still need Windows 10 user-PC validation at integrated release.

- PR #16 merged as a131ac2d48dc84e48d6e80cf7475b737c0769899. Reusable `Komoo.App.Controls.KickChatPanel` is ready in main. Claude should place it in MainWindow after ad-block integration and call SetLanguage/DisposeAsync. ChatGPT did not touch MainWindow. The control compiles but has not been visually instantiated yet; test only in the integrated release.






Next steps

The project uses non-blocking progress: never wait idle for a pending test. Continue independent work and process each result when it arrives. See `docs/TESTING_REGISTER.md`.

## Active review / implementation
1. **Integrated PR #8 — browser/fullscreen/migration/update batch:** head 44b4e1e4560f8e1d8e1a89006d41080237852ed2 passed complete Windows CI run 52652222422 (tests, publish, package listing, startup smoke, artifact uploads). GitHub reports clean/mergeable. Await Claude review before merging; no user test until integrated release.
2. Data-folder migration safety is included in integrated PR #8; old PR #7 is superseded. Close #6/#7/#9 only after PR #8 review/merge; do not merge them separately.
3. Updater diagnostics are included in integrated PR #8. Do not force delta use; explain the user's earlier ~65 MB observation only after an installed-release log confirms what happened.
4. M3 browser-state and MainWindow tab integration are in PR #8. Verify integrated build, startup/session restore, multi-tab lifecycle, and bookmark UI; actual WebView2 suspension remains deferred.
5. After integrated PR #8 passes CI, review it and request Claude's final integration review. Then continue actual WebView2 memory suspension only after runtime media/audio/download detection is reliable. Never suspend active, pinned, protected, audible, media-playing, or downloading tabs.
6. Review and reconcile PR branches against current main; resolve conflicts without force-pushing. Close superseded duplicate PR #2 only after PR #7 is safely merged.
7. Once the agreed batch is complete and CI passes, prepare the next integrated release (version increment and MSI/portable assets verification). Only then ask the user for one hands-on test cycle and record all feedback.

## Parallel Claude work (2026-12-30)
- PR #10 M5 usage core CI passed; review issue sent to Claude: valid JSON with null Days/Lifetime must not leave UsageLedger.CanSave=true.
- PR #11 uBlock Origin Lite WebView2 probe passed its dedicated CI workflow; app integration is still pending.
- Claude owns branch `claude/downloader` and its new Downloads source/tests/workflow. ChatGPT must not edit those paths.

## Later roadmap
- M4: Kick module + player; guest live stream with chat.
- M5: TubeSize-inspired per-site/per-tab data monitor; clearly separate measured bytes from estimates.
- M6: downloader with pause/resume across restart.
- M7: passwords/privacy with encrypted local secrets.
- M8: subtitles and translation.
- M9: video upscaling/interpolation with measured GTX 1650 Ti benchmarks.

## Build / release
- CI: `dotnet run --project tests/Komoo.Tests`, Windows publish, package listing, startup smoke test.
- Release: update `VERSION` and merge the approved integrated batch to `main` (.github/workflows/build.yml).
- Never claim the user's device or real Kick playback was tested by cloud CI.


## Additional parallel work (2026-12-30)
- M4 Kick integration research is complete in docs/KICK_INTEGRATION_RESEARCH.md. No dependency is selected; use official API for documented actions and evaluate a small isolated read-only realtime chat transport before implementation.
- M5 WebView2 integration plan is in docs/USAGE_MONITOR_INTEGRATION.md. Wait for Claude to fix/review PR #10 UsageLedger schema, File.Exists, Clear dedupe and nested dictionary handling; then build the separate per-tab NetworkUsageTracker and UI.
- Downloader engine comparison is in docs/DOWNLOAD_ENGINE_COMPARISON.md. Keep aria2 1.37.0 for the lightweight MVP unless Claude's pause/resume reliability test justifies a separate aria2-next prototype. Do not silently replace the state model.
- PR #12 review items: graceful pause/control-file durability, stronger resumed-range assertion, and cancellation race around Process.Kill. Do not wire into UI/package until these are addressed or explicitly deferred.
- PR #8 merged as 299de8c3267288a10a00468c85a9568c6c74c22e after final head 82d869d23d94d254378e34ae7e03ca1d49a0fbca passed complete Windows CI run 52655195349. Main push build 52655458758 is in progress. Memory reclamation is best effort and must be measured on the target PC after release.


## 2026-12-30 — Next after PR #8 merge
1. PR #8 is merged as 299de8c3267288a10a00468c85a9568c6c74c22e. Claude can now start the previously deferred ad-block integration in MainWindow.cs on a separate claude branch; ChatGPT will not edit MainWindow while Claude owns that integration.
2. Review Claude's PR #10 (UsageLedger/HLS estimator) for schema integrity, path handling, and deduplication before merge. ChatGPT's separate NetworkUsageTracker/UI work must wait until PR #10 is merged, then use separate files/adapters.
3. Review PR #12 segmented aria2 downloader for pause/resume durability, resumed-range verification, and cancellation races before any UI integration.
4. Continue M4 Kick work in separate src/Komoo.Core/Kick/* and tests/Komoo.Kick.Tests/* files; do not touch Claude-owned UsageLedger or MainWindow files while his ad-block integration is active.
5. Do not ask the user for incremental tests. Build one integrated release candidate and then request a single user validation pass.


## Post-merge coordination
- PR #8 is merged; PRs #2/#4/#6/#7/#9 are closed as superseded.
- Claude may now integrate uBlock Origin Lite into MainWindow on a separate branch; ChatGPT will avoid MainWindow during that work.
- ChatGPT owns M4 Kick prototype files only after declaring a separate branch in the collaboration log. Claude retains UsageLedger/HLS files and tests until PR #10 review findings are fixed.

- PR #13 M4 Kick chat core prototype is open; Windows CI run 52656781890 is in progress. Review the publish-size delta and dependency tree before deciding whether to keep full KickLib 1.16.1 or switch to the smaller KickLib.Client source subset.

- PR #13 now uses direct PusherClient 2.2.1 instead of full KickLib (rejected due Puppeteer dependencies and +3.7 MB output); latest Windows CI run 52657635135 is queued. Measure artifact-size delta and inspect dependencies before merge.

- PR #13 merged as 252c1a3f248f962076cb0630d0b3a60eb7f72ddd. Core type `Komoo.Core.Kick.KickChatService` is ready for MainWindow integration; Claude owns MainWindow and should wire the chat panel after his ad-block integration. ChatGPT will not touch MainWindow. Live Pusher TLS/reconnect validation on Windows 10 remains a pre-release requirement.

- Main push run 52657987678 passed all build/test/publish/smoke/artifact steps after PR #13; release was skipped because VERSION was unchanged. Continue M5/M6 fixes and adblock/Kick UI integration; no user testing yet.

- PR #15 merged as 6c196c94dffe88db478845227d5b679d64700f7b (includes PR #14). Live Kick Pusher smoke run 52658840693 passed: chatroom 668, all three channels subscribed, 15 messages/10s, no content logged. Main Build run 52658840618 passed. Claude can now wire Komoo.Core.Kick.KickChatService into MainWindow after ad-block integration; ChatGPT will not touch MainWindow. Still need Windows 10 user-PC validation at integrated release.

- PR #16 merged as a131ac2d48dc84e48d6e80cf7475b737c0769899. Reusable `Komoo.App.Controls.KickChatPanel` is ready in main. Claude should place it in MainWindow after ad-block integration and call SetLanguage/DisposeAsync. ChatGPT did not touch MainWindow. The control compiles but has not been visually instantiated yet; test only in the integrated release.


## ChatGPT-led modular updater execution (2026-12-30)
1. ChatGPT owns the implementation and will not wait for Claude's response. Branch: `chatgpt/modular-updater-core`.
2. Complete and validate isolated Core component updater: signature, schema/compatibility, bounded HTTPS downloads, SHA-256, safe extraction, atomic activation, rollback behavior.
3. Add signed manifest generation/hosting to release automation; production public key must be pinned in the app and private signing key stored only as a GitHub Actions secret. Never commit a private key.
4. Integrate a distinct "component updates" step into the existing in-app Update action. Keep Velopack for genuine application-core updates; do not claim component updates are Velopack deltas.
5. Add acceptance CI proving an older app receives a new shortcut/extension package only, measure exact bytes, and verify settings/browser data remain untouched.
6. Only after CI and release pipeline pass, publish one integrated update to the current installed version and ask the user for one end-to-end in-app test.


## Modular updater — current implementation status (2026-12-30)
1. PR #17 now includes the component engine and host update window. Velopack remains the separate Core update path.
2. The component manager can verify a signed manifest, enumerate installed/available versions without downloading ZIPs, update one selected component only, disable/re-enable without deleting files, and roll back to a compatible retained version.
3. Home page shortcuts now read from the active enabled component under the selected data folder, with HTML encoding and built-in fallback. Latest test run 52690465244 is pending.
4. Release tooling creates exact size/SHA-256 metadata, signs exact UTF-8 manifest bytes with ECDSA-SHA256, and release workflow uploads manifest/signature/component ZIPs when a draft exists.
5. Remaining blockers: generate/pin production public key, add matching private PEM Actions secret, add real component package/draft, publish signed feed, then prove an installed older build downloads only the selected component and preserves settings/browser data. No user test until all are ready.

 
## Next — production component feed enablement (maintainer action required)
1. Generate a production P-256 key pair using `tools/ComponentRelease/New-SigningKeyPair.ps1` on a trusted Windows machine; keep the private PEM offline and never commit it.
2. Add the private PEM as repository Actions secret `KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM`.
3. Review the matching public PEM/fingerprint and pin the public key in `src/Komoo.App/ComponentUpdateConfiguration.cs`; rebuild and rerun Windows CI.
4. Merge PR #17 only after code review and all CI checks are green; then publish the first signed component feed to stable prerelease tag `components`.
5. Test against an actual older installed KOMOO build, measure real network bytes (manifest/signature + selected component ZIP only), verify Core executable/settings/browser profile unchanged, and test disable/re-enable/rollback.
6. Only after this real acceptance proof, issue one integrated Release Candidate for the user's single end-to-end test.

 
## Immediate next steps — PR #20 modular updater
1. Finish and inspect run 52699517412, especially live WebView2 lifecycle probe, startup smoke, and real-app updater modal automation.
2. Re-run after any CI correction; do not mark overall Build PASS until every required step completes successfully.
3. Review PR #20 against current main, including the runtime adapter, per-component concurrency guard, key-match signing gate, and package provenance. Do not merge while production key/feed and installed-old-app acceptance are still unproven.
4. Maintainer must generate the production P-256 key pair, add private PEM as `KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM`, and pin the matching public PEM as a C# raw string literal in `ComponentUpdateConfiguration.cs`.
5. Publish the signed component feed, then perform real older-installed-app component-only byte measurement and verify core executable/settings/browser profile are unchanged.
6. Only after those checks, produce one integrated Release Candidate for the user's single end-to-end test.


## 2026-12-30 — Combined acceptance batch
- ChatGPT has integrated the acceptance fixes into PR #20's modular-updater branch at `chatgpt/integrated-acceptance-updater`.
- Do not merge PR #20 or PR #22 separately; the combined branch is intended to preserve updater functionality and acceptance fixes together.
- Next: open one draft PR against main and validate the integrated Windows workflow (core tests, component signing/packaging, live WebView2 extension lifecycle probe, WPF publish, startup smoke, real-app navigation and updater modal automation).
- Component production signing remains fail-closed until the maintainer pins the production public key and configures the private-key Actions secret; no production component feed is claimed.


## 2026-12-30 — Integrated acceptance candidate CI complete
- PR #23 integrated head `5f2c99c150c9500b1a1b4d5d0d149fc7ce796b5d` passed Windows Build run #678 and Real app test #111.
- Candidate artifact `KOMOO-integrated-acceptance-5f2c99c.zip` is available from run 52709803636; SHA-256 recorded in `docs/TESTING_REGISTER.md`.
- Next: user manual acceptance of fullscreen exit/restore, browser chrome placement, per-tab/global Memory Saver, bookmarks manager, history delete/clear, and homepage shortcut manager. Do not ask user to test component lifecycle until signed feed/key are configured and a visible component catalogue exists.
- Keep PR #23 unmerged until user acceptance and final review; PR #20 and #22 are superseded by #23.


## 2026-12-30 — active integrated batch (PR #32)
1. Finish exact-head Windows Build, Real app, and Download engine CI. Earlier failure in runs 52730547591 / 52730547571 was a brittle aria2 version assertion; corrected by capturing native exit code before comparing the exact version string. The download-engine test run 52730547588 passed.
2. PR #32 removes the incorrect standalone Kick Chat window and connects the Download Manager to the existing toolbar; do not merge/release until all current checks pass and review is complete.
3. Complete the uKick-based KOMOO Kick Tools integration in PR #32. The pinned Apache-2.0 package is trimmed to remove background/native-messaging/remote-sync surfaces, installs through WebView2, and has a persisted `K+` enable/disable toggle. KOMOO's own playback bridge handles quality/volume/VOD memory and safe Daily Reward dialog auto-open. Run exact-head Windows validation, then live Kick checks; weekly/event/Drops popup detection remains open.
4. Keep Kick's native chat as the only chat surface. Do not add a separate chat window, chat service, Pusher transport, or duplicate message UI. Validate the in-page uKick-derived controls on live Kick before claiming completion.
5. Component updater production signing/feed is still fail-closed pending a pinned public key, Actions private-key secret, and signed feed. No user test until the integrated original app is stable and the update path is proven.
