# Next steps

The project uses non-blocking progress: never wait idle for a pending test. Continue independent work and process each result when it arrives. See `docs/TESTING_REGISTER.md`.

## Active review / implementation
1. **PR #6 — fullscreen modes:** latest head `e17cd172cbb2ccdaffb7100b54200a9fb89a30b7` preserves the chosen mode, adds top-edge toolbar reveal, and adds queued-move cancellation UI. Core tests and publish/package steps passed on latest CI runs; startup smoke was pending at last check. Actual Kick fullscreen remains a user test after the integrated release.
2. **PR #7 — data-folder migration safety:** latest head `fdc660b754266113712ef95186766fb344ce1e3a` passed full Windows CI. Permanent failures no longer repeat on every launch; failed destination/reason are retained and a queued move can be canceled. Review and merge only with the integrated batch.
3. **M2 updater diagnostics PR #9:** await CI; inspect diagnostics and Velopack logs. Do not force delta use. Explain the user's earlier ~65 MB observation only after evidence.
4. **M3 browser-state PR #8:** latest head `63ef3e8991fe69356c8406eecb1848c1f47bab71` passed full Windows CI. Includes session/bookmark/history persistence, read-failure safety, memory-saver policy, reusable tab-strip control, and pin/protect persistence. MainWindow wiring and actual WebView2 multi-tab lifecycle remain.
5. **Continue M3 UI integration:** wire BrowserTabStrip and BrowserSessionManager into MainWindow; implement lazy WebView2 creation for restored tabs, new/close/select/pin/protect, active-tab address/title/history updates, and bookmark controls. Then implement actual WebView2 suspension only after runtime media/audio/download detection is reliable. Never suspend active, pinned, protected, audible, media-playing, or downloading tabs.
6. Review and reconcile PR branches against current main; resolve conflicts without force-pushing. Close superseded duplicate PR #2 only after PR #7 is safely merged.
7. Once the agreed batch is complete and CI passes, prepare the next integrated release (version increment and MSI/portable assets verification). Only then ask the user for one hands-on test cycle and record all feedback.

## Parallel Claude work (2026-12-30)
- PR #10 M5 usage core CI passed; review issue sent to Claude: valid JSON with null Days/Lifetime must not leave UsageLedger.CanSave=true.
- PR #11 uBlock Origin Lite WebView2 probe passed its dedicated CI workflow; app integration is still pending.
- Claude owns branch `claude/downloader` and its new Downloads source/tests/workflow. ChatGPT must not edit those paths.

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
