# Feature status
All "Designed" at high level or "Not started". Nothing implemented/built/tested.
| Feature | State |
|---|---|
| Shell, AR/EN, storage, updates | Designed |
| Browser, data monitor, player, Kick | Designed |
| Extension manager, downloader, segmented downloads | Not started |
| Subtitles/STT/translation, upscaling, interpolation | Not started |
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
