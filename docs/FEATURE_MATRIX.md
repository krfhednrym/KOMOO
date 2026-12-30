# Feature status
Shell is built and user-tested at the v0.1.x level. The integrated browser/migration/fullscreen/update batch is in PR #8 and still requires its combined CI/review and a later user test.
| Feature | State |
|---|---|
| Shell, AR/EN, storage, updates | Built; user tested general shell/browser and reports it works; update not tested |
| Browser, data monitor, player, Kick | Browser base was smoke-tested by user; tabs/history/bookmarks/fullscreen/migration/update are merged in main. PR #35 wires actual WebView2 network usage into a UI; PR #32 adds Kick Monitor, per-channel quality, VOD resume/Undo, and volume memory (CI pending). |
| Extension manager, downloader, segmented downloads | PR #32 adds persistent segmented Download Manager UI and pinned aria2 runtime; exact-head CI pending. Component extension manager remains in PR #23. |
| Subtitles/STT/translation, upscaling, interpolation | Not started; user confirms no page translation in v0.1.0 |
| Passwords, privacy, eye comfort, diagnostics | Not started |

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


## Legacy Kick Chat removal — PR #32
- The old anonymous Pusher transport, chatroom resolver, message parser, read-only WPF chat panel, live Pusher smoke project/workflow, and `PusherClient` dependency have been removed from the PR #32 product branch.
- KOMOO does not include a separate Kick Chat window, a duplicate chat UI, or a standalone chat transport. Kick's native chat remains part of the ordinary Kick website.
- The earlier M4 chat implementation and its CI smoke run are historical only; they are not part of the intended product.


## Kick Augmenter clarification and implementation scope — 2026-12-30
- The intended browser add-on reference is **Kick Augmenter** (Chrome Web Store, approx. 1.78 MiB at version 0.0.39), not WesUtil. The user explicitly does not want a separate Kick Chat feature/window or a second chat implementation.
- The user wants selected Kick Augmenter capabilities integrated into KOMOO's existing browser/player, not the extension copied wholesale. Priority is Kick Monitor (surface gift/daily-reward/drop popups; optional user-controlled claim behavior), local VOD position/resume, and per-channel quality/volume memory. Other player/chat conveniences are later and must not duplicate Kick's native chat.
- Kick Augmenter is currently a functional reference only. Its store privacy disclosure includes authentication information, location, user activity, personally identifiable information, and website content. No package/code is being redistributed until exact license/source and privacy behavior are verified.
- PR #32 removes the separate Kick Chat window and PusherClient transport. It adds a first-party Kick Monitor toggle that auto-opens Kick's native Daily Reward dialog once per UTC day using a profile-shared localStorage flag; it never presses the Claim button. The same branch stores per-channel volume, per-channel quality selection via Kick's native stream_quality key, and per-VOD position/playback rate with a visible Undo affordance. Weekly/event/drop popup handling remains open. Exact-head Windows CI and live Kick validation are pending.
- PR #32 remains an unmerged candidate. Windows Build, Real app, and Download engine checks are pending on the latest branch commits. No release or user-PC validation.
- Detailed scope and safety criteria: docs/KICK_EXTENSION_INTEGRATION.md.


## Usage Monitor implementation — PR #35
- PR #35 adds a WebView2 Network-domain adapter for every browser tab, a testable Core NetworkUsageTracker, and a bilingual Usage Monitor window with session/today/7-day/30-day/lifetime totals, top hosts, and confirmed clear.
- It stores host names, byte counts and timestamps only; full URLs, query strings, headers, cookies, tokens and page content are not persisted. Disk-cache, service-worker and prefetch-cache responses are excluded.
- It measures KOMOO browser traffic only, not Windows-wide/ISP usage. aria2 transfers run in a separate process and are not included. Redirect overhead is attributed to the final response host.
- Core tracker tests and a real-app loopback HTTP payload test are added. Windows CI is pending; do not mark released or user-tested.
