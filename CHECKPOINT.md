# Checkpoint — 2026-12-29 (Cairo, late evening)
- Progress: **10%** (weights: planning 5, core shell+browser 15, Kick+player 25, downloader 15, data monitor 10, subtitles 15, security/privacy 10, upscaling/interpolation 5).
- Release **v0.1.0** is published (M1). Code on main via PR #1.
- Verified on a GitHub Windows runner: 13 core tests pass, app starts and shows its window.
- **User test report received (2026-12-29):** v0.1.0 launched and the general app/browser experience worked; user opened YouTube successfully. User manually created a data directory under a folder on D: and configured/selected it for the app's data/database use. Exact selected path and whether the app's own migration flow was used are not yet confirmed. User has NOT tested the rest of the planned features (they are not implemented in M1).
- **Address bar clarification (2026-12-30):** typing `youtube.com` and pressing Enter from the keyboard DOES navigate successfully. The earlier report was misunderstood: the user is pointing out that the top address bar has no visible Go/arrow button to click. This is a UI affordance request, not an Enter-navigation bug. Do not investigate keyboard routing as a bug; consider adding a visible Go button only if the user wants it.
- Page translation is not present (not implemented yet; not a regression in M1).
- Not tested: app's data-folder move flow end-to-end, in-app update (needs a second release), other planned features.
- ChatGPT independently reviewed data migration and opened PR #2 with staged copy + SHA-256 verification; pending CI/review, not merged.
- **Next:** confirm whether the user wants a visible Go button beside the address field; separately confirm the exact data-folder path and selection method. Keep translation explicitly planned, not falsely marked tested.
