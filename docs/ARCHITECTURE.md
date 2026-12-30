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


## Kick integration implementation direction (research only)
- Official API adapter: HttpClient + OAuth 2.1 with minimal scopes; token material protected with DPAPI; use only documented endpoints for authenticated actions.
- Guest chat: isolated read-only realtime transport behind a module interface; current public Centrifugo/Pusher behavior is unofficial and may change. Add reconnect/backoff, bounded queues and fixtures; do not make it a hard dependency of browser/player startup.
- Player: reuse existing WebView2/libmpv path; no private stream URL scraping or User-Agent spoofing.
- Chat data: bounded SQLite history, user notes, keyword filters and watchlists; moderation/write actions require explicit user confirmation.
- Research details and candidates: docs/KICK_INTEGRATION_RESEARCH.md. No package selected yet.


## Browser Memory Saver
- The integrated browser uses CoreWebView2.TrySuspendAsync for inactive hidden WebViews after the configured idle threshold (default 15 minutes; choices 5/10/15/30/60).
- WebView2 suspension is best effort; it pauses renderer timers/animations and can reduce memory, while preserving page state in the current app session. The WebView resumes when made visible. The app checks audio/video, active downloads, pinned/protected flags, and conservatively excludes Kick pages.
- If the app is restarted, only the persisted URL/title/session metadata is available for sleeping tabs; the in-memory renderer state is not persisted.
- The user can toggle Memory Saver from the toolbar; disabling it resumes already suspended in-session tabs.
