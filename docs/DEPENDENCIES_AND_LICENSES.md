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
| Official Kick Public API | Official docs; OAuth 2.1 and documented REST/webhook surface | Authoritative API, but token exchange requires client_secret; desktop use needs a trusted backend or user-supplied credentials; not suitable for anonymous guest chat by itself |
| KickLib 1.16.1 | MIT; full package includes PuppeteerExtraSharp/PuppeteerSharp and broad API dependencies on net10; prototype increased win-x64 artifact by 3.7 MB | Rejected for lightweight MVP; use only as a research reference, not a dependency |
| KickNetLib 1.0.1 | MIT; .NET 8/9; low activity, webhook-oriented | Reference only; no direct guest read-chat transport |
| KickLib.Client subproject | MIT; .NET 10; pinned upstream commit `ec6417211d053dd03cadfe16cb3af05049ab2aa0`; 52 source files, PusherClient 2.2.1 + logging/regex | Lightweight-source fallback if full KickLib publish footprint is unacceptable; requires preserving upstream MIT notice |
| PusherClient 2.2.1 | MIT; 144 KB NuGet package; .NET Standard 1.3; used by KickLib.Client; last NuGet release 2022-12-20 | Integrated in PR #13 for anonymous read-only Kick Pusher chat; win-x64 artifact +385,689 bytes (~0.59%); live TLS/reconnect validation still required |
| StreamChatOverlay | MIT; WPF/.NET 9; anonymous read-only Kick chat reference using KickLib 1.10.0 | Reference only; do not reuse its Twitch/overlay UI dependencies |
| kick-js | MIT; TypeScript/Node; unofficial realtime chat | Protocol reference only; do not add Node runtime |
| Kixo | MIT; Electron/React | Feature reference only; incompatible with lightweight WPF target |
| Kick Logs | MIT; Go + ClickHouse + Docker | Data model reference only; too heavy for embedding |
| KickFlow | License not verified | Feature reference only; no code reuse |
See docs/KICK_INTEGRATION_RESEARCH.md for sources, limits, and recommendation. Full KickLib was rejected after measuring +3.7 MB and confirming Puppeteer dependencies on net10. PusherClient 2.2.1 is integrated in main via PR #13; PR #15 passed a hosted Windows live smoke (chatroom 668, three channels, 15 messages/10 sec, clean disconnect). User-PC Windows 10 acceptance and MainWindow panel wiring remain. Do not embed a shared Kick client_secret, scrape browser cookies, or add chat-send/moderation actions to the anonymous MVP.


## Download engine alternatives reviewed (2026-12-30)
- aria2 1.37.0: GPL-2.0-or-later. Integrated in main via PR #12 as a separate-process segmented/resumable engine; official Windows x64 ZIP is about 5.5 MB in current package listings. Saved queue PR #19 is still open and not UI-wired. Include the license and source link if bundled.
- aria2-next 3.1.5: GPL-2.0-or-later. Actively maintained alternative; not selected because it uses a persistent state-dir/checkpoint model and does not import the original aria2 .aria2 control files. Windows x64 v3.0.8 asset was listed at about 18.3 MB; exact v3.1.5 size not verified.
- Comparison and acceptance criteria: docs/DOWNLOAD_ENGINE_COMPARISON.md. No aria2-next binary or dependency has been adopted.

## TubeSize code adapted
`src/Komoo.Core/Usage/HlsEstimator.cs` adapts variant selection/estimation from TubeSize `hlsParser.ts` (3cf8e20).
MIT License, Copyright (c) 2026 Mohamed Sayed. Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions: The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software. THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.


## Actual integrated dependencies and obligations — reconciled 2026-12-30
| Component | Version / source | License | Status / obligation |
|---|---|---|---|
| Microsoft.Web.WebView2 | 1.0.4443.33 NuGet | Microsoft license | Actual current browser runtime; not a Brave fork |
| Velopack / vpk | 1.2.161 NuGet/tool | MIT | Actual Core updater/packaging path in PR #23/#26; verify MSI/delta/update behavior before release |
| aria2 | 1.37.0 Windows x64 binary | GPL-2.0-or-later | Actual segmented downloader engine in main (#12); saved queue PR #19 open; ship license/source offer and preserve notices |
| PusherClient | 2.2.1 NuGet | MIT | Actual read-only Kick chat transport; hosted Windows live smoke passed; user-PC and UI integration pending |
| TubeSize HLS parser adaptation | Source commit 3cf8e20 | MIT | Actual HLS estimator adaptation in Usage core; preserve attribution/license text |
| uBlock Origin Lite | 2026.1228.1533 source package | GPL-3.0 | CI probe/component candidate only; do not ship as a production component until signed feed/key and license/source obligations are satisfied |
| .NET / WPF | .NET 10 | MIT / .NET project license terms | Actual app host |

Not adopted / proposal only: libmpv, LibVLCSharp, yt-dlp, FFmpeg, RIFE, Anime4K/FSRCNNX, Whisper, Qwen, browser engines other than current WebView2. Recheck licenses and version-specific obligations before adoption.
