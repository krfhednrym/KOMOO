# Feature status
Shell is built and user-tested at the v0.1.x level. The integrated browser/migration/fullscreen/update batch is in PR #8 and still requires its combined CI/review and a later user test.
| Feature | State |
|---|---|
| Shell, AR/EN, storage, updates | Built; user tested general shell/browser and reports it works; update not tested |
| Browser, data monitor, player, Kick | Browser base smoke-tested by user; address/home UX implemented; integrated tabs/history/bookmarks/fullscreen/migration/update work is in PR #8 pending combined CI and user validation. Data monitor core is in Claude PR #10; Kick/player features remain unimplemented |
| Extension manager, downloader, segmented downloads | Not started |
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


## Kick Augmenter clarification and implementation scope — 2026-12-30
- The intended browser add-on reference is **Kick Augmenter** (Chrome Web Store, approx. 1.78 MiB at version 0.0.39), not WesUtil. The user explicitly does not want a separate Kick Chat feature/window or a second chat implementation.
- The user wants selected Kick Augmenter capabilities integrated into KOMOO's existing browser/player, not the extension copied wholesale. Priority is Kick Monitor (surface gift/daily-reward/drop popups; optional user-controlled claim behavior), local VOD position/resume, and per-channel quality/volume memory. Other player/chat conveniences are later and must not duplicate Kick's native chat.
- Kick Augmenter is currently a functional reference only. Its store privacy disclosure includes authentication information, location, user activity, personally identifiable information, and website content. No package/code is being redistributed until exact license/source and privacy behavior are verified.
- PR #32 removes the separate Kick Chat window and adds a first-party Kick Monitor toggle. It auto-opens Kick's native Daily Reward dialog once per UTC day when the top-bar button becomes `Claim Reward`; it does not press the Claim button. The same branch stores per-channel volume and per-VOD position/playback rate locally. Per-channel quality selection memory has now been added using Kick's native stream_quality storage contract; weekly/event/drop popup handling remains unimplemented. All new behavior awaits exact-head CI and live Kick validation. MIT attribution: docs/KICK_QUALITY_LICENSE_NOTICE.md.
- Current PR #32 head d0aadee8770ba8b5d84354c77d99c0016a26fa9c; Windows Build, Real app, and Download engine checks are queued/in progress. No release or user-PC validation.
- Detailed scope and safety criteria: docs/KICK_EXTENSION_INTEGRATION.md.
