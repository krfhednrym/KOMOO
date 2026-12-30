# Feature status — reconciled 2026-12-30

This is the current snapshot. Historical notes below are retained for traceability; use `docs/PROJECT_STATUS.md` and `docs/TESTING_REGISTER.md` for exact branch/CI evidence.

## Current release
- Latest public stable release on `main`: **v0.1.1**.
- No new release has been published, merged, or installed on the user's PC.
- Do not ask for intermediate builds; wait for the complete integrated KOMOO milestone and managed update path.

## Integrated candidate scope
| Feature | Current implementation | Validation / remaining |
|---|---|---|
| Browser shell | WPF + WebView2; tabs/session, bookmarks/history, memory saver, fullscreen and Home UX | Not a Brave fork. Brave-derived browser foundation remains P0 Issue #24 and a release gate unless user explicitly accepts a WebView2 interim product. |
| Core updater / migration | Velopack Core update path; guided portable ZIP → managed MSI handoff | PR #26 exact-head Windows acceptance passed: MSI install, profile and D: data preservation, full bootstrap, real v2→v3 delta apply/restart, manual downgrade/restart. Corrupt-package recovery is not tested. Integrated PR23+PR26+PR32 retest remains required. |
| Component updater | Signed manifest/package validation; independent component status, enable/disable and rollback | Windows build/UI acceptance passes. Production downloads remain fail-closed until public key, Actions private-key secret and signed feed are configured. |
| Ad/tracker blocking | uBlock Origin Lite component lifecycle | WebView2 runtime enable/disable/update/rollback probe passes; not a guarantee of universal ad or in-stream ad removal. |
| Kick Tools / playback memory | Trimmed Apache-2.0 uKick derivative; per-channel quality/volume; per-VOD restore with Undo; once-daily reward dialog open without auto-claim | Package/runtime and real-app UI tests pass. Live Kick page/account validation and weekly/event/Drops handling remain open. |
| Download Manager | Persistent queue, aria2 1.37.0, segmented engine, pause/resume/remove, progress and actionable errors | Engine tests pass. Real-app UI loopback transfer completed and SHA-256 matched; full-app restart persistence test is being validated. |
| Network Usage Monitor | Per-tab WebView2 CDP tracker; host-only byte ledger; cache/service-worker exclusion; bilingual UI | Core and UI tests pass. Controlled local HTTP payload/redirect/cache validation of usage-byte accounting remains open. |
| General extension management | Component framework exists; Chrome extension import/compatibility UX is incomplete | Not ready to claim complete. |
| Subtitles, translation, password manager, privacy/fingerprint UI, video upscaling/FPS | Planned modules; separate core work exists for subtitles/password vault but is not wired into app UI | Not complete as user-facing features. |

## User acceptance / release gates
1. Complete the integrated Windows CI run after combining PR #23 + #26 + #32.
2. Validate managed updater failure/corrupt-package recovery and production signing/feed controls.
3. Resolve the Brave foundation requirement (Issue #24) or obtain explicit approval for a clearly labelled WebView2 interim release.
4. Complete live Kick and controlled Usage Monitor byte-accounting validation.
5. Perform one stable user acceptance cycle only after the original app and its managed update path are integrated; no repeated ZIP test builds.
6. Publish one official release only after the gates pass.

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
