# Known issues — reconciled 2026-12-30

For exact implementation state and CI evidence, see `docs/PROJECT_STATUS.md` and `docs/TESTING_REGISTER.md`.

| Issue / gap | Current state | Next action |
|---|---|---|
| Browser foundation strategy | Full Brave/Chromium fork deferred by user decision (2026-12-30). KOMOO remains WPF + WebView2 and will selectively reuse independently maintainable components. uBOL has a pinned release and passing WebView2 integration-candidate CI, but no production signed feed yet. | Follow docs/SELECTIVE_BROWSER_COMPONENTS.md; finish signed-feed setup and real-page validation for uBOL, then evaluate other components individually. Do not schedule a full Chromium build. |
| Managed updater failure recovery | MSI migration, profile/D: preservation, delta apply/restart and manual downgrade/restart passed on PR #26 exact head. Corrupt/failed package recovery remains untested. | Add failure/corrupt package recovery and rerun after PR #23 + #26 + #32 integration. |
| Production component feed | Component updater is deliberately fail-closed without production signing configuration. | Pin public key, configure matching Actions private-key secret, publish and verify a signed test feed. Never commit private keys. |
| Live Kick validation | Kick Tools package and Windows runtime lifecycle pass; no live Kick page/account acceptance yet. | Validate actual Kick UI with user-controlled account/session; weekly/event/Drops popup handling remains open. Never auto-claim or purchase. |
| Usage Monitor byte accuracy | Per-tab CDP tracker and UI are integrated; usage-byte controlled HTTP payload/redirect/cache validation remains open. | Verify exact payload accounting, cache/service-worker exclusion, redirects, parallel tabs and failures; do not equate browser encoded bytes with ISP billing. |
| Download Manager full lifecycle | Deterministic loopback HTTP transfer, SHA-256 verification, queue persistence after closing/reopening the manager, and app restart persistence passed in PR #37 Build/Real App exact head 8f66ed2 (runs 52837226655, 52837226928). | Keep as CI-verified; retain the same checks in future integrated release candidates. |
| General Chrome extension management | WebView2 extension runtime and uBOL integration exist; arbitrary CRX/Chrome Web Store import, full permission UX, and broad Chrome API compatibility remain incomplete. | Implement a compatibility-aware import/management surface for supported extensions only; explicitly list unsupported APIs and preserve per-component disable/rollback. |
| Password manager and subtitles | Core hardening and regression tests pass in PR #34 merge-commit CI (e771369, runs 52838753784, 52838753790, 52838755544). Vault validates authenticated entries/origins and protects returned collections; VTT NOTE/STYLE blocks and >24-hour subtitle timestamps are covered. Still not connected to application UI. | Complete product/UI design and a separate security review before integration; do not re-open already-passing core fixes without a new failing test. |
| Video player/upscaling/FPS and translation | Not implemented as complete user-facing features. | Keep on roadmap; do not count disconnected classes as completed features. |
| User-PC acceptance | No integrated stable release has been installed/accepted on the user's PC. | Do not ask for interim builds; request one acceptance cycle only after release gates pass. |
| Fullscreen and D: installation | Managed MSI migration and D: data/profile preservation passed in PR #37 exact head 8f66ed2. Fullscreen exit had a WebView2 HWND airspace defect; moved the exit control into the toolbar and added real hit-testing regression coverage. Real App passed on PR #37 code/test head 57d6915 (run 52839088423); Build is still pending. Neither is user-PC accepted yet. | Wait for exact-head Build and final integrated release acceptance; preserve D: defaults and avoid repeated user test builds. |



## Resolved and verified — do not duplicate without a new failing case

- Fullscreen exit hidden behind WebView2: first attempt only moved the overlay to another Grid row and did not solve it. Root cause was the WebView2 native child HWND/airspace boundary. Corrected by hosting the exit button inside the WPF toolbar DockPanel. PR #37 Real App regression test passes on 57d6915 (run 52839088423); Build remains pending.
- Subtitle timestamps above 23 hours: parser regex allowed up to 999 hours but TimeSpan(days,hours,...) rejected hours >23. Replaced with checked tick arithmetic; 30-hour SRT round-trip test passes in PR #34 Feature core run 52838453622 and Build run 52838453637 on d0cabb3.
- PasswordVault malformed authenticated entries and key cleanup: bounded vault file size, validated null/malformed records and canonical HTTP(S) origins, and zeroed derived keys on unsuccessful unlock. Feature core/Build pass on 21a853a (runs 52836647713, 52836647685); final PR #34 merge-commit suite also passes.
- Managed updater tool path, persistent queue assumptions, and launcher-stub tracking: resolved and covered by PR #37 exact-head Build/Real App PASS (8f66ed2, runs 52837226655, 52837226928).
- uBlock Origin Lite lifecycle: signed-package test and live WebView2 enable/disable/update/rollback probe pass in PR #37 Build run 52837226655. Production feed signing configuration and broader site coverage remain open.
