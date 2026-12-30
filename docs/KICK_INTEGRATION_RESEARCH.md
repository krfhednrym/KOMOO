 > **Historical note (2026-12-30):** The anonymous Pusher chat transport researched below was removed from the active PR #32 candidate after the user clarified that KOMOO must not contain a separate Kick Chat feature. This document is retained only as historical research; none of the chat transport, resolver, parser, panel, or PusherClient dependency is part of the intended product.

# Kick integration research — 2026-12-30

## Executive recommendation

Do not add a large desktop/chat application or a Node/Electron runtime to KOMOO. Keep the Kick integration native to the existing .NET 10 + WPF + WebView2 architecture:

1. Use Kick's official Public API for documented channel/category/user/livestream metadata and authenticated actions. Add OAuth only when the user enables an account feature; store tokens with Windows DPAPI and request the minimum scopes.
2. For guest read-only live chat, prototype a small isolated C# transport over Kick's public realtime feed (Centrifugo/Pusher). This is currently undocumented/unofficial, so hide it behind an interface, add reconnect/backoff and protocol tests, and make it independently switchable. Do not treat it as a stable official API.
3. Keep playback in current WebView2 for now; libmpv remains a proposal only and has not been adopted. Do not scrape or spoof private stream URLs.
4. Store bounded chat history, local notes, highlights and watchlists in the existing SQLite/data-folder architecture. Any send/delete/ban/timeout action must require an explicit user click; no automated claiming, purchasing, or moderation.

No third-party package is approved for adoption yet. First make a small read-only connection proof-of-concept and measure its deployed dependency footprint.

## Credential and desktop-client constraint — important clarification
The official OAuth docs require a client_secret in the token exchange for both the App Access Token (client_credentials) and User Access Token (authorization_code + PKCE). The authorization flow also requires an exact redirect URI, state, and S256 code challenge. A distributed desktop client must not embed a shared client_secret. Therefore:
- Official API access from KOMOO is only safe if a trusted backend holds the app secret, or the user explicitly configures their own Kick app credentials locally (with DPAPI protection and clear setup instructions).
- Do not ship a shared Kick client_secret in the installer, config defaults, source, or CI artifacts.
- Without a backend or user-provided credentials, the guest/no-login MVP must rely on public web/realtime endpoints, which are unofficial and must remain isolated and replaceable.
- Official send/moderation operations should be deferred until a secure credential architecture exists; never fall back to scraping a logged-in WebView2 session or copying its cookies.
- This constraint does not invalidate the official API as the documented source; it changes how a desktop client can authenticate to it.

## Official platform surface

Kick's developer documentation and Swagger expose OAuth 2.1, channel/category/user/livestream endpoints, chat posting/deletion, moderation actions, and event subscriptions. The documented chat endpoint is for posting; chat-message events are delivered to a configured public webhook URL. This is useful for authenticated actions and server-side event relays, but a desktop-only client cannot receive those webhooks directly without a public relay. The currently documented API does not provide a direct public read-chat WebSocket endpoint.

- Official developer documentation: https://docs.kick.com/
- Official API Swagger: https://api.kick.com/swagger/index.html
- Official developer introduction: https://help.kick.com/en/articles/8159966-kick-dev

## Candidate comparison

| Candidate | What it does well | License / maintenance evidence | KOMOO compatibility and footprint | Limits / integration effort | Recommendation |
|---|---|---|---|---|---|
| Kick Public API (official) | OAuth 2.1; channel/category/user/livestream metadata; chat send/delete; moderation; event subscriptions/webhooks | Official API/docs; Swagger lists documented endpoints | Native HttpClient in .NET 10; negligible runtime overhead; Windows 10 compatible | Requires OAuth/scopes for account actions; webhooks require a public receiver; no documented desktop read-chat stream | **Use as the authoritative source** for documented operations |
| KickLib 1.15.0 | C# SDK; real-time chat reader; Pusher client; message/deleted/ban/sub/host/pinned events; official and unofficial endpoints | MIT; NuGet 1.15.0 last updated 2026-11-25; 163 GitHub commits; .NET 8/9/10/11 targets | Native .NET 10 compatibility; package itself ~981 KB | Transitive dependencies include PuppeteerSharp/PuppeteerExtraSharp, PusherClient, WebSocketSharper, RestSharp, Polly, Newtonsoft.Json and others. Several endpoints are explicitly unofficial/reverse-engineered. Likely too much dependency surface for a lightweight desktop app. | **Best .NET reference/prototype candidate**, but do not add the full package without a dependency/size audit. Prefer a narrow adapter or selective MIT-attributed reuse after review |
| KickNetLib 1.0.1 | C# official API and webhook validation; chat-message and stream-status webhook events | MIT; repository has 9 commits and 3 stars; NuGet package last updated 2025-03-17 | Native .NET 8/9; small conceptual fit | Webhook receiver expects a public HTTP endpoint; no public read-chat socket. Low recent maintenance/activity and TODO tests. | API/webhook reference only; not selected |
| kick-js | TypeScript Kick chat client; read-only chat mode; read/write chat and moderation | MIT; about 63 GitHub stars; active community project | Requires Node/TypeScript runtime or protocol port; adds another runtime if used directly | Uses unofficial realtime chat behavior; project notes it will move to official docs when official message WebSocket support exists. | Protocol/behavior reference only; no Node runtime in KOMOO |
| Kixo | Rich desktop chat feature reference: multiple channels, history/search, badges/emotes, deleted-message context, filters, user cards and moderation | MIT; very early repository (19 commits, 1 star at research time) | Electron + electron-vite + React 19; incompatible with KOMOO's lightweight WPF stack | Requires Electron and an auth-proxy or user-supplied Kick app credentials. Uses Centrifugo with Pusher fallback for read chat and public web endpoints for chatroom/history/emotes/user cards. | **Feature and architecture reference only**, not a dependency or codebase to embed |
| Kick Logs | Self-hosted chat archive, message search, channel/user analytics | MIT; recent community project | Go API + ClickHouse + Docker Compose; heavy services and separate web UI | Much heavier than the target device/app; designed as a server deployment, not an embedded library | Feature/schema reference only; do not deploy inside KOMOO |
| KickFlow | Moderation-context preservation and player quality-of-life controls | License not verified in this review; no reuse until a clear LICENSE is found | Chrome MV3/TypeScript extension; would require a separate extension/content-script layer | DOM/event hooks are site-version-sensitive; browser extension architecture differs from KOMOO | Feature reference only; do not copy code |

## Suggested staged implementation

### M4a — read-only Kick channel and chat foundation
- Resolve a channel and public metadata through documented endpoints where available.
- Prototype a read-only realtime chat adapter with reconnect/backoff, cancellation, bounded message queue, and protocol fixtures.
- No credentials required for guest read-only mode if the public feed permits it.
- Keep WebView2 as the stream player; chat panel is separate and optional.
- Store recent chat history in SQLite with a configurable retention cap.

### M4b — user-facing chat tools
- Search/filter history, copy message/username, local user notes, highlights, keyword alerts, compact mode, font/appearance controls, and role grouping where metadata is actually available.
- Deleted/moderated message context only when the feed exposes it; never claim complete moderation logs if the platform does not send them.
- Send messages, delete, timeout, or ban only after explicit user action and only through documented scopes/endpoints.
- Avoid automatic quick-message sending, automatic claims, purchases, subscriptions, or moderation.

### M4c — player enhancements
- Reuse the planned libmpv/player module for brightness/contrast/saturation, flip, precise seek, volume, quality memory, VOD resume, and diagnostics.
- Implement each feature only where the active playback backend exposes a reliable control/metric.
- Keep stream recording/download in the Downloader milestone and apply its existing legal/permission checks.

## Risks and acceptance checks

- Kick may change undocumented realtime endpoints; adapter must fail gracefully and never break the browser/player.
- Do not spoof browser User-Agent or copy account/session secrets from WebView2.
- Keep official API OAuth scopes minimal; never embed a client secret in the distributed desktop binary.
- Verify all dependency licenses and transitive package sizes before adoption.
- Test on Windows 10 and the target low-memory laptop; measure idle RAM, live-chat RAM growth, reconnect behavior and CPU.
- Do not expose private user data in logs; redact tokens and keep chat-history retention configurable.

Credential reference: https://docs.kick.com/getting-started/generating-tokens-oauth2-flow (App Access Token requires client_id + client_secret; User Access Token exchange requires code_verifier + client_secret; PKCE uses S256).


## Additional working reference found — StreamChatOverlay
Repository: https://github.com/uruskan/StreamChatOverlay (MIT, updated 2026-03-19, WPF/.NET 9).
- It demonstrates anonymous, read-only Kick chat with no login. Its Kick service resolves the chatroom ID from `/api/v2/channels/{slug}` (with v1 fallback), then uses KickLib's Pusher WebSocket client.
- It parses message content/emote fragments and maps sender name/color/time; its README explicitly distinguishes the chatroom ID from the top-level channel ID and documents a manual fallback when Cloudflare blocks the endpoint.
- Its full app is not a good dependency: it also brings TwitchLib, CommunityToolkit.Mvvm, H.NotifyIcon, and WpfAnimatedGif. We only need its Kick transport approach and parser behavior.
- The repository is a useful real-world validation of the no-login/read-only requirement; do not copy its overlay UI or Twitch dependencies.

## Kick transport shortlist (updated 2026-12-30)
1. **KickLib full NuGet 1.16.1** — MIT, actively updated (upstream commit ec6417211d053dd03cadfe16cb3af05049ab2aa0, 2026-12-26), targets .NET 10. It exposes public Pusher chat events and is the lowest implementation effort. Its .NET 10 dependency group includes PuppeteerExtraSharp and PuppeteerSharp, plus several API/HTTP/Polly/JSON packages unrelated to chat. This is too broad for KOMOO's lightweight guest-chat feature.
2. **KickLib.Client source subproject only** — MIT, same upstream commit, separate project targeting .NET 10; 52 source files. Uses PusherClient 2.2.1 plus logging/regex support and avoids the full KickLib API dependency tree. It is a viable pinned-source option, but requires vendoring 52 files and preserving the upstream MIT notice.
3. **PusherClient 2.2.1 directly** — MIT, approximately 144 KB NuGet package, last NuGet release 2022-12-20; brings NaCl.Net/Newtonsoft/WebSocket4Net. The upstream GitHub tag 2.3.1 (2025-10-02) fixes TLS 1.2 by forcing it but has no NuGet release asset. KOMOO maintains its own Kick event models, bounded reconnect/connection state, and message parser. Validate 2.2.1 against a real Kick Pusher endpoint on Windows 10 before release.
4. **Native ClientWebSocket** — no package dependency, but KOMOO would own Pusher protocol handshake, heartbeat/ping-pong, subscriptions, reconnect/backoff, and all Kick event parsing. Highest maintenance risk.
5. **StreamChatOverlay** — MIT WPF/.NET 9 reference implementation; useful for proving the public chat flow and chatroom-ID fallback, but not a dependency to embed.

### Recommendation for the prototype
Reject the full KickLib NuGet package for the lightweight MVP: its net10 dependency group includes PuppeteerExtraSharp/PuppeteerSharp, and the prototype increased the self-contained win-x64 artifact by 3,706,354 bytes (~5.6%). Prefer a small adapter over PusherClient 2.2.1 directly (MIT, 144 KB NuGet package; KickLib.Client itself uses this version) and KOMOO-owned System.Text.Json DTOs. This avoids importing KickLib's Puppeteer/API dependency tree while retaining the proven Pusher transport. Measure the new artifact size before merge. If maintaining the adapter becomes too costly, use the pinned KickLib.Client source subset (52 files, MIT) as the fallback. Keep the interface read-only and anonymous; use a validated channel slug and public chatroom-ID resolver with a manual ID fallback. Do not implement chat sending, moderation, OAuth, cookies, or browser-session scraping in this MVP.


## Dependency correction — full KickLib rejected
NuGet's current KickLib 1.15.0 dependency page lists PuppeteerExtraSharp and PuppeteerSharp under the net10.0 group (alongside FluentResults, JsonSubTypes, Microsoft.Extensions.Http/Polly, Newtonsoft.Json, Otp.NET, Polly, PusherClient, and WebSocketSharper). The earlier assumption that Puppeteer was absent from the net10 group was incorrect. The KickLib 1.16.1 prototype's win-x64 artifact grew from 65,663,517 bytes to 69,369,871 bytes (+3,706,354 bytes). The full package is therefore rejected for the lightweight MVP. Use PusherClient directly for the next prototype.


## Prototype outcome — 2026-12-30
- The direct PusherClient 2.2.1 prototype was merged via PR #13 (commit 252c1a3f248f962076cb0630d0b3a60eb7f72ddd).
- Windows CI run 52657635135 passed. The self-contained win-x64 artifact increased by 385,689 bytes (~0.59%) versus the pre-Kick baseline.
- This validates the dependency footprint, compilation and a live public feed on a hosted Windows runner: public chatroom 668, three channel subscriptions, 15 messages in 10 seconds, and clean disconnect. This is not user-PC Windows 10 acceptance.
- Core API: `Komoo.Core.Kick.KickChatService` + `KickChatroomResolver`; reusable `KickChatPanel` component is merged via PR #16, but it is not yet mounted in MainWindow. No login/cookies, read-only only.
