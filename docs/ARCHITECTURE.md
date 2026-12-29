# Architecture (proposal — awaiting approval)
```mermaid
flowchart TD
  UI["Shell: WPF (AR/EN, dark)"] --> Core["Core: settings, storage on D:, logs, module contracts"]
  Core --> Br["Browser: WebView2"]
  Core --> Kick["Kick module"]
  Core --> Play["Player: libmpv"]
  Core --> Dl["Downloader: yt-dlp, FFmpeg, aria2c"]
  Core --> Net["Data monitor: DevTools protocol + SQLite"]
  Core --> Sub["Subtitles: captions, then STT + translation"]
  Core --> Sec["Passwords (DPAPI) + ad blocking"]
  Up["Velopack + GitHub Releases"] --> UI
  Br --> Net
  Kick --> Play
  Play --> Sub
```
## Updates (user requirement)
- Velopack: in-app update button; downloads delta packages; installs per-user in a chosen folder; old packages cleaned up.
- Third-party tools and AI models live in the D: data folder, updated separately, only on request.
- Manual fallback: download the release file from GitHub. Dropping a loose zip into the program folder is NOT planned (no integrity check, easy to break).
## Kicker reuse
Kotlin/Compose/Media3 code cannot run natively here. Reuse: feature list, endpoint and chat-socket knowledge, MIT notice. Do not copy its app User-Agent spoofing; use the user's own WebView2 session.
## TubeSize reuse
TubeSize counts Content-Length via webRequest and skips cached responses. KOMOO: DevTools `Network` events give encoded bytes per request (to verify in M5); port HLS bandwidth estimation. Measured and estimated are shown separately. Only KOMOO traffic is counted.

## Kick addendum
No new modules: features map into Kick, Player and Downloader; chat history/notes use the SQLite store. Each extra is individually switchable.
