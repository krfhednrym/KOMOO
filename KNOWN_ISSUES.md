# Known Issues — Reconciled 2026-12-30

For full status and exact evidence, see [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md).

| Issue / gap | Current state | Next action |
|---|---|---|
| Browser foundation mismatch (user expects existing Brave/Chromium browser app) | P0 open, Issue #24; current app is WPF + WebView2 | Pin matching Brave + brave-core, review licenses/toolchain, build on dedicated runner, go/no-go |
| Existing portable install cannot use Velopack Core updater | P0 open, Issue #25; PR #26 provides guided MSI handoff | Finish MSI install/profile-preservation/delta CI, then actual installed-app apply/restart/rollback test |
| Component feed unavailable | Deliberately fail-closed in PR #23 | Pin public key, configure matching Actions secret, publish signed test feed |
| Kick chat panel not visible in app | Component merged in #16, no MainWindow host wiring | Integrate after browser foundation direction and ownership coordination |
| Kick video/player/VOD functionality | Mostly not implemented | Plan against Master Prompt and Kick addendum |
| Usage monitor lacks live network tracker/UI | UsageLedger/HLS estimator merged in #10 only | Implement per-CoreWebView2 tracker, UI, controlled local HTTP validation; distinguish actual bytes from estimates |
| Downloader queue UI absent | Engine #12 merged; saved queue #19 open/unmerged | Review #19, then integrate UI without duplicating engine |
| uBOL is not production-ready | Probe #11 is narrow (2/5 known scripts blocked); #23 runtime lifecycle CI passes | Verify exact asset/hash/license/runtime and signed component publication; never claim universal ad removal |
| Subtitles/page translation absent | Not implemented | Planned module |
| Password manager/privacy/security UI absent | Not implemented | Planned module |
| Video upscaling/interpolation absent | Not implemented | Planned; benchmark GTX 1650 Ti later |
| Kick Monitor reward/package popup opening | Requirement exists, no confirmed implementation | Inspect exact original behavior and add user-controlled action; no automatic claim/purchase |
| User-PC acceptance of current integrated batch | No #23/#26 candidate test by user | Wait for integrated, released milestone; no interim ZIP requests |
| Top Kick control opened Home in user's v0.1.1 test | User-reported; current integrated branch exposes a Home icon, so intent/control mapping needs explicit review | Ensure a distinct Kick navigation action is not accidentally routed to NavigateHome; verify in integrated UI test |
| Fullscreen did not cover the entire screen in user's v0.1.1 test | User-reported on older build; PR #23 contains fullscreen exit/restore and bounds fixes, not yet user-verified | Retain as an acceptance check for the integrated browser milestone |
| Core update downloaded about 65 MB despite a small delta asset existing | User-reported; updater diagnostics exist, but no exact installed-run byte trace proves delta selection/fallback | Complete real installed-app update test and record actual bytes, chosen package chain, and fallback reason |
| User wants application installation/data on D: where possible | Data folder selection on D: was user-tested; installer destination behavior remains separate from data-folder location | Verify MSI/installer supports the requested install destination and preserve the data folder independently |

## Resolved / superseded — do not reopen without a regression
- Address bar Go button, address selection, and Home page foundation: PR #3 merged.
- Home icon and installer location choice: PR #5 merged.
- Tabs/session, bookmarks/history, Memory Saver, fullscreen/data-folder migration safety, updater diagnostics: PR #8 merged; additional acceptance refinements are in #23.
- Historical PRs #2/#4/#6/#7/#9/#17/#20/#22 were closed as superseded; their work is represented in later branches.
- Do not treat a passing CI build as user-PC acceptance.
