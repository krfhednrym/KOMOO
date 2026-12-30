# Next steps

The project uses non-blocking progress: never wait idle for a pending test. Continue independent work and process each result when it arrives. See `docs/TESTING_REGISTER.md`.

## Active review / implementation
1. **Integrated PR #8 — browser/fullscreen/migration/update batch:** head 44b4e1e4560f8e1d8e1a89006d41080237852ed2 passed complete Windows CI run 52652222422 (tests, publish, package listing, startup smoke, artifact uploads). GitHub reports clean/mergeable. Await Claude review before merging; no user test until integrated release.
2. Data-folder migration safety is included in integrated PR #8; old PR #7 is superseded. Close #6/#7/#9 only after PR #8 review/merge; do not merge them separately.
3. Updater diagnostics are included in integrated PR #8. Do not force delta use; explain the user's earlier ~65 MB observation only after an installed-release log confirms what happened.
4. M3 browser-state and MainWindow tab integration are in PR #8. Verify integrated build, startup/session restore, multi-tab lifecycle, and bookmark UI; actual WebView2 suspension remains deferred.
5. After integrated PR #8 passes CI, review it and request Claude's final integration review. Then continue actual WebView2 memory suspension only after runtime media/audio/download detection is reliable. Never suspend active, pinned, protected, audible, media-playing, or downloading tabs.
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
