# Technical Decisions — Current Reality and Open Decisions

| Area | Current implementation / decision | Alternatives / status | Confidence / limits |
|---|---|---|---|
| Windows host UI | C# .NET 10 + WPF | WinUI 3, Electron/Tauri considered historically | Implemented and used; target-device idle/active footprint needs repeated measurement |
| Browser foundation | Current host embeds Microsoft Edge WebView2 | User target is a full Brave-derived Chromium browser app. Candidate pair: Brave `v1.101.68` commit `0c1f04c0229aec50ac924dd84273bc1508b05f83`; brave-core `v1.101.68` commit `7f787fb072e48b9d49afea29a657e411b96e5d10`; Chromium `159.0.8154.113` | Source tags pinned and signed; no build or integration yet. Requires high-resource runner, toolchain/license review and go/no-go |
| Player | No full native player integrated | libmpv was a proposal; compare mpv/libmpv, LibVLCSharp and browser playback | Do not claim player features or shader support before an actual build and benchmark |
| Updates | Velopack 1.2.161 | PR #23 Core updater; PR #26 migration UI/test | Core update candidate in open PRs; actual MSI/profile/delta/apply/restart/rollback acceptance incomplete |
| Components | Signed-manifest engine and per-component management in PR #23 | Production key and signed feed not configured | Fail-closed by design; no user-testable production feed |
| Downloader | aria2 1.37.0 segmented/resumable engine in main | Saved queue in Claude PR #19; UI integration pending | GPL-2.0-or-later obligations; include notices and upstream source information |
| Kick chat | PusherClient 2.2.1 read-only transport in main; WPF panel component in main | Official Kick API for documented authenticated operations; guest transport is isolated and unofficial | Live smoke passed on Windows runner; no user-PC integration |
| Usage monitor | UsageLedger + HLS estimator in main | WebView2 CDP tracker and dashboard planned in `USAGE_MONITOR_INTEGRATION.md` | HLS values are estimates; no live per-tab accounting yet |
| Storage | Settings JSON and configurable data-folder selection; D: preferred when available | SQLite was considered for history/usage, but actual storage must be verified per module | User tested selected data folder on D:; not all caches/packages/logs are proven to stay off C: |
| Credentials | No password manager integrated | DPAPI / Windows Credential Locker to be evaluated | Do not store secrets in settings JSON or logs |
| Theme | Dark visual base and bilingual UI exist | WPF-UI / MaterialDesign / HandyControl were candidates | Final theme system and eye-comfort module not complete |

## Decisions that must not be silently reversed
1. Do not treat WebView2 as the final approved browser architecture; Issue #24 owns the Brave feasibility decision.
2. Do not add large Chromium/Brave sources to the user's HP workspace.
3. Do not add a player, downloader, or extension dependency without checking its actual license and Windows 10 compatibility.
4. Do not call HLS estimates measured network bytes.
5. Do not call uBOL a universal ad blocker.
6. Do not claim a Velopack delta was applied by the installed app merely because a delta package can be generated/reconstructed.
