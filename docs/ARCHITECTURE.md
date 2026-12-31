# KOMOO Architecture — Open-Source Component Host

**Mandatory:** Read docs/FOUNDATION_PROMPT.md before implementation. KOMOO is an integration platform, not a collection of feature engines reimplemented from scratch.

## Product shape
KOMOO consists of a small stable host and independently managed feature components, analogous to a browser plus its extensions.

```mermaid
flowchart TB
  User[User] --> Shell[KOMOO Host / Shell]
  Shell --> Manager[Component Manager]
  Shell --> Contracts[Stable Component SDK / Contracts]
  Manager --> Catalog[Catalog + Signed Manifests]
  Manager --> Lifecycle[Install / Enable / Disable / Update / Rollback]
  Contracts --> Browser[Browser component]
  Contracts --> Player[Media player component]
  Contracts --> Downloader[Download component]
  Contracts --> Kick[Kick integration component]
  Contracts --> Privacy[Ad & privacy component]
  Contracts --> Subtitles[Subtitles / translation component]
  Contracts --> Usage[Network usage component]
  Lifecycle --> Browser
  Lifecycle --> Player
  Lifecycle --> Downloader
  Lifecycle --> Kick
  Lifecycle --> Privacy
  Lifecycle --> Subtitles
  Lifecycle --> Usage
```

This is the target architecture, not a claim every component/lifecycle action is implemented.

## Host responsibilities
The host owns only the WPF shell, navigation, tabs, localization, settings and component manager; stable component SDK/contracts, lifecycle orchestration and capability permissions; data-root/path abstraction, logging/diagnostics and secure storage; catalog, compatibility/dependency checks, package verification and update orchestration; shared UI extension points. It must not own duplicated feature engines.

## Component contract
Each component declares ID/name/purpose; upstream repository and pinned version/commit; license/notices/modifications/redistribution obligations; host API version, entry point, runtime/dependencies and permissions; UI contributions and commands; owned settings/data paths and migration rules; enabled state, installed/available versions, health and update channel; install/update/disable/enable/rollback/uninstall capabilities. Prefer process isolation for heavy or failure-prone engines. Optional component failure must not crash the host or unrelated components.

## Upstream-first integration workflow
1. Search mature open-source projects, official SDKs and libraries.
2. Compare features, maintenance, Windows/runtime compatibility, footprint, security and license.
3. Inspect source, build scripts, package contents and dependency graph.
4. Pin exact upstream version/commit and identify exact modules/APIs/assets.
5. Embed/host upstream engine or consume official package/API/CLI; selectively adapt source only if necessary.
6. Write only adapters, host integration and requested UI. Never reimplement the engine while a suitable upstream option exists.
7. Preserve notices and comply with redistribution/source obligations.
8. Record the map in docs/COMPONENT_CATALOG.md before coding.

If no suitable upstream implementation exists, document the search and request explicit user approval before creating a custom engine.

## Component lifecycle
Each extension is independently installed/discovered, configured, permissioned, enabled/disabled, removed, updated and rolled back where safe. Preserve data/settings. Validate compatibility/dependencies and package integrity. Core updates and component updates are separate. Production packages fail closed unless signature verification is configured and valid. Do not claim lifecycle readiness without exact installed-path validation.

## Storage and performance
All components/models/caches/downloads use the configured data root; D: is preferred for the current setup. Components own declared subdirectories; no hard-coded user paths. Keep host lightweight; avoid bundling duplicate applications; lazy-load heavy engines and shut them down cleanly.

## Current implementation status
This document defines the target architecture only. Actual status/blockers/evidence are in docs/PROJECT_STATUS.md, docs/COMPONENT_CATALOG.md and docs/TESTING_REGISTER.md.

## Legacy notes
Older proposals describing direct feature modules are capability boundaries only, not permission to build engines from scratch. The upstream-first component rule takes precedence.
