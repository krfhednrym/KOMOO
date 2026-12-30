# Dependencies and licenses
Added: Microsoft.Web.WebView2 1.0.4443.33 (Microsoft license), Velopack 1.2.161 and vpk (MIT), .NET 10.
| Candidate | License (verify at adoption) | Source | Purpose |
|---|---|---|---|
| Kicker (reference) | MIT, (c) 2026 Melih Şahin Yıldız | github.com/lechixy/Kicker | features/API reference |
| TubeSize (reference) | MIT, (c) 2026 Mohamed Sayed | github.com/MohamedSayed0573/TubeSize_Extension | data estimation |
| .NET / WPF | MIT | github.com/dotnet/wpf | UI |
| WebView2 SDK | Microsoft license | NuGet | browser |
| Velopack | MIT | github.com/velopack/velopack | updates |
| libmpv | GPL or LGPL by build | github.com/mpv-player/mpv | player |
| yt-dlp / FFmpeg / aria2c | Unlicense / LGPL-GPL / GPL | upstream | downloads |
If code is copied from a reference, keep its copyright and MIT text here and in the file.
| Mo'Kick, Kick Augmenter, Kick Monitor | not verified | store pages | feature reference only |


## Kick integration candidates reviewed (2026-12-30)
| Candidate | License / compatibility | Status |
|---|---|---|
| Official Kick Public API | Official docs; OAuth 2.1 and documented REST/webhook surface | Preferred for documented operations; no package required |
| KickLib 1.15.0 | MIT; .NET 8/9/10/11; ~981 KB package, broad transitive dependencies | Research reference only pending footprint audit; contains unofficial Pusher endpoints |
| KickNetLib 1.0.1 | MIT; .NET 8/9; low activity, webhook-oriented | Reference only; no direct guest read-chat transport |
| kick-js | MIT; TypeScript/Node; unofficial realtime chat | Protocol reference only; do not add Node runtime |
| Kixo | MIT; Electron/React | Feature reference only; incompatible with lightweight WPF target |
| Kick Logs | MIT; Go + ClickHouse + Docker | Data model reference only; too heavy for embedding |
| KickFlow | License not verified | Feature reference only; no code reuse |
See docs/KICK_INTEGRATION_RESEARCH.md for sources, limits, and recommendation. No new third-party Kick package has been adopted.


## Download engine alternatives reviewed (2026-12-30)
- aria2 1.37.0: GPL-2.0-or-later. Used by Claude's downloader proof-of-concept as a separate process; official Windows x64 ZIP is about 5.5 MB in current package listings. Include the license and source link if bundled.
- aria2-next 3.1.5: GPL-2.0-or-later. Actively maintained alternative; not selected because it uses a persistent state-dir/checkpoint model and does not import the original aria2 .aria2 control files. Windows x64 v3.0.8 asset was listed at about 18.3 MB; exact v3.1.5 size not verified.
- Comparison and acceptance criteria: docs/DOWNLOAD_ENGINE_COMPARISON.md. No aria2-next binary or dependency has been adopted.
