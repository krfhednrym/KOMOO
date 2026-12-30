PusherClient NuGet dependency for KOMOO's M4 anonymous read-only Kick chat prototype.

- Package: PusherClient 2.2.1
- Upstream: https://github.com/pusher/pusher-websocket-dotnet
- NuGet: https://www.nuget.org/packages/PusherClient/2.2.1
- License: MIT; see LICENSE.txt.
- Used only for the public Pusher Channels WebSocket transport. Kick message payloads are parsed by KOMOO-owned System.Text.Json models.
- Kick's Pusher application key is public; no private app secret, login, cookies, chat send, or moderation is used.
- The package is older (NuGet 2.2.1 release 2022-12-20); validate TLS/reconnect behavior on Windows 10 before release.
