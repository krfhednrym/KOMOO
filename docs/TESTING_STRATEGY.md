# KOMOO Testing Strategy — Evidence-Based

## Evidence states
Keep these distinct:
- **Build:** code compiles/publishes.
- **Unit/core tests:** isolated logic passed.
- **Integration test:** connected modules or controlled external service passed.
- **Real-app automation:** actual Windows app UI exercised on a hosted runner.
- **User acceptance:** user confirms behavior on their own Windows 10 device.
- **Production acceptance:** published installer/feed/update path works from a clean and upgrade scenario.

A feature is not "verified complete" merely because it compiles or has a unit test.

## Required CI layers
1. Core and Usage tests.
2. Component manifest signature and package/signature tests.
3. Live WebView2 uBOL enable/disable/update/rollback lifecycle probe.
4. Self-contained win-x64 publish and package listing.
5. App startup smoke.
6. Real-app UI automation for navigation, tabs, updater controls and mode detection.
7. MSI migration test: install, profile/data preservation, custom install path, managed-install detection.
8. Delta packaging: generate delta, reconstruct target package, exact SHA-256 match.
9. Future live-update test: installed app checks local test feed, downloads delta, applies, restarts, verifies new version, and validates failure/recovery.
10. Upload useful logs/screenshots/artifacts with short retention.

## User acceptance (only after a coherent candidate)
- Windows 10 installation and uninstall.
- Confirm installer location and data folder can be configured to D: as intended.
- Existing settings/browser profile/downloads survive migration and update.
- AR/EN, Home, basic navigation, tabs, bookmarks/history, Memory Saver and fullscreen.
- Kick chat/player and downloader only when those modules are actually integrated.
- Compare memory/CPU/GPU/network usage at idle and during playback.
- Verify no large unrequested C: cache growth.
- Verify updater package size and actual bytes downloaded; identify whether delta or full fallback was used.
- Verify logs redact passwords, tokens, cookies and full sensitive URLs.

## Safety / repeatability
- Use ephemeral hosted Windows runners for MSI/update testing. Do not install test MSIs on the user's PC.
- Never publish a public release merely to test the updater.
- Use local feeds and synthetic test payloads for CI.
- Preserve failing results in `docs/TESTING_REGISTER.md`; do not rewrite them as passes after fixes.
- Record exact commit SHA, run ID, test environment, scenario, output, and next step.
- Do not rerun green workflows on unchanged code without a reason.
