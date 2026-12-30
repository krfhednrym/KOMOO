# Browser foundation assessment — 2026-12-30

## Why this review exists
The user's acceptance feedback makes the intended browser foundation a P0 product requirement: KOMOO was expected to reuse an existing open-source Chromium/Brave browser foundation and customize it, rather than recreate browser chrome and management features around an embedded browser control.

## What the current repository actually is
- The current host is a C#/.NET WPF application.
- Its browser surface is Microsoft Edge WebView2.
- WebView2 provides an embedded Chromium-based rendering/runtime surface; it does not make KOMOO a Brave fork and does not provide Brave's complete browser application, chrome, profile management, extension UX, or native browser feature set.
- The current product README describes KOMOO as an app inspired by Kicker, and the proposed architecture describes WPF + WebView2.

## Candidate paths

### A. Fork Brave (closest match to the user's stated expectation)
Brave's own documentation says desktop Brave is built on Chromium, with Brave Core adding/removing functionality through patches. The build fetches Chromium and Brave Core plus their dependencies. This is the most direct way to inherit a complete mature Chromium browser application rather than reimplement tabs, bookmarks, history, browser chrome, extension surfaces, and profile behavior.

Costs and risks:
- This is a major product architecture migration, not a small dependency swap.
- Chromium's current Windows build guide lists x64, Windows 10+, at least 100 GB of free NTFS disk, and says more than 16 GB RAM is highly recommended; its current toolchain guidance requires Visual Studio 2026. Brave's Windows guide has its own pinned/prerequisite guidance, so exact versions must be aligned to the selected Brave revision.
- The user's primary HP environment has 8 GB RAM and limited free space on C:, so a local full Brave/Chromium checkout and build is not a viable assumption. D: has more capacity but is a slower HDD, which is also a poor Chromium build workspace.
- Hosted builds may require a dedicated runner with substantially more disk and RAM than ordinary lightweight .NET CI; cost and build duration need measurement.
- Brave Core is MPL-2.0; Chromium has a multi-license tree. A shipped fork needs a source/license notices and modification-compliance plan.

### B. CEF (Chromium Embedded Framework)
CEF tracks Chromium release branches and can provide a distributable embedded Chromium engine. It is useful when an application deliberately owns its own UI shell. It does not provide the full Brave browser UI or its complete product features, so it does not satisfy the "reuse an existing browser application" expectation by itself.

### C. Keep WebView2
This is the smallest and lightest current integration path and fits the existing WPF app. It remains an embedded browser surface, not a Brave fork. It should only remain the chosen browser foundation if the user explicitly accepts a custom WPF browser shell rather than inheriting a full browser product.

## Recommendation
For the stated product direction, evaluate a Brave-derived browser as the primary browser application and move KOMOO-specific capabilities into a controlled integration layer (extension/web UI/native companion services) rather than continuing to rebuild ordinary browser features. Preserve existing .NET modules only where they provide real value (KOMOO-specific Kick/player/downloader/monitor/update services).

Before committing to a full migration, create a small feasibility spike on a dedicated high-memory/high-disk Windows runner:
1. Pin a specific Brave/Chromium release and record its source commit and license set.
2. Produce an unmodified branded test build first, with reproducible build and update pipeline.
3. Measure runner disk, RAM, build duration, package size, startup, idle RAM, and update/security servicing.
4. Prove how KOMOO modules integrate without unsafe private APIs or a second detached browser window.
5. Only then migrate the current WPF/WebView2 shell; do not discard working business modules until equivalent integration is proven.

## Sources
- Brave explanation of Chromium + Brave Core patch architecture: https://support.brave.app/hc/en-us/articles/10742158329613-What-does-Brave-remove-from-the-Chromium-engine
- Brave Core README and initialization model: https://github.com/brave/brave-core
- Brave Windows development environment: https://github.com/brave/brave-browser/wiki/Windows-Development-Environment
- Chromium Windows build requirements: https://chromium.googlesource.com/chromium/src/+/main/docs/windows_build_instructions.md
- CEF branch/build model: https://github.com/chromiumembedded/cef/blob/master/docs/branches_and_building.md

## User requirement / release gate
The user reiterated that the expected foundation is an existing open-source Brave/Chromium browser application, not a browser UI recreated around WebView2. Treat this as an explicit product requirement, not a cosmetic preference. The current WebView2 branch may be used for engineering/acceptance work, but must not be described as a Brave-based final browser. Before publishing it as the final product, either complete the Brave-derived feasibility/migration or obtain the user's explicit approval for a clearly identified WebView2 interim release.

## Status
Research and recommendation only. No Brave source was downloaded, built, or integrated in this change. The browser architecture migration is not claimed complete.
