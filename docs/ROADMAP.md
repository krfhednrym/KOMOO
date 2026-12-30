# Roadmap
| M | Content | Accept when |
|---|---|---|
| 1 | Shell, theme, AR/EN, D: folder, one browser tab, CI build | installs and opens Kick on user's PC |
| 2 | In-app delta update | small update arrives without reinstall |
| 3 | Tabs, history, bookmarks, memory saver | PR #8 merged; user verifies tabs restore and memory saver on Windows 10 |
| 4 | Kick module + player | guest live stream with chat; official API metadata + isolated read-only realtime chat transport validated |
| 5 | Data monitor | per-site totals persist; Claude PR #10 core pending review/integration |
| 6 | Downloader + segmented engine | pause/resume survives restart |
| 7 | Passwords, privacy | secrets encrypted on disk |
| 8 | Subtitles/translation | Arabic subtitles on a local file |
| 9 | Upscaling, interpolation | benchmarks on GTX 1650 Ti |

Kick addendum: Player items with M4, chat extras as M4b after basic chat, recording with M6. See FEATURE_MATRIX.md.


## M4 research checkpoint — 2026-12-30
- Kick integration candidates and API surface compared in docs/KICK_INTEGRATION_RESEARCH.md.
- Recommended architecture: official Kick API for documented authenticated actions; isolated read-only Centrifugo/Pusher adapter for guest chat only if the public feed remains usable; existing WebView2/libmpv plan for playback. No new dependency adopted.


## M3 integration checkpoint — 2026-12-30
- PR #8 merged as 299de8c3267288a10a00468c85a9568c6c74c22e; final Windows CI run 52655195349 passed.
- M3 code is integrated, but milestone acceptance remains pending user validation on Windows 10 and a published integrated release.


## M4 Kick chat core checkpoint — 2026-12-30
- PR #13 merged as 252c1a3f248f962076cb0630d0b3a60eb7f72ddd; CI run 52657635135 passed.
- Core service is integrated; acceptance still requires MainWindow chat UI, live Pusher connection/TLS/reconnect verification on Windows 10, and later user validation.


## M4 live Pusher validation — 2026-12-30
- PR #15 merged as 6c196c94dffe88db478845227d5b679d64700f7b; live smoke 52658840693 passed (public chatroom 668, three channel subscriptions, 15 messages/10 seconds, clean disconnect).
- Transport validated on GitHub Windows runner. MainWindow integration and user's Windows 10 validation remain acceptance criteria.


## M4 WPF chat panel component — 2026-12-30
- PR #16 merged as a131ac2d48dc84e48d6e80cf7475b737c0769899; Build run 52660294392 passed.
- The reusable panel is ready, but MainWindow placement and visual validation remain. Keep no-login/read-only behavior.
