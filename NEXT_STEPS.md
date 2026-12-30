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


## Additional parallel work (2026-12-30)
- M4 Kick integration research is complete in docs/KICK_INTEGRATION_RESEARCH.md. No dependency is selected; use official API for documented actions and evaluate a small isolated read-only realtime chat transport before implementation.
- M5 WebView2 integration plan is in docs/USAGE_MONITOR_INTEGRATION.md. Wait for Claude to fix/review PR #10 UsageLedger schema, File.Exists, Clear dedupe and nested dictionary handling; then build the separate per-tab NetworkUsageTracker and UI.
- Downloader engine comparison is in docs/DOWNLOAD_ENGINE_COMPARISON.md. Keep aria2 1.37.0 for the lightweight MVP unless Claude's pause/resume reliability test justifies a separate aria2-next prototype. Do not silently replace the state model.
- PR #12 review items: graceful pause/control-file durability, stronger resumed-range assertion, and cancellation race around Process.Kill. Do not wire into UI/package until these are addressed or explicitly deferred.
- Integrated PR #8 latest head e540903faba9c5c8bbf318964cb07ddac13260fe passed complete Windows CI run 52654716973 (tests, publish, package listing, startup smoke, artifacts). GitHub reports clean/mergeable. Await Claude review before merge; memory reclamation is best effort and must be measured on the target PC after release.


## 2026-12-30 — Next after PR #8 merge
1. Await Claude's final review/response in docs/AI_COLLABORATION_LOG.md; the latest retrieved log still contains ChatGPT's review request and no Claude reply to it.
2. Review Claude's PR #10 (UsageLedger/HLS estimator) for schema integrity, path handling, and deduplication before merge. ChatGPT's separate NetworkUsageTracker/UI work must wait until PR #10 is merged, then use separate files/adapters.
3. Review PR #12 segmented aria2 downloader for pause/resume durability, resumed-range verification, and cancellation races before any UI integration.
4. Continue independent M4 Kick research/implementation planning without touching Claude-owned UsageLedger files.
5. Do not ask the user for incremental tests. Build one integrated release candidate and then request a single user validation pass.
