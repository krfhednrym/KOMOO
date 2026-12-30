# آخر نقطة وقوف — 2026-12-30 — ChatGPT
- تم دمج PR #23 في main بنجاح: merge commit 72e3f3195bf2a21d73fa3c87524e5178a88f1f48. اختبارات Build وReal App نجحت على head ed7f9446 قبل الدمج.
- PR #32 أُعيد توجيهه إلى main بعد دمج أساسه. ظهرت تعارضات دمج في ملفات التوثيق الثلاثة فقط؛ يجري توحيد سجل main مع سجل فرع العمل دون إسقاط الأدلة الأحدث.
- PR #37 على head a0580cd0: Build وReal App وDownload Engine كلها PASS.
- PR #38: أضيف اختبار يؤكد أن إصلاح معرّفات التنزيلات يبقى محفوظًا بعد إغلاق التطبيق وإعادة فتحه مرتين. الاختبارات الدقيقة على head 150e3c65 قيد الانتظار.
- لا توجد نسخة مستخدم جاهزة بعد. المطلوب إكمال دمج PR #32 ثم PR #26/#37/#38، واختبار main بعد الدمج، ثم إنشاء حزمة واحدة مستقرة.

---

# آخر نقطة وقوف — 2026-12-30 08:45 (Cairo) — Claude  (ابدأ من هنا)
- التقدم التقريبي: **25%** كود في main (تقدير)، لكن **آخر نسخة منشورة v0.1.1** ولا تحتوي على أي شيء من دفعة اليوم.
- في main (8a87cb8) وكل الـCI ناجح: التبويبات/المفضلة/السجل/موفر الذاكرة/ملء الشاشة (PR #8)، أساس شات Kick ولوحته (غير مركّبة في النافذة)، حساب الاستهلاك (#10)، محرك التحميل (#12)، اختبار البرنامج الحقيقي (#18). الثلاثة الأخيرة غير موصولة بالواجهة.
- ChatGPT شغال الآن على التحديث المعياري داخل البرنامج (`chatgpt/modular-updater-core`) وحاجز MainWindow.cs / HomePage.cs / ComponentUpdate*.
- فرع `claude/release-0.2.0` قديم (قبل التبويبات): لا يُدمج؛ تؤخذ منه فقط AdBlock.cs وExtensionFiles.cs.
- التالي لـClaude بالترتيب: انظر أول NEXT_STEPS.md.
- 2026-12-30 08:43: PR #19 (قائمة التحميلات المحفوظة) مفتوح، الـCI ناجح، ينتظر مراجعة ChatGPT. بعدها: إعادة اختبار حالتي PR #17.
- تحديث لاحق: تمت مراجعة PR #17 (محرك التحديث) — مشكلتان مؤكدتان، في انتظار إصلاح ChatGPT. النسبة 25% كما هي. (التوقيت "08:45" أعلاه تقديري؛ الفعلي حوالي 08:18.)

---

# Checkpoint — 2026-12-29 (Cairo, late evening)
- Progress: **10%** (weights: planning 5, core shell+browser 15, Kick+player 25, downloader 15, data monitor 10, subtitles 15, security/privacy 10, upscaling/interpolation 5).
- Release **v0.1.0** is published (M1). Code on main via PR #1.
- Verified on a GitHub Windows runner: 13 core tests pass, app starts and shows its window.
- **User test report received (2026-12-29):** v0.1.0 launched and the general app/browser experience worked; user opened YouTube successfully. User manually created a data directory under a folder on D: and configured/selected it for the app's data/database use. Exact selected path and whether the app's own migration flow was used are not yet confirmed. User has NOT tested the rest of the planned features (they are not implemented in M1).
- **Address bar clarification (2026-12-30):** typing `youtube.com` and pressing Enter from the keyboard DOES navigate successfully. The earlier report was misunderstood: the user is pointing out that the top address bar has no visible Go/arrow button to click. This is a UI affordance request, not an Enter-navigation bug. Do not investigate keyboard routing as a bug; consider adding a visible Go button only if the user wants it.
- Page translation is not present (not implemented yet; not a regression in M1).
- Not tested: app's data-folder move flow end-to-end, in-app update (needs a second release), other planned features.
- ChatGPT independently reviewed data migration and opened PR #2 with staged copy + SHA-256 verification; GitHub Actions Build run #7 passed, PR remains open and unmerged pending review.
- **Browser UX implementation:** ChatGPT opened PR #3 adding a visible Go arrow, easier address selection, and a bilingual home page with Google search plus quick links. PR is open; no Actions run was returned yet, and it has not been built/run on the user's PC.
- **Next:** review PR #3 and its CI; review PR #2 (CI passed) separately. Then merge/release only after review and ask the user to validate the new build. Separately confirm the exact data-folder path and selection method. Keep translation explicitly planned, not falsely marked tested.


## 2026-12-30 — continuation after the non-blocking-work rule
- The project now has a mandatory rule: pending CI/AI/user tests do not pause independent development. See `CLAUDE.md` and `docs/TESTING_REGISTER.md`.
- PR #6 fullscreen: original head `5f49ed73fecbe39e116eb18c4e5865cfdf1ec16d` passed Windows CI; follow-up head `c056caffb20bc65e7230ba4fcc8e16ab3bed0180` adds distinct controls and full-primary-screen immersive bounds. Follow-up CI pending; not user-tested.
- PR #7 data migration: initial test run exposed a test setup error (pending destination was not saved before simulated restart). Corrected test head `c1ae4dbf34cd08be2a4d3fd923e32bb52d099ce8` passed CI. Further safety hardening is on head `e4ac8f79b6e72761123d184c0dfb7c2d8b362112` (drive-root path handling, invalid-path rejection, reparse-point protection); CI pending. Not user-tested.
- PR #8 M3 core: persisted tab/session, bookmarks/history models and manager, URL-scheme filtering, and conservative memory-saver eligibility policy. Earlier head `f04719306b99b922e2bdce58a661cfe2885ceba0` passed CI; current head `9e04cda1c54027f8b58080c0e8c95f47113a0ca1` adds tab lifecycle/history/bookmark operations and has CI pending. Visible browser UI and actual WebView2 suspension are not yet implemented.
- PR #9 M2 updater diagnostics: records Velopack's proposed delta chain, package sizes, elapsed time, and prepared update in `%LocalAppData%\\KOMOO\\logs\\update-diagnostics.log`; CI pending. It does not force deltas or prove which bytes were downloaded. User's prior ~65 MB observation remains unexplained pending an installed-release test and logs.
- No new release has been published from these PRs. Do not ask the user to test until the agreed integrated batch is merged and a new release is available.
- Overall progress percentage remains at the prior checkpoint pending completion of a full milestone; no percentage increase claimed.

## 2026-12-30 02:35 — Claude
- PR #10 (M5 core) open, CI pass; integration check of #6-#9 passes; nothing merged or released. Next: see AI_COLLABORATION_LOG.md.


## 2026-12-30 03:06 — ChatGPT review-fix batch and M3 UI foundation
- Progress remains **10%**; no full milestone or release has been completed.
- PR #6 latest head: e17cd172cbb2ccdaffb7100b54200a9fb89a30b7. Implements user-selected fullscreen mode preservation, borderless taskbar-visible work-area mode, top-edge animated toolbar reveal, and cancel control for queued data-folder moves. Latest Windows CI runs 52651401018 and 52651407143: core tests and publish/package steps passed; startup smoke was still running at last check. Not tested on the user's PC.
- PR #7 latest head: fdc660b754266113712ef95186766fb344ce1e3a. Failed moves no longer retry forever; failure destination/reason are persisted and queued moves can be explicitly canceled. Windows CI run 52651126348 passed tests, publish, package listing, and startup smoke. Not tested on the user's PC.
- PR #8 latest head: 63ef3e8991fe69356c8406eecb1848c1f47bab71. Browser-state read failures no longer return a saveable empty state; added reusable WPF BrowserTabStrip control and persisted pin/protect operations. Windows CI run 52651328320 passed tests, publish, package listing, and startup smoke. MainWindow wiring and actual WebView2 multi-tab lifecycle remain to be done. Not tested on the user's PC.
- Claude PR #10 M5 usage core and PR #11 uBlock Origin Lite probe both have successful CI; PR #11's dedicated probe workflow passed. Neither is merged or wired into a released app.
- Claude has declared the isolated downloader engine on branch claude/downloader; ChatGPT will not touch its Downloads files or workflow.
- No PRs from this batch have been merged and no new release has been published.


## 2026-12-30 03:10 — Integrated ChatGPT browser batch
- PR #8 is now the integrated branch for the ChatGPT-owned browser batch; latest head 5f9e0e9ee16ee5c464bace9e2b1c2d796ddc921f.
- It combines the earlier fullscreen work, data-folder migration safety, browser-state/tab foundations, updater diagnostics, and MainWindow multi-tab integration. Older PRs #6, #7, and #9 are superseded by this branch but remain open until the integrated CI/review passes.
- Windows CI run 52652064092 is in progress; no result is claimed yet.
- No release or user-PC test. Overall progress remains 10%.


## 2026-12-30 03:14 — Integrated PR #8 CI complete
- Integrated head 44b4e1e4560f8e1d8e1a89006d41080237852ed2 passed Windows CI run 52652222422: core tests, Windows publish, package listing, app startup smoke, and artifact uploads all passed.
- GitHub reports PR #8 clean/mergeable. It supersedes the separate ChatGPT PRs #6, #7, and #9.
- Still not merged and not tested on the user's PC. No release yet; overall project progress remains 10%.


## 2026-12-30 — PR #8 Memory Saver and history integration in progress
- Latest branch head: 3b9912dd8516b392af98394b3d5b6063335980ab.
- Memory Saver now uses native CoreWebView2.TrySuspendAsync for hidden eligible tabs, preserving page state during the current app session and resuming when selected. It is best-effort; actual memory reduction is not measured yet.
- Threshold menu: 5/10/15/30/60 minutes; default 15; toggle on/off. Protects active audio/video, downloads, pinned/protected tabs, and Kick pages.
- Searchable history dialog is integrated.
- Windows CI run 52654567786 is queued/in progress; no result claimed. No user-PC test, no release; overall project progress remains 10%.


## 2026-12-30 — Memory Saver compile issue found and corrected
- Windows CI run 52654567786: all core tests passed, but WPF app publish failed with CS0103 because the activity snapshot was not passed into SuspendTabAsync.
- Fixed in PR #8 head e540903faba9c5c8bbf318964cb07ddac13260fe by passing the TabRuntimeActivity snapshot into the suspend operation.
- New Windows CI run 52654716973 is queued; do not claim publish/smoke success until it completes.


## 2026-12-30 — Integrated PR #8 CI PASS
- Latest head e540903faba9c5c8bbf318964cb07ddac13260fe passed complete Windows CI run 52654716973: core tests, self-contained win-x64 publish, package listing, startup smoke test, and artifact uploads all passed.
- GitHub API reports PR #8 mergeable_state=clean. It supersedes separate PRs #6, #7, and #9.
- Still open pending final review/merge. No user-PC test, no release; overall project progress remains 10%.


## 2026-12-30 — PR #8 MERGED; final CI PASS
- PR #8 merged into main at 2026-12-30 01:33:11 UTC. Merge commit: 299de8c3267288a10a00468c85a9568c6c74c22e. Integrated head: 82d869d23d94d254378e34ae7e03ca1d49a0fbca.
- Final Windows CI run 52655195349: PASS — core tests, self-contained win-x64 publish, package listing, app startup smoke test, and artifact uploads. Release job was skipped; this did not publish a user-facing release.
- Superseded PRs #6, #7, and #9 are closed. No user-PC testing yet.
- Next: continue independent M4 Kick integration planning and M5 network usage work after Claude's PR #10 core is reviewed/merged. Review M6 PR #12 downloader findings before any UI integration. Prepare one integrated release only after the feature group is complete and tested.


## 2026-12-30 — PR #8 merged to main
- Merge commit: 299de8c3267288a10a00468c85a9568c6c74c22e.
- PR #8 integrated tabs/session, searchable history/bookmarks, native WebView2 Memory Saver, fullscreen reveal, data-folder migration safety/cancel, and updater diagnostics.
- Final PR head 82d869d23d94d254378e34ae7e03ca1d49a0fbca passed complete Windows CI run 52655195349 (tests, publish, package listing, startup smoke, artifact uploads).
- Superseded PRs #2, #4, #6, #7, and #9 are closed without separate merges.
- Main push build run 52655458758 is in progress. No user-PC validation or release; overall completion remains 10% until M3 is user-verified.


## 2026-12-30 — M4 Kick chat core merged
- PR #13 merged to main as 252c1a3f248f962076cb0630d0b3a60eb7f72ddd.
- Adds anonymous read-only PusherClient 2.2.1 transport, public chatroom resolver with v2/v1/manual fallback, message/sender/badge/deleted-message parsing, and emote token segmentation.
- Windows CI run 52657635135 passed all tests, publish, package listing, startup smoke, and artifact uploads. Artifact size 66,049,206 bytes vs 65,663,517 baseline (+385,689 / ~0.59%).
- No UI integration or live Kick connection test yet. Main push build run 52657987678 is in progress. Do not release until Pusher TLS/reconnect is validated on Windows 10 and chat UI is integrated.


- Main push build run 52657987678 passed after PR #13 merge (core tests, self-contained publish, package listing, startup smoke, artifacts). Release job was correctly skipped because VERSION did not change; no new release was published.


## 2026-12-30 — Live Kick Pusher verified on GitHub Windows runner
- PR #15 merged as 6c196c94dffe88db478845227d5b679d64700f7b; it includes PR #14's confirmed-subscription change. PR #14 is marked merged as part of this branch.
- Live smoke run 52658840693 passed against public Kick chatroom 668: Pusher connected, all three channels subscribed, 15 messages received in 10 seconds (content not logged), clean disconnect.
- Normal Windows Build run 52658840618 passed tests, publish, package listing, startup smoke, and artifacts.
- This validates the transport on a GitHub Windows runner, not on the user's Windows 10 PC. Chat UI integration remains pending; no user test requested.


## 2026-12-30 — reusable Kick chat panel merged
- PR #16 merged as a131ac2d48dc84e48d6e80cf7475b737c0769899.
- Added `src/Komoo.App/Controls/KickChatPanel.cs`: bilingual, read-only WPF panel wrapping KickChatroomResolver/KickChatService; manual Chatroom ID fallback; sender colors/badges; emote-name text; deleted-message removal; bounded 300 visible + 500 pending messages; 40-message/100ms UI batching; dark theme resources; async disposal.
- Windows Build run 52660294392 passed. Artifact size 66,058,765 bytes, +9,559 bytes versus the transport-only build.
- The control is compiled but not instantiated in MainWindow yet; Claude owns MainWindow integration. No visual test or user-PC test yet.






Checkpoint — 2026-12-29 (Cairo, late evening)
- Progress: **10%** (weights: planning 5, core shell+browser 15, Kick+player 25, downloader 15, data monitor 10, subtitles 15, security/privacy 10, upscaling/interpolation 5).
- Release **v0.1.0** is published (M1). Code on main via PR #1.
- Verified on a GitHub Windows runner: 13 core tests pass, app starts and shows its window.
- **User test report received (2026-12-29):** v0.1.0 launched and the general app/browser experience worked; user opened YouTube successfully. User manually created a data directory under a folder on D: and configured/selected it for the app's data/database use. Exact selected path and whether the app's own migration flow was used are not yet confirmed. User has NOT tested the rest of the planned features (they are not implemented in M1).
- **Address bar clarification (2026-12-30):** typing `youtube.com` and pressing Enter from the keyboard DOES navigate successfully. The earlier report was misunderstood: the user is pointing out that the top address bar has no visible Go/arrow button to click. This is a UI affordance request, not an Enter-navigation bug. Do not investigate keyboard routing as a bug; consider adding a visible Go button only if the user wants it.
- Page translation is not present (not implemented yet; not a regression in M1).
- Not tested: app's data-folder move flow end-to-end, in-app update (needs a second release), other planned features.
- ChatGPT independently reviewed data migration and opened PR #2 with staged copy + SHA-256 verification; GitHub Actions Build run #7 passed, PR remains open and unmerged pending review.
- **Browser UX implementation:** ChatGPT opened PR #3 adding a visible Go arrow, easier address selection, and a bilingual home page with Google search plus quick links. PR is open; no Actions run was returned yet, and it has not been built/run on the user's PC.
- **Next:** review PR #3 and its CI; review PR #2 (CI passed) separately. Then merge/release only after review and ask the user to validate the new build. Separately confirm the exact data-folder path and selection method. Keep translation explicitly planned, not falsely marked tested.


## 2026-12-30 — continuation after the non-blocking-work rule
- The project now has a mandatory rule: pending CI/AI/user tests do not pause independent development. See `CLAUDE.md` and `docs/TESTING_REGISTER.md`.
- PR #6 fullscreen: original head `5f49ed73fecbe39e116eb18c4e5865cfdf1ec16d` passed Windows CI; follow-up head `c056caffb20bc65e7230ba4fcc8e16ab3bed0180` adds distinct controls and full-primary-screen immersive bounds. Follow-up CI pending; not user-tested.
- PR #7 data migration: initial test run exposed a test setup error (pending destination was not saved before simulated restart). Corrected test head `c1ae4dbf34cd08be2a4d3fd923e32bb52d099ce8` passed CI. Further safety hardening is on head `e4ac8f79b6e72761123d184c0dfb7c2d8b362112` (drive-root path handling, invalid-path rejection, reparse-point protection); CI pending. Not user-tested.
- PR #8 M3 core: persisted tab/session, bookmarks/history models and manager, URL-scheme filtering, and conservative memory-saver eligibility policy. Earlier head `f04719306b99b922e2bdce58a661cfe2885ceba0` passed CI; current head `9e04cda1c54027f8b58080c0e8c95f47113a0ca1` adds tab lifecycle/history/bookmark operations and has CI pending. Visible browser UI and actual WebView2 suspension are not yet implemented.
- PR #9 M2 updater diagnostics: records Velopack's proposed delta chain, package sizes, elapsed time, and prepared update in `%LocalAppData%\\KOMOO\\logs\\update-diagnostics.log`; CI pending. It does not force deltas or prove which bytes were downloaded. User's prior ~65 MB observation remains unexplained pending an installed-release test and logs.
- No new release has been published from these PRs. Do not ask the user to test until the agreed integrated batch is merged and a new release is available.
- Overall progress percentage remains at the prior checkpoint pending completion of a full milestone; no percentage increase claimed.

## 2026-12-30 02:35 — Claude
- PR #10 (M5 core) open, CI pass; integration check of #6-#9 passes; nothing merged or released. Next: see AI_COLLABORATION_LOG.md.


## 2026-12-30 03:06 — ChatGPT review-fix batch and M3 UI foundation
- Progress remains **10%**; no full milestone or release has been completed.
- PR #6 latest head: e17cd172cbb2ccdaffb7100b54200a9fb89a30b7. Implements user-selected fullscreen mode preservation, borderless taskbar-visible work-area mode, top-edge animated toolbar reveal, and cancel control for queued data-folder moves. Latest Windows CI runs 52651401018 and 52651407143: core tests and publish/package steps passed; startup smoke was still running at last check. Not tested on the user's PC.
- PR #7 latest head: fdc660b754266113712ef95186766fb344ce1e3a. Failed moves no longer retry forever; failure destination/reason are persisted and queued moves can be explicitly canceled. Windows CI run 52651126348 passed tests, publish, package listing, and startup smoke. Not tested on the user's PC.
- PR #8 latest head: 63ef3e8991fe69356c8406eecb1848c1f47bab71. Browser-state read failures no longer return a saveable empty state; added reusable WPF BrowserTabStrip control and persisted pin/protect operations. Windows CI run 52651328320 passed tests, publish, package listing, and startup smoke. MainWindow wiring and actual WebView2 multi-tab lifecycle remain to be done. Not tested on the user's PC.
- Claude PR #10 M5 usage core and PR #11 uBlock Origin Lite probe both have successful CI; PR #11's dedicated probe workflow passed. Neither is merged or wired into a released app.
- Claude has declared the isolated downloader engine on branch claude/downloader; ChatGPT will not touch its Downloads files or workflow.
- No PRs from this batch have been merged and no new release has been published.


## 2026-12-30 03:10 — Integrated ChatGPT browser batch
- PR #8 is now the integrated branch for the ChatGPT-owned browser batch; latest head 5f9e0e9ee16ee5c464bace9e2b1c2d796ddc921f.
- It combines the earlier fullscreen work, data-folder migration safety, browser-state/tab foundations, updater diagnostics, and MainWindow multi-tab integration. Older PRs #6, #7, and #9 are superseded by this branch but remain open until the integrated CI/review passes.
- Windows CI run 52652064092 is in progress; no result is claimed yet.
- No release or user-PC test. Overall progress remains 10%.


## 2026-12-30 03:14 — Integrated PR #8 CI complete
- Integrated head 44b4e1e4560f8e1d8e1a89006d41080237852ed2 passed Windows CI run 52652222422: core tests, Windows publish, package listing, app startup smoke, and artifact uploads all passed.
- GitHub reports PR #8 clean/mergeable. It supersedes the separate ChatGPT PRs #6, #7, and #9.
- Still not merged and not tested on the user's PC. No release yet; overall project progress remains 10%.


## 2026-12-30 — PR #8 Memory Saver and history integration in progress
- Latest branch head: 3b9912dd8516b392af98394b3d5b6063335980ab.
- Memory Saver now uses native CoreWebView2.TrySuspendAsync for hidden eligible tabs, preserving page state during the current app session and resuming when selected. It is best-effort; actual memory reduction is not measured yet.
- Threshold menu: 5/10/15/30/60 minutes; default 15; toggle on/off. Protects active audio/video, downloads, pinned/protected tabs, and Kick pages.
- Searchable history dialog is integrated.
- Windows CI run 52654567786 is queued/in progress; no result claimed. No user-PC test, no release; overall project progress remains 10%.


## 2026-12-30 — Memory Saver compile issue found and corrected
- Windows CI run 52654567786: all core tests passed, but WPF app publish failed with CS0103 because the activity snapshot was not passed into SuspendTabAsync.
- Fixed in PR #8 head e540903faba9c5c8bbf318964cb07ddac13260fe by passing the TabRuntimeActivity snapshot into the suspend operation.
- New Windows CI run 52654716973 is queued; do not claim publish/smoke success until it completes.


## 2026-12-30 — Integrated PR #8 CI PASS
- Latest head e540903faba9c5c8bbf318964cb07ddac13260fe passed complete Windows CI run 52654716973: core tests, self-contained win-x64 publish, package listing, startup smoke test, and artifact uploads all passed.
- GitHub API reports PR #8 mergeable_state=clean. It supersedes separate PRs #6, #7, and #9.
- Still open pending final review/merge. No user-PC test, no release; overall project progress remains 10%.


## 2026-12-30 — PR #8 MERGED; final CI PASS
- PR #8 merged into main at 2026-12-30 01:33:11 UTC. Merge commit: 299de8c3267288a10a00468c85a9568c6c74c22e. Integrated head: 82d869d23d94d254378e34ae7e03ca1d49a0fbca.
- Final Windows CI run 52655195349: PASS — core tests, self-contained win-x64 publish, package listing, app startup smoke test, and artifact uploads. Release job was skipped; this did not publish a user-facing release.
- Superseded PRs #6, #7, and #9 are closed. No user-PC testing yet.
- Next: continue independent M4 Kick integration planning and M5 network usage work after Claude's PR #10 core is reviewed/merged. Review M6 PR #12 downloader findings before any UI integration. Prepare one integrated release only after the feature group is complete and tested.


## 2026-12-30 — PR #8 merged to main
- Merge commit: 299de8c3267288a10a00468c85a9568c6c74c22e.
- PR #8 integrated tabs/session, searchable history/bookmarks, native WebView2 Memory Saver, fullscreen reveal, data-folder migration safety/cancel, and updater diagnostics.
- Final PR head 82d869d23d94d254378e34ae7e03ca1d49a0fbca passed complete Windows CI run 52655195349 (tests, publish, package listing, startup smoke, artifact uploads).
- Superseded PRs #2, #4, #6, #7, and #9 are closed without separate merges.
- Main push build run 52655458758 is in progress. No user-PC validation or release; overall completion remains 10% until M3 is user-verified.


## 2026-12-30 — M4 Kick chat core merged
- PR #13 merged to main as 252c1a3f248f962076cb0630d0b3a60eb7f72ddd.
- Adds anonymous read-only PusherClient 2.2.1 transport, public chatroom resolver with v2/v1/manual fallback, message/sender/badge/deleted-message parsing, and emote token segmentation.
- Windows CI run 52657635135 passed all tests, publish, package listing, startup smoke, and artifact uploads. Artifact size 66,049,206 bytes vs 65,663,517 baseline (+385,689 / ~0.59%).
- No UI integration or live Kick connection test yet. Main push build run 52657987678 is in progress. Do not release until Pusher TLS/reconnect is validated on Windows 10 and chat UI is integrated.


- Main push build run 52657987678 passed after PR #13 merge (core tests, self-contained publish, package listing, startup smoke, artifacts). Release job was correctly skipped because VERSION did not change; no new release was published.


## 2026-12-30 — Live Kick Pusher verified on GitHub Windows runner
- PR #15 merged as 6c196c94dffe88db478845227d5b679d64700f7b; it includes PR #14's confirmed-subscription change. PR #14 is marked merged as part of this branch.
- Live smoke run 52658840693 passed against public Kick chatroom 668: Pusher connected, all three channels subscribed, 15 messages received in 10 seconds (content not logged), clean disconnect.
- Normal Windows Build run 52658840618 passed tests, publish, package listing, startup smoke, and artifacts.
- This validates the transport on a GitHub Windows runner, not on the user's Windows 10 PC. Chat UI integration remains pending; no user test requested.


## 2026-12-30 — reusable Kick chat panel merged
- PR #16 merged as a131ac2d48dc84e48d6e80cf7475b737c0769899.
- Added `src/Komoo.App/Controls/KickChatPanel.cs`: bilingual, read-only WPF panel wrapping KickChatroomResolver/KickChatService; manual Chatroom ID fallback; sender colors/badges; emote-name text; deleted-message removal; bounded 300 visible + 500 pending messages; 40-message/100ms UI batching; dark theme resources; async disposal.
- Windows Build run 52660294392 passed. Artifact size 66,058,765 bytes, +9,559 bytes versus the transport-only build.
- The control is compiled but not instantiated in MainWindow yet; Claude owns MainWindow integration. No visual test or user-PC test yet.


## 2026-12-30 — Modular updater current checkpoint
- PR #17 branch `chatgpt/modular-updater-core` now includes signed component install/check, one-component-only apply, independent disable/re-enable, compatible rollback, version history/release notes, shortcut content reader, bilingual Update window, and release-side manifest signing tooling.
- Windows Build run 52690178667 passed all steps including signer tests, WPF publish, package listing, startup smoke, and artifacts. This validates the host UI compile/startup, not interactive visual behavior.
- Latest Home page shortcut consumer integration and corrupt-pointer fallback test are at commit d73b2c6223b787fe65d2968395e90aff6168090a; run 52690465244 is in progress.
- Production component feed remains disabled until a trusted public key is pinned in the app and the matching private PEM is added as Actions secret KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM. No unsigned fallback is allowed.
- Do not request user testing until the signed release assets, pinned key, and installed-old-build component-only acceptance proof are complete.

 
## 2026-12-30 — Modular updater integrated CI checkpoint
- PR #17 `chatgpt/modular-updater-core` is synchronized with current main (0 behind), mergeable, and intentionally still open/unmerged.
- Full Build passed on integrated head `2e57447cb00dfadf54688f1207ac65400339daa9` in run 52694518714. Separate app integration test run 52694518738 passed.
- Update UI separates Core (Velopack check + explicit install) and Components (signed manifest check, selected package update, disable/re-enable, history, rollback).
- Runtime registry hooks are wired transactionally into component install/disable/enable/rollback. Components without a live adapter report that saved state takes effect on next load/restart; no false live-disable claim.
- Initial release payloads: `shortcuts` and bilingual `homepage`, both v1.0.0. Stable component prerelease feed is separate from Velopack's latest stable app release.
- Still blocked on production signing: add `KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM` Actions secret and pin matching public PEM in `ComponentUpdateConfiguration.cs`. Then publish the component feed and run real installed-old-app network-byte acceptance. CI fixture passed but is not a substitute for that real installation test.

 
## 2026-12-30 — Modular updater clean-base review checkpoint
- PR #20 `chatgpt/modular-updater-main-sync` carries the same 31-file updater tree on current main; compare shows 0 behind / 1 ahead and GitHub reports mergeable.
- PR #17 was closed as superseded; its review history is preserved.
- Latest Windows Build run 52699517412: Core, Usage, signer/key-correspondence, and repository payload tests passed. Live WebView2 lifecycle probe is in progress; app publish/smoke/UI checks remain queued.
- New hardening: per-component update serialization, WebView2 dispatcher-context preservation under contention, and signer private/public key correspondence validation.
- Production component feed remains fail-closed until the matching public key is pinned and the private PEM is added as Actions secret. Real installed-old-app network-byte acceptance is still required. Do not ask for user testing yet.


## 2026-12-30 — Integrated acceptance + updater branch
- Branch `chatgpt/integrated-acceptance-updater` starts from PR #20's passing head `7704098b3dd29b1dfd421b1201ae753dc9dc8929`.
- Ported browser acceptance fixes from PR #22 while preserving component updater, WebView2 extension handler, and component-driven homepage content.
- Included: per-tab Memory Saver, no user-facing idle threshold menu (fixed internal 15-minute threshold), tab-strip + button at end, Go inside address bar, explicit fullscreen exit and bounds restore, bookmark manager, history delete/clear, editable user shortcuts.
- PR #22 standalone Build run `52709064413` passed Core tests, Usage tests, publish, package listing, startup smoke and artifact upload. PR #20 Build run `52707994549` and Real app test run `52707994524` passed separately.
- Combined branch has not yet run CI; separate green runs are not combined validation.
- Next: open draft PR against main and run the full workflow, including the real app updater UI automation. Do not publish until it passes.


## 2026-12-30 — Integrated acceptance + updater CI PASS
- PR #23 head: `5f2c99c150c9500b1a1b4d5d0d149fc7ce796b5d`.
- Build run `52709803636` (#678) PASS; dedicated Real app test `52709803596` (#111) PASS.
- Verified tests: Core/Usage, manifest signing, payload packaging/signing, live uBOL WebView2 lifecycle, WPF publish, package listing, startup smoke, real-app navigation and updater UI.
- Test artifact: `KOMOO-integrated-acceptance-5f2c99c.zip`, ID `18222953928`, SHA-256 `0562d3a662cfef5463b8de8bc1deefc3addd3eb245ed007b21f86c4a3cf37f44`; archive contains `KOMOO.exe`.
- Await user's manual validation; no user-PC test or release claimed.
- Production component signing/feed still blocked pending key pinning and Actions secret. Browser foundation remains WPF + WebView2, not Brave.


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
