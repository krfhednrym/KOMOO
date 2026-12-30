# Kick quality-memory reference attribution

KOMOO's small per-channel quality-memory hook is an independently written adaptation of the storage-layer technique described by **Quality Lock for Kick** (anyrobert), licensed under the MIT License.

Only the general storage-layer approach is used: retain a per-channel preference and preserve Kick's native `sessionStorage.stream_quality` value when the player clears it. KOMOO does not include the reference extension's UI, popup, browser-extension bridge, player-store prototype hook, or complete source files.

Upstream reference: https://github.com/anyrobert/kick-quality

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
