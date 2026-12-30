# Browser foundation assessment — 2026-12-30

## Why this review exists
The user's acceptance feedback makes the intended browser foundation a P0 product requirement: KOMOO was expected to reuse an existing open-source Chromium/Brave browser foundation and customize it, rather than recreate browser chrome and management features around an embedded browser control.

## Pinned Brave baseline (source-only; not yet built)

The selected stable baseline is **Brave v1.101.68**, released 2026-12-22, based on **Chromium 159.0.8154.113**. The signed annotated tags were verified through GitHub's tag metadata:

- `brave/brave-browser` tag `v1.101.68` → commit `0c1f04c0229aec50ac924dd84273bc1508b05f83` (annotated tag object `d746ba47a501350d39def4cf4bbf2c68b85591f3`; signature verified).
- `brave/brave-core` tag `v1.101.68` → commit `7f787fb072e48b9d49afea29a657e411b96e5d10` (annotated tag object `61548356e126cdf74c7267fa03bd7c07d47ee6a4`; signature verified).
- The browser tag's `package.json` pins the `brave-core` project to the same `v1.101.68` tag.

This makes the source baseline reproducibly identifiable; it does **not** establish that a local checkout, Chromium sync, or Windows build has succeeded. The next proof is a dedicated high-memory/high-disk Windows runner build, with measured resource use and an unmodified baseline artifact.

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

## Status
Research and recommendation only. No Brave source was downloaded, built, or integrated in this change. The browser architecture migration is not claimed complete.


## User decision — selective reuse, not a full Brave fork (2026-12-30)

The user has chosen the second path after considering the build and maintenance burden of a complete Brave/Chromium fork. **Do not proceed with a full Brave-derived browser migration or provision a Chromium build runner as a project prerequisite.** Keep the current KOMOO host architecture while selectively adopting mature, license-compatible components and proven capabilities that solve specific KOMOO requirements.

### Selection rules
- Reuse only components that can be integrated and maintained independently; do not import the entire Brave application or Chromium source tree.
- Prefer upstream-supported APIs, extension-compatible interfaces, and well-maintained libraries over copying large internal Brave patches or private APIs.
- For every candidate, record its exact upstream version/commit, license and notices, Windows/.NET compatibility, dependencies, disk/RAM impact, security-update cadence, and replacement/removal path.
- Keep KOMOO-specific functionality (Kick workflows, player integration, downloader, monitor, component updater and user data) as first-class modules; avoid coupling them to a particular browser engine.
- Do not claim that selecting or researching a component means it has been integrated or tested.

### Priority component areas to evaluate
1. Privacy/ad/tracker protection rules and filter-list update mechanisms.
2. Fingerprinting-protection options that can be delivered through supported browser APIs or isolated components.
3. Extension compatibility/management and browser UX patterns that can be implemented without importing Brave's full shell.
4. Memory-saving/page-discard behavior where the host engine exposes safe, supported controls.
5. Dark mode/eye-comfort and media/video quality capabilities only where an independently maintainable implementation exists.

### Delivery process
Create a component-by-component evaluation matrix, then implement one bounded integration at a time behind the existing component manager. Each component must have a license/provenance record, explicit enable/disable and rollback behavior where applicable, tests, and a documented fallback. Preserve the existing WebView2 host as the current baseline; reassess the host only if a future component demonstrably cannot meet requirements.

The pinned Brave v1.101.68 source details above remain research reference material only. They are not a commitment to build or fork Brave.
