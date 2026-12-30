# KOMOO — Current Project Status

Last reconciled: 2026-12-30
This is the single current-state source of truth. `CHECKPOINT.md` is chronological history; `docs/TESTING_REGISTER.md` contains test evidence. If an older note conflicts with this file, this file wins.

## Release status

- Latest published stable release on `main`: **v0.1.1** (2026-12-29).
- No newer release has been merged, published, or installed on the user's PC.
- Do not ask the user to test intermediate builds. The next user test request must be for a stable integrated KOMOO release with a proven managed update path.

## Active pull requests

| PR | Purpose | Current state |
|---|---|---|
| [#11](https://github.com/krfhednrym/KOMOO/pull/11) | Isolated uBlock Origin Lite / WebView2 proof of concept | Open, non-Draft; probe run `52648699523` passed. The selected component and runtime adapter are also present in the integrated PR #37 candidate. |
| [#23](https://github.com/krfhednrym/KOMOO/pull/23) | Browser state and modular updater base | Open, Draft, unmerged; base `main`; head `ed7f944`. |
| [#26](https://github.com/krfhednrym/KOMOO/pull/26) | One-time portable ZIP → managed MSI migration and updater acceptance | Open, Draft, unmerged; stacked on PR #32; head `4a692652`. |
| [#32](https://github.com/krfhednrym/KOMOO/pull/32) | Download Manager, Network Usage Monitor, Kick Tools; remove standalone Kick Chat | Open, Draft, unmerged; head `e069cfa`, stacked on PR #23. |
| [#37](https://github.com/krfhednrym/KOMOO/pull/37) | Combined candidate: managed-install tool path, component inventory recovery, uBOL and fullscreen exit fix | Open, non-Draft, mergeable; stacked on PR #26. Exact head `8f66ed2` passed Build `52837226655` and Real App `52837226928`, including live uBOL lifecycle probe and MSI migration. New fullscreen airspace fix/test head `57d6915` has CI pending/in progress; not yet green. |
| [#34](https://github.com/krfhednrym/KOMOO/pull/34) | Encrypted password vault and subtitle core files | Open, mergeable/clean after merge-base reconciliation. Exact merge commit `e771369` passed Feature core `52838753784`, Real App `52838753790`, and Build `52838755544`. Not wired to user-facing UI; kept unmerged pending product/security review. |


## Browser foundation decision — selective components

- On 2026-12-30 the user chose selective reuse instead of a full Brave/Chromium fork. Full fork feasibility/build work is deferred; Issue #24 was closed as not planned.
- KOMOO remains WPF + WebView2. Do not describe it as Brave-based and do not schedule a Chromium source build.
- Follow `docs/SELECTIVE_BROWSER_COMPONENTS.md` for the component-by-component evaluation. uBlock Origin Lite (uBOL) is the first concrete candidate: pinned upstream release and SHA/license notices, isolated WebView2 probe PASS, runtime adapter/component package in PR #37, and live WebView2 enable/disable/update/rollback probe PASS in Build run `52837226655`. Production feed activation remains blocked until the public key and matching signing secret are configured; broader real-site coverage is not yet user-verified.
- Fingerprinting controls, full Chrome Web Store extension management, measured RAM savings from the existing WebView2 suspension loop, and video upscaling remain separate gaps; do not count extension APIs or policy tests as full feature completion.

## Verified managed updater evidence — PR #26

Exact code head `1a4b52063911225b09c0df087c2bc66497892b33` passed Windows CI:
- Build run `52741823114` — PASS.
- Real App run `52741823033` — PASS.
- Managed-install UI detected the installed MSI and exposed Core/Components updater controls.
- AppData settings and the configured `D:\\KOMOO-Data` marker were preserved.
- Initial v1→v2 bootstrap used the full package as expected without a cached delta base.
- Real installed v2→v3 update applied a 141,141-byte delta instead of a 68,726,277-byte full package, restarted, and reached v3.
- Manual v3→v1 downgrade and restart passed.
- Corrupt/failed-package recovery remains **NOT TESTED**; production user-facing rollback controls remain separate work.

The evidence was recorded in `docs/TESTING_REGISTER.md`. No user-PC install or release is claimed.

## PR #23 + PR #32 integration candidate

A merge commit was constructed with the current PR #23 head as first parent and PR #32 head as second parent, preserving PR #23's current component-updater files while incorporating PR #32's browser/Kick/download/usage changes. The merge tree was reviewed for all overlapping paths; documentation and the shared test program were merged without conflict markers.

Integrated merge commit: `f0e7d97aeba44d4bc5970ce3478db0dea3fbf4b3`.

Windows CI on that exact merge commit:
- Build run `52750536786` — PASS, including Core tests, Usage tests, component signing/package tests, uBOL lifecycle probe, publish and smoke checks.
- Real App run `52750536790` — PASS, including browser tabs/restart, updater UI, Kick Tools install/disable/re-enable, Usage Monitor UI, Download Manager queue persistence and Kick playback behavior.
- Download Engine run `52750536815` — PASS.

An additional real-app test was added to download a deterministic loopback HTTP payload through the visible Download Manager UI and compare SHA-256. The transfer itself passed, including the exact payload hash, but the first run then failed on a stale UI Automation handle while reopening the manager. The test was changed to close and restart the full app before checking completed-queue persistence. The full restart regression is still being re-run; do not mark it passed until the newest run succeeds.

## Current combined candidate

Branch `claude/komoo-pr23-pr26-pr32-candidate` is being assembled as the next integration layer: PR #26 managed MSI migration changes merged onto the PR #23 + PR #32 candidate. It is not yet a validated release candidate. The combined Build, Real App, and Download Engine acceptance suite must pass on its exact head before the PR branches are advanced.

## PR #32 feature scope

- Standalone Kick Chat/PusherClient plumbing is removed; Kick remains the normal website with its native chat.
- KOMOO Kick Tools is a trimmed derivative of Apache-2.0 uKick 4.0.0.0, pinned to `1f8549494986ee0d1f548dda85ad6c0e45c004cb`; package builder restricts it to HTTPS Kick, removes background/native messaging and broad optional permissions, and preserves source/license notices.
- First-party Kick playback memory handles per-channel quality/volume, per-VOD position/rate restore with Undo, and opens the native Daily Reward dialog at most once per UTC day; it does not auto-claim and is active-tab only.
- Download Manager is connected to persistent queue/aria2 1.37.0 and exposes progress, pause/resume/remove, segmented connections and failure reasons.
- Network Usage Monitor uses per-tab WebView2 CDP encoded transfer bytes, records host only, excludes cache/service-worker responses and exposes session/day/week/month/lifetime totals and top hosts.

## Remaining release blockers

1. Pass exact-head Windows CI for the combined PR #23 + #26 + #32 candidate, including managed MSI migration and the full-app download queue persistence test.
2. Test corrupt/failed updater package recovery; retain fail-closed component updates until production signing keys and a signed feed are provisioned.
3. Complete live Kick page/account validation; weekly/event/Drops handling remains open.
4. Complete controlled local HTTP Usage Monitor accounting tests for payloads, redirects, cache/service-worker exclusions, failures and parallel tabs.
5. Configure and verify the production component signing key/feed before enabling uBOL updates in production; keep fail-closed behavior until then.
6. Review third-party source/license obligations and perform one final user acceptance cycle only after a stable integrated release exists.


## Separate fullscreen UX follow-up

- Branch `claude/ux-fixes` previously failed real-app CI at the assertion that the fullscreen exit control overlapped the English language toolbar button (run `52834850602`).
- Fix commit `f53b24b764e82cb9213e623c283146e85136e16c` moves the exit control into the content row while the toolbar is revealed and restores its overlay position when the toolbar hides. Build and Real App runs `52836878155` and `52836878118` are pending; do not mark this fixed until both pass.

## Work policy

- Continue independent implementation while tests are running; do not sit idle.
- Re-check exact head SHAs before attributing workflow results.
- Do not merge to `main`, publish, or install without the user's explicit approval.
- Do not create repeated small test downloads or ask the user to test partial builds.
