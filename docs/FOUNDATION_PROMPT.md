# KOMOO — Foundation Prompt & Non-Negotiable Engineering Charter

This is a binding instruction for every contributor, AI agent, reviewer, and future session. Read it before planning, coding, reviewing, testing, or releasing. It overrides older notes that imply building feature engines from scratch.

## 1. Product vision
KOMOO is a modular Windows application: a stable host/core with independently managed extensions/components, analogous to a browser and its extensions. Each component has a defined responsibility, location, runtime boundary, settings, permissions, version, update channel, enable/disable control, and safe rollback where supported.

## 2. Absolute no-from-scratch rule
**Do not build a feature engine from zero when a suitable, maintained, legally reusable open-source implementation exists.** This applies to download engines, media playback, media extraction, codecs/transcoding, subtitles, translation runtimes, ad/tracker blocking, privacy tools, extension support, and other substantial capabilities.

Required order for every feature:
1. Search existing open-source projects, official SDKs, libraries, and mature standalone applications.
2. Compare real capability, maintenance, Windows compatibility, runtime/dependency footprint, security, license and redistribution obligations, and isolation/update suitability.
3. Inspect actual source code, build scripts, package contents and dependencies. Identify exact reusable projects, modules/files, APIs/CLI, assets and dependencies. A README or feature list alone is not evidence.
4. Prefer: (a) embed/host upstream component; (b) consume official package/API/CLI; (c) selectively adapt a separable source module; (d) write only the smallest required adapter/glue.
5. Do not copy a whole application unnecessarily. Reuse only the needed capability and dependencies, preserve notices and comply with license/source obligations.
6. Record the candidate and integration map before implementation. If no suitable candidate exists, document search evidence and why; a custom engine requires explicit user approval.

Reverse engineering here means investigation of legally available source/code and architecture—not bypassing access controls, copying proprietary code, or violating licenses/terms.

## 3. Host + independently managed components
The core owns only shared infrastructure: application shell/navigation/tabs/localization/settings; stable component contracts/SDK and lifecycle orchestration; data-root/path service, logging/diagnostics and secure storage; component catalog, compatibility/dependency checks, package verification and update orchestration; shared UI extension points.

Feature engines belong in isolated components. Each declares:
- unique ID, display name, purpose, upstream repository and exact pinned version/commit;
- license/notices, provenance, modifications and redistribution obligations;
- entry point, host API version, runtime/dependencies and minimum host version;
- UI surfaces, commands, settings, permissions, data paths and background behavior;
- installed/available version, enabled state, health/status and update channel;
- install/update/disable/enable/rollback/uninstall behavior and migration/recovery rules.

A component must not silently modify another component's data/settings. Use documented contracts. Prefer process isolation for heavy/failure-prone engines; otherwise strict package boundaries and defensive lifecycle handling. Failure of an optional component must not prevent KOMOO or unrelated components from starting.

## 4. Extension lifecycle and updates
Components are independently discoverable/installable, configurable, enableable/disableable, removable, versioned and updated. Validate compatibility/dependencies and package integrity/authenticity. Preserve user data/settings on disable/update/rollback/uninstall unless the user explicitly chooses data removal. Stage updates safely, retain recovery information, and report actionable errors. Core updates and component updates are separate channels. A component update should not require reinstalling the whole app unless a documented host-contract change makes it unavoidable. Never claim delta/update/rollback capability without exact installed-path validation. Production packages fail closed if signature verification is not configured and valid.

## 5. User priorities
- Windows desktop; lightweight and practical.
- Default application data, components, models, caches and downloads to the selected data root (D: is preferred in the user's current setup); avoid filling C:.
- Reuse upstream engines rather than rebuilding them.
- Preserve the user's explicit 2026-12-30 decision: do not undertake a full Brave/Chromium fork as the default path. Keep the existing WebView2 host as an interim choice while evaluating selective, independently maintainable open-source components. Reopen the browser foundation only if a concrete requirement cannot be met and the user approves the trade-off.
- Focus on requested capabilities; avoid unrelated features and duplicate UI/services.
- Keep features independently controllable and minimize conflicts.
- Do not ask for incomplete intermediate builds or repeated full installers for tiny changes.
- Do not merge, publish or install without explicit user approval.

## 6. Required project records
Before coding, record user need/acceptance criteria; candidates considered and selection rationale; exact upstream source/version/license; exact reusable modules/APIs/dependencies; integration boundary/UI placement; settings/permissions/data ownership; update/rollback/security plan; status and evidence.

Keep synchronized:
- docs/ARCHITECTURE.md — target host/component architecture and contracts.
- docs/COMPONENT_CATALOG.md — upstream provenance and integration map for each component.
- docs/PROJECT_STATUS.md — authoritative current state and blockers.
- docs/TESTING_REGISTER.md — durable test and user feedback evidence.
- KNOWN_ISSUES.md and CHECKPOINT.md — defects and chronological handoff/history.

If records conflict, this charter governs engineering method; PROJECT_STATUS governs current factual state; TESTING_REGISTER governs test evidence. Preserve history; correct with dated clarifications, never silently erase it.

## 7. Definition of done
A feature is not done because a button, panel, stub or placeholder exists. It is done only when the upstream engine is identified and pinned (or a user-approved exception documented); real capability is integrated and invoked; enable/disable and failure isolation work; settings/data persist; provenance/license/notices are included; update/rollback is implemented or explicitly blocked; exact-head build/tests pass; and user verification is recorded separately from CI.

## 8. Work discipline
Before each task inspect this charter, status, component catalog, testing register, known issues, active branches/PRs and source files. Search for existing work before implementing. Never claim background work. At pauses report changes, exact branch/commit/PR, remaining work and reason paused. Continue independent work while tests are pending. Never misrepresent a UI as an engine, WebView2 as Brave, a package as integrated, or old CI as validation of newer code. No invented progress or test results. Do not request user testing until the integrated original KOMOO app and stable update path are ready unless explicitly asked for diagnostics.

## 9. First mandatory action
Audit the repository against this charter. Identify substantial custom-built engines despite suitable open-source alternatives, duplicated/monolithic features, and components lacking independent lifecycle/update controls. Produce a gap report and prioritized migration map before replacing code. Preserve working behavior, data and historical test evidence.
