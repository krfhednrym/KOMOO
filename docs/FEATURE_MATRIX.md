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
Nothing below is implemented. "Covered" means covered by the master prompt. Sources: MK = Mo'Kick, KA = Kick Augmenter, KM = Kick Monitor.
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

Source availability and license of Mo'Kick, Kick Augmenter and Kick Monitor: **not verified**. Until verified: feature reference only, no code.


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


## M4 Kick chat core status — merged, awaiting UI and live validation
- PR #13 merged to main as 252c1a3f248f962076cb0630d0b3a60eb7f72ddd.
- Read-only anonymous Pusher transport, public chatroom resolver/manual ID fallback, message/sender/badge/deleted-message mapping, and emote segmentation are integrated.
- PusherClient 2.2.1 increased the self-contained win-x64 artifact by 385,689 bytes (~0.59%); full KickLib was rejected due Puppeteer dependencies and +3.7MB footprint.
- Not UI-integrated, not live-tested against Kick, and not tested on user's PC. No release until these checks are completed.


## M4 live transport verification — 2026-12-30
- PR #15 merged as 6c196c94dffe88db478845227d5b679d64700f7b; includes explicit Pusher subscription confirmation.
- Live smoke run 52658840693 passed against public chatroom 668: all three channels subscribed, 15 messages observed in 10 seconds, no message content logged, clean disconnect.
- GitHub Windows runner only; Windows 10 user-PC validation and UI integration remain pending.


## M4 chat panel component — merged, awaiting MainWindow host
- PR #16 merged as a131ac2d48dc84e48d6e80cf7475b737c0769899.
- Reusable bilingual read-only WPF panel is in `src/Komoo.App/Controls/KickChatPanel.cs`; bounded/batched UI updates and theme integration included.
- Build run 52660294392 passed; +9,559 bytes to artifact. Not yet placed in MainWindow or visually tested; Claude owns host integration.
