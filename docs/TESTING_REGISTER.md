# Testing & Feedback Register

This file is the project's durable source of truth for test evidence and feedback across releases, branches, and AI reviewers. It prevents later work from repeating tests, overlooking known defects, or treating an untested feature as complete.

## Mandatory rules

1. **Record every meaningful test result** for every build/version, whether performed by the user, Claude, ChatGPT, another AI/model, or CI. Record both successes and failures.
2. Identify the exact subject whenever possible: release/version, branch, commit SHA, build/package, platform, and test environment. Never silently transfer a result from one build or commit to another.
3. For each test, record who/what tested it; exact build/version and commit SHA when available; environment and conditions; feature and scenario; observed result and evidence/source; status (**PASS**, **FAIL**, **PARTIAL**, or **NOT TESTED**); defects, severity/impact, and follow-up action.
4. Keep **implemented**, **built**, **automatically tested**, and **manually verified by the user** as separate states. Code existing or CI passing does not prove real-world behavior on the user's device.
5. When any AI/model reviews a build or test report, preserve its actionable findings here before the next implementation stage. Include reviewer identity if known; summarize evidence and findings rather than relying on chat history.
6. Before implementing or declaring a feature complete, all contributors and AI sessions must check this register and `KNOWN_ISSUES.md`. Do not repeat a test already recorded unless a new build, changed condition, regression, or explicit recheck justifies it.
7. When a defect is fixed, do not erase the original failure. Append a retest entry linked to the fix commit/build, and mark the earlier item resolved only when the retest passes.
8. Append entries; preserve history. Do not invent measurements, fill unknown fields by assumption, or mark untested behavior as passed.
9. Keep sensitive personal data, credentials, tokens, and private logs out of this file. Redact them from evidence.

## Entry template

### YYYY-MM-DD — <version/build/commit> — <feature or test>
- Tester / reviewer:
- Environment / conditions:
- Scenario:
- Result: PASS / FAIL / PARTIAL / NOT TESTED
- Evidence / source:
- Findings / defects:
- Follow-up / status:
