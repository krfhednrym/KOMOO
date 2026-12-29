# Next steps
1. **Address bar UI:** keyboard Enter navigation works according to the user's clarification. The user noted there is no visible Go/arrow button beside the address field. Confirm whether they want one; do not treat Enter navigation as a bug.
2. **Data folder:** ask for/confirm the exact D: folder path and whether it was selected through KOMOO's Data button or created/configured manually. Verify the app uses the chosen folder and test migration safely without deleting the source.
3. Translation: not implemented in v0.1.0. Design it as a later feature; do not classify it as a failed test of an existing feature.
4. After any approved address-bar UI change, user validates the new release. Then exercise in-app update (requires a second release; M2).
5. M3: tabs, history, bookmarks, memory saver.
## How to build/release
- Local (Linux): `dotnet run --project tests/Komoo.Tests` (app itself only builds in CI; NuGet is blocked in Claude's cloud).
- Release: change VERSION and merge to main (.github/workflows/build.yml).
