# Changelog

## Unreleased — integrated candidate (PR #23 + PR #26; not merged or published)
- Modular component updater engine/UI with per-component update, disable/re-enable, history and rollback.
- Browser acceptance refinements: global/per-tab Memory Saver, tab placement, address-bar Go, fullscreen exit/restore, bookmark/history management, persistent Home shortcut editing.
- Portable ZIP → managed MSI handoff; Build #750 passes MSI install to D:, profile preservation, managed UI detection and synthetic delta package reconstruction. Actual installed-app delta download/apply/restart/rollback remains untested.
- x64 Velopack package runtime pinned in release workflow.
- This candidate is not yet released; production component feed remains fail-closed and actual installed-app delta apply/restart/rollback acceptance remains pending.

## 0.1.1 (2026-12-29)
- Published public release with portable and Velopack setup package assets.
- General browsing, YouTube, Arabic/English, Home and configurable data folder available.
- User reported fullscreen restore/bounds and large update-download behavior requiring follow-up.

## 0.1.0 (2026-12-29)
- Initial Windows shell, Kick landing page, address/search, AR/EN, data-folder selection and update button.


## Unreleased — integrated candidate
- Added the in-app Download Manager backed by the existing segmented aria2 engine, with pause/resume/remove, progress, and queue persistence.
- Added per-tab Network Usage Monitor with session/day/week/month totals and top-host breakdown.
- Added trimmed Apache-2.0 uKick-derived KOMOO Kick Tools in the existing Kick page, with chat filtering/quick-block, layout, danmaku, active-user, volume/theme and screenshot helpers. No separate Kick Chat window.
- Added first-party Kick quality/volume/VOD memory and safe Daily Reward dialog auto-open (never auto-claims).
- Integrated managed MSI migration from portable ZIP, in-app core updater, real delta update, restart and rollback acceptance path. The MSI migration is one-time; later updates use the managed updater.
