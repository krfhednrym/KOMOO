# Dependencies and licenses
Added: Microsoft.Web.WebView2 1.0.4443.33 (Microsoft license), Velopack 1.2.161 and vpk (MIT), .NET 10.
| Candidate | License (verify at adoption) | Source | Purpose |
|---|---|---|---|
| Kicker (reference) | MIT, (c) 2026 Melih Şahin Yıldız | github.com/lechixy/Kicker | features/API reference |
| TubeSize (reference) | MIT, (c) 2026 Mohamed Sayed | github.com/MohamedSayed0573/TubeSize_Extension | data estimation |
| uBlock Origin Lite 2026.1228.1533 (bundled, unmodified) | GPL-3.0 | github.com/uBlockOrigin/uBOL-home | ad blocking |
| .NET / WPF | MIT | github.com/dotnet/wpf | UI |
| WebView2 SDK | Microsoft license | NuGet | browser |
| Velopack | MIT | github.com/velopack/velopack | updates |
| libmpv | GPL or LGPL by build | github.com/mpv-player/mpv | player |
| yt-dlp / FFmpeg / aria2c | Unlicense / LGPL-GPL / GPL | upstream | downloads |
If code is copied from a reference, keep its copyright and MIT text here and in the file.
| Mo'Kick, Kick Augmenter, Kick Monitor | not verified | store pages | feature reference only |

## TubeSize code adapted
`src/Komoo.Core/Usage/HlsEstimator.cs` adapts variant selection/estimation from TubeSize `hlsParser.ts` (3cf8e20).
MIT License, Copyright (c) 2026 Mohamed Sayed. Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions: The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software. THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
