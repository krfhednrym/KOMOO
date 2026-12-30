# Next steps

The project uses non-blocking progress: never wait idle for a pending test. Continue independent work and process each result when it arrives. See `docs/TESTING_REGISTER.md`.

## Active review / implementation
1. **PR #6 — fullscreen modes:** original head passed CI; follow-up head `c056caffb20bc65e7230ba4fcc8e16ab3bed0180` is awaiting CI. Review final window restore/taskbar behavior; actual Kick fullscreen remains a user test after the integrated release.
2. **PR #7 — data-folder migration safety:** corrected test head `c1ae4dbf34cd08be2a4d3fd923e32bb52d099ce8` passed CI. Current head `e4ac8f79b6e72761123d184c0dfb7c2d8b362112` adds path/reparse-point hardening and awaits CI. Review, then merge only after CI and diff review.
3. **M2 updater diagnostics PR #9:** await CI; inspect diagnostics and Velopack logs. Do not force delta use. Explain the user's earlier ~65 MB observation only after evidence.
4. **M3 browser-state PR #8:** await CI; review persisted tabs/session, bookmarks/history, URL filtering, and memory-saver safety policy.
5. **Continue M3 UI integration:** visible tab strip, new/close/select/pin/protect tabs, restore session at startup, update title/address on active-tab changes, record history, and bookmark controls. Then implement actual WebView2 suspension only after runtime media/audio/download detection is reliable. Never suspend active, pinned, protected, audible, media-playing, or downloading tabs.
6. Review and reconcile PR branches against current main; resolve conflicts without force-pushing. Close superseded duplicate PR #2 only after PR #7 is safely merged.
7. Once the agreed batch is complete and CI passes, prepare the next integrated release (version increment and MSI/portable assets verification). Only then ask the user for one hands-on test cycle and record all feedback.

## Later roadmap
- M4: Kick module + player; guest live stream with chat.
- M5: TubeSize-inspired per-site/per-tab data monitor; clearly separate measured bytes from estimates.
- M6: downloader with pause/resume across restart.
- M7: passwords/privacy with encrypted local secrets.
- M8: subtitles and translation.
- M9: video upscaling/interpolation with measured GTX 1650 Ti benchmarks.

## Build / release
- CI: `dotnet run --project tests/Komoo.Tests`, Windows publish, package listing, startup smoke test.
- Release: update `VERSION` and merge the approved integrated batch to `main` (.github/workflows/build.yml).
- Never claim the user's device or real Kick playback was tested by cloud CI.
