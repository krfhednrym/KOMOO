# Kick quality-memory attribution

KOMOO's small Kick quality-memory hook uses the documented-by-projects storage-layer approach of setting Kick's native `sessionStorage.stream_quality` key and preserving a user-selected resolution when Kick clears it. The current KOMOO implementation is a reduced, independently written adaptation: it stores a namespaced per-channel preference, observes trusted selections in Kick's native quality menu, and does not include the original player-store prototype hook or popup UI.

References reviewed:
- **Quality Lock for Kick** — anyrobert, MIT: https://github.com/anyrobert/kick-quality
- **Kick Lock Best Quality & Auto-Resume VOD's (fixed)** — Trilla_G, GreasyFork source marked MIT: https://greasyfork.org/en/scripts/603216-kick-lock-best-quality-auto-resume-vod-s-fixed/code

The complete MIT notice from the first reference is preserved below.

## MIT License

Copyright (c) 2026 anyrobert

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
