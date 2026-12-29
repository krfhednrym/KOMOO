# Feature status
Only the shell is implemented.
| Feature | State |
|---|---|
| Shell, AR/EN, storage, updates | Built; user tested general shell/browser and reports it works; update not tested |
| Browser, data monitor, player, Kick | Browser smoke-tested by user (YouTube opened); keyboard Enter navigation works; other Kick/player features not tested |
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
- User wants a visible arrow/Go button inside or beside the address bar, so a pasted or typed address can be submitted by clicking it as well as pressing Enter.
- User finds replacing the current address inconvenient: clicking the empty area of the address field does not select the full address; currently they need to drag-select or use Ctrl+A. Improve the field interaction so selecting/replacing the whole address is straightforward; confirm exact click behavior during implementation.
- User notes there is no useful home/start page: the current Home control navigates to Kick. They would like a proper home page with shortcuts and a search field (or similar useful starting content). Treat this as a proposed browser feature for planning, not as implemented functionality.
- No code change or application test was performed for these suggestions.
