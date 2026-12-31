# KOMOO — Current Project Status

Last reconciled: 2026-12-30  
This is the single current-state source of truth. `CHECKPOINT.md` is chronological history; `docs/TESTING_REGISTER.md` contains test evidence. If an older note conflicts with this file, this file wins.

## Release status

- Latest published stable release on `main`: **v0.1.1** (2026-12-29).
- No newer release has been published, merged, or installed on the user's PC.
- Do not ask the user to test an intermediate build. User acceptance is deferred until the integrated original KOMOO app and managed update path are stable.

## Active work

| PR | Purpose | Current state |
|---|---|---|
| [#23](https://github.com/krfhednrym/KOMOO/pull/23) | Integrated browser/update candidate | Open, Draft, unmerged; base `main`; head `1b94c22`. |
| [#26](https://github.com/krfhednrym/KOMOO/pull/26) | One-time portable ZIP → managed MSI migration and updater validation | Open, Draft, unmerged; stacked on PR #23; head `dc8d752`. The three-version MSI/delta/rollback workflow passed on earlier code SHA `cc5...`; latest head changes after that were documentation-only. |
| [#32](https://github.com/krfhednrym/KOMOO/pull/32) | Download Manager + Network Usage Monitor + Kick Tools; remove standalone Kick Chat | Open, Draft, unmerged; stacked on PR #23; code-bearing head `9365bf2`; subsequent branch commits are documentation-only. |

## PR #32 — current feature contents

### Kick scope (corrected)
- No standalone Kick Chat window, toolbar chat app, duplicate message transport, Pusher client, or separate browser process. Kick's native website and native chat remain inside KOMOO.
- The exact Kick Augmenter Chrome Store package is not redistributed because its reusable source license is not established and its privacy disclosure includes sensitive authentication/activity/site data.
- PR #32 now packages **KOMOO Kick Tools**, a trimmed derivative of Apache-2.0-licensed uKick 4.0.0.0, pinned to `1f8549494986ee0d1f548dda85ad6c0e45c004cb`.
- The package builder `tools/KickExtension/Build-KickTools.ps1` preserves upstream source, README, manifest and license; restricts content injection/host access to HTTPS Kick domains; removes background service worker, popup/options pages, native messaging, alarms and broad optional host permissions; disables uKick TV redirection and auto-quality; and increases DOM observer debounce to 100ms.
- Retained in-page features: chat filtering/quick-block controls, chat layout, danmaku, active-user display, volume/theme helpers and screenshot controls. A persisted `K+` toolbar toggle independently enables/disables the extension.
- KOMOO's first-party Kick playback bridge owns per-channel quality/volume memory, per-VOD position/playback-rate restore with 10-second Undo, and a once-per-UTC-day native Daily Reward dialog auto-open. It never clicks the in-dialog Claim button; monitoring is active-tab only.
- The extension's active package path is persisted under the KOMOO data folder so enable/disable state survives app restarts.

### Downloads
- Persistent Download Manager is connected to the toolbar and the existing queue/aria2 engine.
- UI includes pause/resume, remove, per-item progress bars, segmented connection counts, and specific failure reasons.
- aria2 1.37.0 is pinned, its Windows x64 archive is SHA-256 verified, and corresponding upstream source plus GPL notice are packaged.
- Download engine tests and real-app queue persistence/UI tests passed on code head `7d99189`.

### Network Usage Monitor
- Per-tab WebView2 CDP Network tracking records encoded transfer bytes by response host only.
- Cache/service-worker responses are excluded; redirect hops with reused CDP request IDs get distinct ledger IDs; failed requests and closed-tab pending state are cleaned up.
- Bilingual UI shows session, today, 7-day, 30-day, recorded total and top hosts; clear-history requires confirmation.
- Data is stored under the configured KOMOO data folder, with throttled writes and shutdown save.
- Core Usage tests and real-app Usage Monitor UI/clear-history tests passed on code head `7d99189`. Controlled local HTTP payload/redirect/cache acceptance remains open.

## Exact-head validation status

- The previous full PR #32 CI pass was on code head `7d9918967e238f34a9a75d7bd50370add5dde8c0` (Build `52740423049`, Real App `52740423120`, Download Engine `52740423032` — all PASS).
- The current code-bearing PR #32 head `9365bf2` was then validated on CI branch commit `10031372` (same source tree plus a test-only comment):
  - Build run `52744739177` — **PASS**, including the uBlock runtime probe, KOMOO Kick Tools package build (391,987 bytes), loopback WebView2 content-script/module injection + disable/re-enable, publish, aria2/source packaging, smoke test and real-app navigation/updater UI.
  - Real App run `52744739184` — **PASS**, including Kick Tools install and `K+` disable/re-enable, Usage Monitor UI, Download Manager queue persistence, Kick playback tests and updater UI.
  - Download Engine run `52740423032` remains PASS on earlier head `7d99189`; no download engine core changes occurred afterward, and current Real App revalidated queue UI/persistence.
- The loopback WebView2 runtime probe now proves that the trimmed Kick Tools content script and its web-accessible modules execute, stop when disabled, and resume when re-enabled. The current code-equivalent Build and Real App runs both passed; only live Kick page/account validation remains for the Kick feature.
- PR #32 is stacked on a `chatgpt/**` base branch; the repository's main-targeted workflow filters do not automatically run for this stacked base. A temporary validation PR was attempted and closed without merging; no run was produced. A read-only Copilot review/CI request has been posted. Continue implementation and review independently; do not claim the new extension is validated yet.
- PR #33's fixes (Kick state-preservation, exception variable scope, PowerShell continuation, and isolated already-open reward-dialog test) were applied to PR #32 and PR #33 was closed as superseded.

## Remaining release blockers

1. Perform live Kick page/account validation of the now Windows-validated Kick Tools package and first-party playback/reward behavior.
2. Weekly/event/Drops popup handling remains open; add it only after the corresponding Kick UI is verified.
3. Complete controlled local HTTP usage-byte acceptance.
4. Integrate PR #26 managed migration/delta/rollback work with the final PR #23 + PR #32 candidate and re-run the complete acceptance sequence.
5. Complete final updater/security review. Production component updates remain fail-closed until the public signing key is pinned, matching Actions private-key secret is configured, and a signed production feed exists.
6. Review all third-party source/build obligations before public release.

## Work policy

- Continue independent implementation while tests are queued/running; do not sit idle.
- Re-check current PR head SHAs before attributing any run result. An older SHA is not evidence for later code.
- Do not merge, publish, or install without the user's explicit approval.
- Do not ask the user to test a partial build. The next user test request must point to a stable integrated release of the original KOMOO app and its proven update path.


## Binding architecture correction — 2026-12-31

The engineering method is now governed by docs/FOUNDATION_PROMPT.md. KOMOO's intended product is a small host/core plus independently managed extensions/components, like a browser and its extensions—not a monolithic application whose feature engines are newly implemented inside the host.

- **No-from-scratch rule:** do not write a substantial feature engine when a suitable open-source implementation exists. Search, compare, inspect source/build/dependencies/license, pin upstream version/commit, then embed/host/consume/adapt it. Write only the minimum integration adapter and requested UI. A custom engine requires documented evidence that no suitable upstream option exists and explicit user approval.
- **Component model:** each capability has its own ID, package/runtime boundary, UI entry points, settings, permissions, data ownership, version, health, enable/disable, independent update and safe rollback lifecycle. Failure of one optional component must not take down the host or other components.
- **Required records:** docs/COMPONENT_CATALOG.md records upstream source, license, exact reusable modules/APIs, integration location and lifecycle. docs/ARCHITECTURE.md defines target architecture. The Foundation Prompt is mandatory for every future contributor/session.
- **Audit requirement:** existing code is not automatically approved by this correction. Audit substantial custom-built engines, duplicated services and components without independent lifecycle controls; prepare a migration/gap report before replacing anything. Preserve working behavior and historical test evidence.
- **Truthfulness:** UI presence is not engine integration; CI is not user verification; older test results do not validate newer code. This policy change does not mean any component has been migrated or completed.

This correction governs future work even where older roadmap/architecture notes describe direct in-host feature modules. Current implementation status remains whatever exact code/PR/release evidence establishes.


## User acceptance and source audit — 2026-12-31
- User-reported acceptance state: none of the functionality delivered so far is working for the user. Exact build and per-feature reproduction details were not specified. This is recorded in docs/TESTING_REGISTER.md and KNOWN_ISSUES.md; do not claim individual features are user-verified.
- Source audit: docs/REUSE_MIGRATION_AUDIT.md reviews the main source tree and open PR/branch state. The current code is a WPF/WebView2 host with some upstream-backed engines (aria2 and a trimmed uKick extension) plus first-party adapters/features. It is not yet a general browser-like extension platform.
- Immediate direction: stop feature expansion; reconcile stacked PRs; establish a stable component SDK/lifecycle; migrate existing capabilities to independently managed upstream-backed components; research missing engines before implementation.
- No Windows GUI execution or user-device reproduction was performed in this cloud review. No feature is declared functionally working by this audit.
