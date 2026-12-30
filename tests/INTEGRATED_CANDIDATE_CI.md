# KOMOO Integrated Candidate CI

This branch is the consolidated Windows validation candidate for the currently stacked
KOMOO browser/download/updater work.

## Single required workflow

The `Build` workflow is the sole automatic CI entry point on this candidate branch.
It builds the app, runs core/usage/component release checks, verifies the pinned aria2
runtime, runs the download engine suite against that same verified binary, exercises
the real application and updater UI, validates MSI migration/profile preservation and
delta package integrity, and uploads the resulting Windows app artifact.

The standalone `Download engine tests` and `Real app test` workflows are retained
for manual `workflow_dispatch` use only, to avoid duplicate automatic runs.

## Candidate composition

This candidate is based on the current stacked chain:
- PR #32 Kick chat consolidation
- PR #26 managed updater / Velopack transition
- PR #37 managed tool path, fullscreen, and downloader validation
- PR #38 download queue persistence and component ZIP hardening

PR #34 PasswordVault/SubtitleFile remains outside this candidate until its user-facing
UI integration and security/product review are complete. Its core-only passing tests
must not be represented as a shipped user feature.

## Release gate

A successful CI run is necessary but not sufficient for release. The exact integrated
candidate must be reviewed, merged through the agreed dependency order, and validated
again on the resulting `main` commit before producing an installer for user testing.
