# Feature status — reconciled 2026-12-30

This is the current snapshot. Older dated notes below are historical records and may describe earlier PRs or incomplete states; use `CHECKPOINT.md`, `docs/PROJECT_STATUS.md`, `NEXT_STEPS.md`, and `docs/TESTING_REGISTER.md` for live status.

## Current release
- Public release: **v0.1.1**. No v0.2.0 release has been published.
- The user asked for one complete official release, not repeated CI/test downloads. Do not give the user a workflow artifact.
- Current browser host is WPF + WebView2 (Chromium/Edge), **not Brave**. Brave-derived foundation remains an explicit architecture requirement/release gate.

## Current feature matrix

| Feature | Current implementation | Validation / status |
|---|---|---|
| Shell, Arabic/English, data folder | Existing WPF shell; data folder configurable and D: preferred; tabs/session restore, history, bookmarks, memory saver, fullscreen and home UX are in the integrated candidate | Main v0.1.1 shell was user-tested at v0.1.0/v0.1.1 for basic opening/navigation. Integrated candidate still needs exact-head CI and one final user acceptance cycle |
| Core app updates | Velopack full/delta update path and portable-to-managed MSI migration in PR #26 | MSI on D:, profile preservation and delta package integrity passed. Live installed-app download/apply/restart/downgrade test is still running through UIA harness fixes; no live pass yet |
| Component updater | Signed manifest engine, package validation, per-component update, disable/re-enable and local version rollback; local installed-component inventory now works even when signed feed is not configured | Build #52731074479 PASS for local inventory core/UI compile and tests. New component downloads remain fail-closed until public key + GitHub Actions private-key secret are configured |
| Ad/tracker blocking | Component ID `adblock`, shown as “Ad & tracker blocker (uBlock Origin Lite)” with bilingual explanation | WebView2 uBOL lifecycle probe passed. This is not universal server-side or in-stream ad removal |
| Kick chat | Existing read-only Pusher/chat core; PR #31 adds a bilingual resizable window and current-channel prefill | Previous UI run failed to discover the window; lifecycle logging and UIA diagnostics added. Combined Build/UI test pending |
| Downloads | aria2 1.37.0 segmented engine + persistent DownloadQueue core; PR #31 adds bilingual Download Manager UI, queue pause/resume/remove, save folder and 1–16 connections (default 8) | Core queue tests passed on main; Download Engine #52728852266 passed on an earlier combined head. Latest combined Build #52732142555 queued |
| Extension management | Existing component framework is the basis; general Chrome/Google extension import/compatibility management is not complete | Not ready to claim complete |
| Player, Kick video/VOD, subtitles, translation, upscaling/FPS | Planned modules; Kick chat is not Kick video playback | Not implemented/validated as a complete user feature |
| Password manager, privacy/fingerprint controls, eye comfort | Roadmap items | Not implemented/validated as complete features |

## Active PR map
- **#23** — integrated browser/component-updater candidate, Draft, based on main.
- **#26** — managed MSI migration and live update acceptance, Draft, stacked on #23. Latest live updater retest: Build #52731348938.
- **#31** — combined Kick Chat + Download Manager + aria2 runtime, Draft, stacked on #23. Latest exact combined Build: #52732142555 queued.
- **#19/#27** — persistent DownloadQueue and hardening, merged to main.
- **#28/#29/#30** — closed as superseded; do not repeat their work.

## Explicit release gates
1. Pass the live installed-app update/apply/restart/delta/downgrade test.
2. Pass exact-head combined Kick + Download Manager + component inventory tests.
3. Merge #31 into #23's branch and re-run #26 against the final integrated tree.
4. Resolve the Brave-foundation requirement: complete Brave-derived feasibility/migration or get the user's explicit approval for a clearly labeled WebView2 interim release. Do not call WebView2 a Brave fork.
5. Configure the production component signing key securely; do not commit private PEM or publish unsigned manifests.
6. Only after gates pass, bump VERSION to 0.2.0 and publish one official GitHub Release with MSI, Portable ZIP and Velopack assets.

---

# Historical feature notes (superseded by the current snapshot)

## Kick addendum comparison (2026-12-29)
This matrix began as a planning snapshot. Current implementation status is recorded in the later dated sections and `docs/PROJECT_STATUS.md`; older rows are not a statement that every feature remains unimplemented.
| Feature group | Source | vs spec | Module |
|---|---|---|---|
| Quality choice, speed, VOD resume, saved position | MK, KA | Already covered | Player |
| VOD/clip download, quality, destination | MK, KA | Already covered | Downloader |
| Reward/gift popup opening | KM | Already covered (one feature only) | Kick |
| Chat view and customization, compact mode, fonts | MK | Partial | Kick chat |
| Per-channel volume/quality, closest quality, keep quality in background, theater memory, auto quality | MK, KA | Partial | Player |
| Live rewind, delay indicator, jump to live, adaptive speed, precise seek | MK, KA | Partial | Player |
| Stats: resolution, FPS, bitrate, buffer, drops, latency, protocol, ping | KA | Partial | Player diagnostics |
| Organize/filter discovery, remember preferences | MK | Partial | Kick |
| Stream-start notifications, watch time and channel stats | KA | Partial | Kick |
| Chat logs/search, chat stats, user cards, local notes, highlights, copy actions | MK, KA | Missing | Kick chat |
| Moderation log, deleted messages, watchlists, keyword alerts, active chatters, roles/badges | MK, KA | Missing | Kick chat |
| Pause chat, quick messages (send only on user action) | KA | Missing | Kick chat |
| Hide channels/categories | MK | Missing | Kick |
| Brightness/contrast/saturation, flip | MK | Missing | Player |
| Volume booster/compressor | KA | Missing | Player |
| Stream recording with pause/resume | MK | Missing | Downloader |
| Clip history search, saved VOD search, chat markers on timeline | KA | Missing | Player/Kick |

The exact Kick Augmenter package remains reference-only because its redistribution license is not established. PR #32 instead bundles a trimmed uKick 4.0.0.0 derivative under Apache-2.0, pinned to commit `1f8549494986ee0d1f548dda85ad6c0e45c004cb`; see `release/third-party/uKick-NOTICE.txt`.


## User test notes — v0.1.0 (2026-12-29)
- General app/browser operation: reported working.
- YouTube: opened successfully.
- Data folder: user created a folder on D: and configured/selected it for data/database use; exact path and whether this exercised KOMOO's migration UI are unconfirmed.
- Address bar: keyboard Enter navigation works. User requests a visible Go/arrow button and easier address-text selection (clicking the blank area of the field should make selecting/replacing the full address easier; Ctrl+A currently works). UI behavior needs design/verification.
- Page translation: absent/not implemented.
- All other planned features: not tested by user.


## Additional browser UI feedback — 2026-12-30
- User wants a visible arrow/Go button inside or beside the address bar, so a pasted or typed address can be submitted by clicking it as well as pressing Enter. Implemented in PR #3 (pending CI/review).
- User finds replacing the current address inconvenient: clicking the empty area of the address field does not select the full address; currently they need to drag-select or use Ctrl+A. PR #3 adds select-all on first focus and on clicking the empty area after the URL.
- User notes there is no useful home/start page: the current Home control navigates to Kick. PR #3 adds a bilingual start page with Google search and quick links to YouTube, Kick, Google, and GitHub. Links are fixed defaults for now; editable shortcuts remain future work.
- No code change or application test was performed for these suggestions.


- PR #3: https://github.com/krfhednrym/KOMOO/pull/3; branch `chatgpt/browser-address-home-ux`; commit `bde6c992bbca0329f0ebd64a60461cfb4f0ddc10`. Not yet built or run; Actions had not returned a run at checkpoint time.
- PR #2 data-migration CI: GitHub Actions Build run #7 passed; PR remains open and unmerged pending review.


## Kick integration research — 2026-12-30
- Official Kick Public API is the preferred source for documented metadata and authenticated actions. Chat posting and webhook events are documented; receiving webhooks requires a public endpoint, so a desktop-only client still needs a read-only realtime chat adapter.
- KickLib 1.15.0 (MIT, .NET 10 compatible) is the strongest native C# reference for chat/Pusher behavior, but its dependency tree is broad (PuppeteerSharp, PusherClient, WebSocketSharper, RestSharp, Polly, Newtonsoft.Json, etc.). Do not add the whole package until footprint is audited; prefer a narrow isolated transport or selective reviewed reuse.
- KickNetLib is official API/webhook only and appears low-activity; kick-js is TypeScript and unofficial; Kixo is MIT but Electron-based; Kick Logs is Go/ClickHouse/Docker-heavy; KickFlow license not verified. Treat these as feature/protocol references, not app dependencies.
- Full comparison and staged plan: docs/KICK_INTEGRATION_RESEARCH.md. No Kick dependency adopted and no new Kick feature is claimed implemented.


## M3 integration update — PR #8
- Tabs/session restore, tab strip, bookmarks, searchable history, pin/protect, and native WebView2 Memory Saver are in PR #8. The latest head is pending Windows CI and final review.
- Memory Saver defaults on (15 min; configurable 5/10/15/30/60) and uses CoreWebView2.TrySuspendAsync. It preserves page state while the app remains open; after a full restart, sleeping tabs restore from saved URL/title. Audio/video, downloads, pinned/protected tabs, and Kick pages are protected.
- This is not yet released or tested on the user's PC.


## M3 integration status — merged, awaiting user validation
- Integrated PR #8 merged to main as 299de8c3267288a10a00468c85a9568c6c74c22e.
- Windows CI run 52655195349 passed tests, publish, package listing, startup smoke, and artifacts.
- Includes multi-tab/session restore, searchable history, bookmarks, native WebView2 Memory Saver, fullscreen top-edge reveal, migration recovery/cancel, and updater diagnostics.
- Not released or tested on the user's PC yet; memory reduction and real Kick fullscreen behavior remain user-validation items.


## Legacy Kick Chat removal — PR #32
- The old anonymous Pusher transport, chatroom resolver, message parser, read-only WPF chat panel, live Pusher smoke project/workflow, and `PusherClient` dependency have been removed from the PR #32 product branch.
- KOMOO does not include a separate Kick Chat window, a duplicate chat UI, or a standalone chat transport. Kick's native chat remains part of the ordinary Kick website.
- The earlier M4 chat implementation and its CI smoke run are historical only; they are not part of the intended product.


## Kick Augmenter clarification and implementation scope — 2026-12-30
- The intended reference is **Kick Augmenter**, not WesUtil. The user explicitly does not want a separate Kick Chat feature/window or a second chat implementation.
- PR #32 integrates selected functionality into KOMOO's existing browser/player. The proprietary Kick Augmenter package is not copied. A trimmed Apache-licensed uKick derivative provides in-page chat filtering/quick-block, chat layout, danmaku, active-user display, volume/theme and screenshot controls; KOMOO's own module handles quality/volume/VOD memory and the safe Daily Reward dialog monitor.
- The exact Kick Augmenter remains reference-only because its source redistribution license is not established and its privacy disclosure includes sensitive authentication/activity/site data. The uKick-based KOMOO Kick Tools package removes its background worker, popup/options pages, native messaging, alarms and broad optional host permissions; only HTTPS Kick domains and `storage` permission remain.
- PR #32 also wires the Network Usage Monitor to every WebView2 tab using CDP `encodedDataLength`, excluding cache/service-worker responses, and adds a bilingual UI for session/day/week/month/recorded totals and top hosts. Exact-head CI and controlled local HTTP acceptance remain pending.
- PR #32 removes the standalone Kick Chat module and adds a persisted `K+` toolbar toggle for KOMOO Kick Tools plus the separate Daily Reward monitor toggle. Kick Tools remains inside Kick's native page and adds chat filtering/quick-block, chat layout, danmaku, active-user display, volume/theme and screenshot helpers. KOMOO's playback bridge stores per-channel volume/quality and per-VOD position/playback rate, with a 10-second Undo after resume. Daily Reward auto-open occurs once per UTC day and never presses the Claim button. Node behavior tests cover quality isolation, Auto, synthetic-click rejection, VOD Undo and reward-dialog safety. Weekly/event/Drops popup handling and live Kick validation remain open. The last full CI pass was on earlier code head `7d99189`; the new extension package/runtime changes at the current head still need exact-head Windows validation.
- PR #32 remains an unmerged candidate. Windows Build, Real app, and Download engine checks are pending on the latest branch commits. No release or user-PC validation.
- Detailed scope and safety criteria: docs/KICK_EXTENSION_INTEGRATION.md.
