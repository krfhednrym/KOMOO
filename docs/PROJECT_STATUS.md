# KOMOO — Current Project Status

Last verified: 2026-12-30 12:19 Cairo  
This file is the current-state source of truth. Historical implementation details belong in `CHECKPOINT.md`; test evidence belongs in `docs/TESTING_REGISTER.md`. If a later entry conflicts with an old checkpoint, this file wins.

## Release status

- Latest published stable release on `main`: **v0.1.1** (2026-12-29).
- No newer release has been published.
- No open PR has been merged or installed on the user's PC.
- Do not ask the user to test an intermediate build. User acceptance is deferred until the integrated original KOMOO app and its managed update path are stable.

## Active pull requests

| PR | Purpose | Current state | Dependency / next gate |
|---|---|---|---|
| [#23](https://github.com/krfhednrym/KOMOO/pull/23) | Integrated browser/update release candidate | Open, Draft, unmerged; head `1b94c22` | Base of the current stacked work. Final review and user approval still required. |
| [#26](https://github.com/krfhednrym/KOMOO/pull/26) | One-time portable ZIP → managed MSI migration and updater validation | Open, Draft, unmerged; head `dc8d752` | Stacked on PR #23. Earlier run `52737575416` was still exercising the MSI migration/delta test on an older SHA; exact-head validation for `dc8d752` must be checked. |
| [#32](https://github.com/krfhednrym/KOMOO/pull/32) | Download Manager + Kick Monitor + Network Usage Monitor; remove the unwanted standalone Kick Chat implementation | Open, Draft, unmerged; latest head `7edc590` | Stacked on PR #23. Exact-head Windows Build, Real App, and Download engine runs `52739013031`, `52739013052`, `52739013117` are in progress. |

## What PR #32 now contains

### Kick — correct product scope
- No separate Kick Chat window, toolbar action, duplicate chat UI, Pusher transport, or PusherClient dependency. Kick's own website and native chat remain inside KOMOO.
- Kick Monitor toggle opens Kick's native Daily Reward dialog once per UTC day when the top-bar button becomes `Claim Reward`. It never presses the in-dialog Claim button. Monitoring is limited to the active tab.
- Per-channel quality preference uses trusted native quality-menu selections, a KOMOO-namespaced WebView2-profile preference, and Kick's `sessionStorage.stream_quality` contract.
- Per-channel volume and per-VOD playback position/playback rate persist locally. Automatic VOD resume has a 10-second Undo control.
- Node behavior tests cover quality channel isolation, Auto, synthetic-click rejection, reward dialog safety, and VOD Undo.
- Weekly/event/Drops popup handling and live Kick validation remain open.
- The exact Kick Augmenter store package is a functional reference only; it is not bundled because its reusable source license is not established and its privacy disclosure includes sensitive authentication/activity/site data.

### Downloads
- Persistent Download Manager is connected to the toolbar and existing queue/aria2 engine.
- UI includes pause/resume, remove, per-item progress bars, segmented connection counts, and specific failure reasons.
- Packaging pins aria2 1.37.0, verifies the Windows x64 archive SHA-256, and includes the corresponding upstream source archive plus license/notice files.
- Exact-head download-engine and real-app tests are currently running; successful UI/transfer acceptance is not yet claimed.

### Network Usage Monitor
- Per-tab WebView2 CDP Network tracking records encoded transfer bytes by response host only.
- Cache and service-worker responses are excluded; failed requests and closed-tab pending state are cleaned up; redirect hops with reused CDP request IDs get distinct ledger IDs.
- Bilingual UI shows session, today, 7-day, 30-day, recorded total, and top hosts; clear-history requires confirmation.
- Data is stored under KOMOO's configured data folder. Writes are throttled during sustained traffic and saved on shutdown.
- Core tests cover tab isolation, host-only aggregation, cache exclusion, redirect accounting, failed requests, and tab-close cleanup.
- Controlled local HTTP payload/redirect/cache acceptance is still required before calling byte totals fully verified.

## Remaining release blockers

1. Finish and review exact-head PR #32 Build, Real App, and Download engine CI. Do not count cancelled/stale SHA runs as validation.
2. Finish PR #26's three-version install → delta update → rollback sequence on its exact current head.
3. Perform controlled local HTTP usage-byte acceptance and live Kick validation; keep weekly/event/Drops handling open until the page UI is verified.
4. Complete the final integrated updater/security review.
5. Production component updates remain fail-closed until the public signing key is pinned, the matching Actions private-key secret is configured, and a signed production feed exists.
6. Review all third-party source/build obligations for the bundled aria2 executable before a public release.

## Work policy

- Continue with independent implementation while CI is queued/running; do not sit idle waiting for it.
- Re-check current PR head SHAs before attributing any run result. A run on an older SHA is not evidence for the latest code.
- Do not merge, publish, or install without the user's explicit approval.
- Do not ask the user to test a partial build. The next user test request must point to a stable integrated release of the original KOMOO app and its proven update path.
