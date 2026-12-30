# KOMOO — Project Overview

KOMOO is a Windows desktop project inspired by Kicker, with a planned Kick-focused browser/media experience, data usage accounting, downloads, privacy controls, subtitles/translation, password management, and optional video enhancement.

## Current release and code reality
- Latest public release: **v0.1.1** (2026-12-29).
- Current main host: WPF / .NET 10 + Microsoft WebView2. This is an implementation state, not the final browser-foundation decision.
- The user expects reuse of a mature open-source Chromium/Brave browser application. Issue #24 tracks a Brave-derived feasibility spike; exact signed candidate source tags are pinned in `docs/PROJECT_STATUS.md`.
- Main already contains the shell, Home/data-folder settings, browser state and controls, UsageLedger/HLS estimator core, aria2 segmented-download engine, Kick read-only chat transport, and a reusable Kick chat panel component.
- PR #23 (open Draft) contains the integrated modular updater and browser acceptance batch. PR #26 (open Draft, stacked on #23) adds portable-to-managed MSI migration and its Windows test.
- Claude PR #19 (open) contains a saved download queue core, not yet integrated into the UI.

## Current product gaps
- Brave-derived browser foundation and its feasibility decision.
- Full native/integrated player, VOD, picture-in-picture, stream controls and player diagnostics.
- Live per-tab/per-site measured network tracker and usage dashboard.
- Downloader UI and saved queue integration.
- Production signed component feed and real installed-app update/apply/restart/rollback acceptance.
- General extension manager, private browsing, tab groups, reading list, password manager, privacy controls beyond the uBOL test, eye comfort, subtitles/STT/translation, upscaling and frame interpolation.

## Source of truth
Read [PROJECT_STATUS.md](PROJECT_STATUS.md) before implementation. It reconciles branches, PRs, issues, tests, user acceptance and other-model work. Historical plans and checkpoint notes must not override it.
