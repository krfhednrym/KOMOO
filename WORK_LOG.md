# Work log
## 2026-12-29
- Repo created by user (initial commit only). Inspected user's Kicker fork: Android 10 work only, no Windows code.
- User chose upstream Kicker 1.3.3 as reference.
- Cloned Kicker (e9c5e4d) and TubeSize (3cf8e20) read-only; wrote plan docs. No app code yet.
- Added AI collaboration log and rules; compared Kick feature addendum. Docs only.
- M1: Komoo.Core (settings, data folder, address, AR/EN) + tests; WPF + WebView2 shell; CI with smoke test; released v0.1.0.
- Problems met: NuGet and artifact downloads are blocked in the cloud session (CI used instead; screenshot not viewed). `gh pr create` needs GraphQL, which is blocked: use REST `gh api .../pulls`.
- Choice: own small XAML theme instead of WPF-UI (fewer dependencies).

## 2026-12-29 — User v0.1.0 test report
- User confirmed the initial release was tried and the app generally worked; YouTube opened successfully.
- User reports creating a data folder under a folder on D: and configuring/selecting it for app data/database; exact path and exact selection method remain unconfirmed. Do not assume migration was tested.
- Page translation was not present. This is an unimplemented feature, not evidence of a broken implemented feature.
- User explicitly says other planned features were not tested. Do not mark them as passed.

## 2026-12-30 — Address bar clarification
- User clarified that entering `youtube.com` and pressing Enter on the keyboard works and navigates successfully.
- The issue is that the top address field has no visible Go/arrow button to click. This is a UI enhancement request to confirm, not a navigation bug.
- No code changed and no new application test was run.


## 2026-12-30 — Browser usability implementation
- Implemented on branch `chatgpt/browser-address-home-ux` and opened PR #3.
- Added a visible Go arrow next to the address field; Enter remains supported.
- Address field now selects all when first focused and when the user clicks the empty area after the current text, making replacement easier.
- Home now displays a lightweight bilingual start page with Google search and quick links to YouTube, Kick, Google, and GitHub. Quick links are fixed defaults, not yet user-editable.
- Files: `src/Komoo.App/MainWindow.cs`, `src/Komoo.App/HomePage.cs`.
- Commit: `bde6c992bbca0329f0ebd64a60461cfb4f0ddc10`; PR: https://github.com/krfhednrym/KOMOO/pull/3.
- Tested: code reviewed only. Not built or run in a Windows GUI in this session. No Actions run was returned yet for the PR head.
- Next: wait for PR #3 CI, review both PRs, then release after merge and ask the user to validate the new build.
## 2026-12-30 — User v0.1.1 test report
- User launched the updated build. Home page opened; language toggle switched Arabic/English; the chosen data-folder location appeared preserved.
- Top navigation button is labelled “Kick” but opens the Home page. PR #4 changes the label to Home / الرئيسية; Kick remains a Home-page shortcut.
- User reports Kick playback at 720p with approximately 1 GB RAM, GPU around 27–40%, CPU around 10%; these are user-observed approximate readings, not benchmark measurements.
- Video fullscreen currently leaves KOMOO's top toolbar and the Windows taskbar visible. Track two explicit modes: immersive full-display and fullscreen video with taskbar retained.
- User observed approximately 65 MB downloaded by the in-app updater. v0.1.1 release assets include a 67,899,816-byte full package and a 146,775-byte delta package. The observed download matches the full package; delta selection/fallback remains to be investigated.

## 2026-12-30 02:35
- Wrote usage ledger + HLS estimator (separate test project to avoid conflicts). Reviewed #6/#7/#8 by reading diffs.


## 2026-12-30 — ChatGPT review-fix batch and M3 tab-strip foundation
- PR #6: preserved the fullscreen mode selected by the user when a page requests video fullscreen; changed taskbar-visible mode to borderless work-area bounds; added screen-cursor polling and animated toolbar reveal at the top edge; added a cancel button for a queued data-folder move. Latest commit e17cd172cbb2ccdaffb7100b54200a9fb89a30b7.
- PR #7: added LastFailedDataFolder/LastDataFolderMoveError persistence; permanent failures clear the active pending request to avoid repeating the same failure every launch; added DataFolder.CancelPendingMove and tests for cancellation/failure persistence. Latest commit fdc660b754266113712ef95186766fb344ce1e3a.
- PR #8: transient IO/permission failures in BrowserStateStore.Load now propagate instead of returning an empty state; malformed JSON is backed up before recovery; added a reusable BrowserTabStrip WPF control and persisted pin/protect methods with tests. Latest commit 63ef3e8991fe69356c8406eecb1848c1f47bab71.
- CI: PR #7 run 52651126348 passed completely; PR #8 run 52651328320 passed completely; PR #6 runs 52651401018 and 52651407143 had passed core tests and publish/package steps, with startup smoke still running at last check.
- No user-PC testing and no release. Next: finish PR #6 CI and wire the tab-strip control/session manager into MainWindow after reconciling the fullscreen changes.


## 2026-12-30 — Integrated browser batch in PR #8
- Consolidated PR #6 fullscreen, PR #7 migration safety, PR #9 update diagnostics, and PR #8 browser state/tab work into the single branch chatgpt/m3-browser-state-core.
- Integrated MainWindow now hosts multiple lazy-created WebView2 tabs, restores the saved active tab, updates tab URL/title/history, supports tab create/select/close/pin/protect, and exposes bookmark add/open/remove.
- Navigation chrome and tab strip hide together in fullscreen and reveal at the screen top edge. The selected fullscreen mode is preserved when a page requests video fullscreen.
- Data-folder cancellation/failure handling and updater delta diagnostics are included.
- Latest integrated head 5f9e0e9ee16ee5c464bace9e2b1c2d796ddc921f; Windows CI run 52652064092 pending. No user-PC test and no release.


## 2026-12-30 — Integrated PR #8 CI result
- Head 44b4e1e4560f8e1d8e1a89006d41080237852ed2 passed complete Windows CI run 52652222422: unit/core tests, self-contained win-x64 publish, package listing, startup smoke test, and artifact uploads.
- GitHub reports the branch clean/mergeable. PR #8 is still open pending Claude's final review; no user-PC validation or release.
- M4 Kick research has been written to docs/KICK_INTEGRATION_RESEARCH.md; no dependency selected or added.


## 2026-12-30 — Native WebView2 Memory Saver and history UI
- Added a configurable Memory Saver toggle (default on, 15-minute threshold; choices 5/10/15/30/60) and a searchable history window.
- Memory Saver uses CoreWebView2.TrySuspendAsync on hidden eligible WebViews. This preserves page state in the current app session and resumes when selected; it is best-effort and actual memory reclamation is not yet measured.
- Protects active tab, audio/video, downloads, pinned/protected tabs, and Kick pages. Active-download tabs cannot be closed. Sleeping markers are persisted; after app restart only saved URL/title are restored.
- Latest integrated PR #8 head 3b9912dd8516b392af98394b3d5b6063335980ab; Windows CI run 52654567786 queued/in progress. No user-PC validation or release.


## 2026-12-30 — Memory Saver compile fix
- CI run 52654567786 passed all core tests but failed app publish with CS0103: the activity snapshot variable was out of scope in SuspendTabAsync.
- Fixed by passing TabRuntimeActivity into SuspendTabAsync and revalidating current eligibility after TrySuspendAsync completes. Fix commit: e540903faba9c5c8bbf318964cb07ddac13260fe.
- New CI run 52654716973 queued. No app publish/smoke result claimed yet.


## 2026-12-30 — Integrated PR #8 native Memory Saver CI pass
- Head e540903faba9c5c8bbf318964cb07ddac13260fe passed complete Windows CI run 52654716973: core tests, self-contained Windows publish, package listing, app startup smoke test, and artifact uploads.
- An earlier run 52654567786 passed tests but failed publish due a missing activity parameter; corrected in e540903 and fully rerun successfully.
- PR #8 is clean/mergeable and supersedes #6/#7/#9. Await Claude final review before merge. No user-PC testing or release.
- M4 Kick research, M5 usage integration plan, and aria2-vs-aria2-next comparison are recorded in dedicated docs; no new dependencies adopted.


## 2026-12-30 — PR #8 merged into main
- PR #8 integrated browser tabs/session, bookmarks/history search, native WebView2 Memory Saver, fullscreen modes/chrome behavior, migration recovery, and updater diagnostics.
- Merge commit: 299de8c3267288a10a00468c85a9568c6c74c22e; source head: 82d869d23d94d254378e34ae7e03ca1d49a0fbca.
- Final CI run 52655195349 passed all core tests, Windows self-contained publish, package listing, startup smoke test, and artifact uploads. Release job was skipped.
- PRs #6/#7/#9 were closed as superseded. No user-PC validation or public release yet.


## 2026-12-30 — Integrated M3 browser batch merged
- PR #8 merged into main as 299de8c3267288a10a00468c85a9568c6c74c22e after review and complete Windows CI pass 52655195349.
- Integrated features: multi-tab WebView2/session restore, history search, bookmarks, pin/protect, native TrySuspendAsync Memory Saver with 5/10/15/30/60-minute threshold, fullscreen top-edge reveal, safe data-folder migration/cancel, and updater diagnostics.
- Superseded PRs #2/#4/#6/#7/#9 closed. No release and no user-PC testing yet.
- Main push CI run 52655458758 in progress.


## 2026-12-30 — M4 Kick chat core merged
- PR #13 merged to main as 252c1a3f248f962076cb0630d0b3a60eb7f72ddd after Windows CI run 52657635135 passed.
- Uses PusherClient 2.2.1 directly (not full KickLib); the full package was rejected due Puppeteer dependencies and +3.7MB output. Direct transport increased the win-x64 artifact by only 385,689 bytes (~0.59%).
- Core includes read-only anonymous chat, chatroom resolver with manual ID fallback, message/badge/deletion parsing, and emote segmentation. No login, cookies, send/moderation, or UI integration.
- Live Pusher connection and Windows 10 TLS/reconnect validation remain pending; main push run 52657987678 in progress.


- Main push CI run 52657987678 passed all build/test/publish/smoke/artifact steps after the M4 merge. Release workflow skipped because VERSION remained unchanged; no release was published.


## 2026-12-30 — Live Kick Pusher smoke passed
- PR #15 merged as 6c196c94dffe88db478845227d5b679d64700f7b; includes PR #14's subscription-confirmation logic and an opt-in live smoke workflow.
- Live run 52658840693 connected to public chatroom 668, confirmed all three Pusher channel subscriptions, received 15 messages in 10 seconds without logging message content, and disconnected cleanly.
- Main Build run 52658840618 passed. This is GitHub Windows runner validation only; user's Windows 10 validation and MainWindow chat UI integration remain pending.


## 2026-12-30 — Kick chat panel component merged
- PR #16 merged as a131ac2d48dc84e48d6e80cf7475b737c0769899.
- Added a reusable WPF KickChatPanel control in a new file only; no MainWindow edits. It supports channel slug/manual ID, connect/disconnect, status, clear, sender colors/badges, emote text tokens, message deletion, bounded queues, batched dispatcher updates, bilingual labels, theme brushes, and async disposal.
- Windows Build run 52660294392 passed; artifact increased only 9,559 bytes over transport-only build. Visual behavior awaits MainWindow integration; no user-PC test.

## 2026-12-30 08:45 — Claude
- Fixed ChatGPT's review findings on usage ledger and downloader; merged #10, #12, #18. All main CI green. No release.





## 2026-12-30 — ChatGPT takes updater implementation ownership
- User appointed ChatGPT project lead and explicitly instructed not to wait for Claude; non-response means treat the agent as unavailable and keep executing.
- Verified current MainWindow uses Velopack only for whole-app releases and logs the planned delta. No modular component update mechanism exists on main.
- Started branch `chatgpt/modular-updater-core`.
- Added `src/Komoo.Core/Updates/ComponentUpdateManager.cs`: signed manifest validation, compatibility guards, HTTPS-only package download, bounded size, SHA-256 verification, safe ZIP extraction, versioned component storage, atomic active pointer.
- Added tests to `tests/Komoo.Tests/Program.cs` for signed component installation, invalid manifest signature, and incompatible app version.
- CI and security edge-case tests are pending. No UI integration, signing key, release manifest, or user test yet.


## 2026-12-30 — Modular updater integration batch
- Added a manifest-driven component updater separate from Velopack, including signed check, selected component apply, SHA-256/size verification, safe ZIP extraction, atomic activation, disable/re-enable, compatible rollback, and retained version history with release notes.
- Added release signing helper/key generation guidance and Windows CI tests. Signer tests and full app build/smoke passed in run 52690178667.
- Added bilingual component management window and routed the Update button through a separate Core/Components view. Core updates still use Velopack.
- Wired HomePage to read enabled shortcut component data from the chosen user data folder. Latest fallback regression test is pending run 52690465244.
- No production public key, Actions signing secret, component release package, or installed-old-app acceptance test is configured yet; not a user-testable release.

 
## 2026-12-30 — Modular updater integration milestone
- Core update check/install split into two UI actions; Core remains Velopack.
- Added signed, manifest-driven per-component updates, independent disable/re-enable, retained-version rollback/history, bilingual Home page content and shortcuts.
- Added runtime handler registry with transactional pointer/runtime recovery and truthful UI status when no live adapter exists.
- Added stable component-only prerelease publishing workflow and initial shortcuts/homepage component payloads.
- Full Windows Build and app integration smoke passed: runs 52694518714 and 52694518738.
- Remaining production blockers: maintainer must provision signing secret and pin public key; publish signed component feed; run real installed-old-app network-byte acceptance. No user test requested yet.

 
## 2026-12-30 — Modular updater PR #20 clean-base handoff
- Created PR #20 from current main to avoid the stale/dirty merge base of PR #17; the 31-file source tree is identical to the reviewed updater branch tree.
- PR #17 closed as superseded; no code was merged.
- Added private/public signing-key correspondence validation and a test for mismatched key rejection. Full Windows CI run 52699517412 has passed Core, Usage, signer, and payload tests; WebView2 probe and remaining integration checks are running.
