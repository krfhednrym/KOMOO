# Checkpoint — 2026-12-29 (Cairo, late evening)
- Progress: **10%** (weights: planning 5, core shell+browser 15, Kick+player 25, downloader 15, data monitor 10, subtitles 15, security/privacy 10, upscaling/interpolation 5).
- Release **v0.1.0** is published (M1). Code on main via PR #1.
- Verified on a GitHub Windows runner: 13 core tests pass, app starts and shows its window.
- **User test report received (2026-12-29):** v0.1.0 launched and the general app/browser experience worked; user opened YouTube successfully. User manually created a data directory under a folder on D: and configured/selected it for the app's data/database use. Exact selected path and whether the app's own migration flow was used are not yet confirmed. User has NOT tested the rest of the planned features (they are not implemented in M1).
- **Reported issues / gaps:** entering a URL in the top address field did not navigate as expected when pressing Enter (reproduce/fix); no page translation feature is present (not implemented yet; not a regression in M1).
- Not tested: app's data-folder move flow end-to-end, in-app update (needs a second release), other planned features.
- ChatGPT independently reviewed data migration and opened PR #2 with staged copy + SHA-256 verification; pending CI/review, not merged.
- **Next:** reproduce/fix address-bar Enter behavior on a feature branch; clarify exact data-folder setup and verify safe selection/migration. Keep translation explicitly planned, not falsely marked tested.
