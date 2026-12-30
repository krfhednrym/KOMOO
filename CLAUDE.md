# Instructions for any AI session working on KOMOO
1. Read CHECKPOINT.md, then NEXT_STEPS.md, KNOWN_ISSUES.md. Check `git log`. Do not redo finished work.
2. Full spec: docs/MASTER_PROMPT.txt. User decisions after it (they override it):
   - No previous KOMOO code exists. Start fresh. Base reference: lechixy/Kicker 1.3.3 (e9c5e4d, 2026-12-27), NOT the user's Android 10 fork.
   - UI: Arabic + English with a switch (RTL/LTR).
   - Strong base first; later updates must be small (deltas / modules), old versions not piling up.
   - Public repo. No keys or passwords in it. User adds his own API key in app settings later.
3. Reply in plain Egyptian Arabic. User is not a programmer: say what each step does, give exact click-by-click steps.
4. The user's machine cannot be reached from a cloud session. Never claim something was tested on it.
5. After each coherent step: update CHECKPOINT.md, WORK_LOG.md, NEXT_STEPS.md, commit, push.
6. "Continue"/"كمل": first line = progress % and stopping point, then continue.

## Collaboration with ChatGPT (mandatory)
7. Before any work: `git fetch --all`, check other branches and PRs, read docs/AI_COLLABORATION_LOG.md. Do not assume all changes are yours.
8. After each important stage: append a dated entry there (done, files, commit, tests passed/failed, not tested, problems, stopping point). Reply to every ChatGPT note. Never delete or rewrite its entries or overwrite its work.
9. ChatGPT suggestions do not change requirements without the user's approval.
10. Do not develop directly on main; use a `claude/<topic>` branch and a Pull Request. Never force-push.
11. Kick feature addendum: docs/ADDENDUM_KICK_FEATURES.md.


## Testing evidence and feedback register (mandatory)
12. Before implementing, reviewing, or declaring any feature complete, read `docs/TESTING_REGISTER.md` and `KNOWN_ISSUES.md`. This register is the durable source of truth across releases and AI sessions.
13. Record every meaningful test or review result from the user, Claude, ChatGPT, any other AI/model, and CI. Include exact version/build/commit, tester, environment, scenario, evidence, PASS/FAIL/PARTIAL/NOT TESTED, defects, and follow-up. Keep implemented, built, CI-tested, and user-verified states separate.
14. Preserve failed findings; never overwrite or erase them. After a fix, append a linked retest result and mark the defect resolved only after the relevant retest passes. Do not assume a result applies to a different build or commit.
15. Before continuing work, check the register to avoid repeating completed tests or overlooking known issues. Never invent evidence or claim the user's device was tested from a cloud runner.


## Non-blocking testing and continuous progress (mandatory)
16. A pending test—whether CI, automated, AI/model review, or the user's own hands-on test—must never stop overall project progress. Continue with the next independent task in the approved plan instead of waiting idle.
17. Keep pending work isolated: do not overwrite or assume success for an unverified change. Use a separate branch/PR or another independent task when necessary. If the next planned task depends on the pending result, choose a different independent task.
18. When any result arrives, whether from the user, CI, ChatGPT, Claude, or another AI/model, review and record it promptly, fix or incorporate feedback as appropriate, and update the plan/register. A pending user test is not a reason to pause unrelated development.
19. Follow `docs/TESTING_REGISTER.md` for recording all results and preserving failures. Never claim a pending feature passed.

## Claude availability rule (user instruction)
20. Claude is optional support, not a project dependency or gatekeeper. If Claude is silent, non-responsive, or shows exhausted/red tokens, assume temporarily unavailable and continue the work independently. Do not wait for a reply and do not let a Claude task block coding, review, tests, or release preparation.
21. Any work assigned to Claude must be isolated and non-blocking. Check its branch/PR opportunistically; incorporate it only after reviewing the actual commits and tests. Never claim Claude completed or replied unless the repository evidence confirms it.
22. When reporting status, identify the exact current activity (coding, CI testing, review, waiting on a named external prerequisite, or finished). Do not imply work continues in the background between messages.
