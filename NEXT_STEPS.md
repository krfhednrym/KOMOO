# Next steps
1. **Address bar UX:** add a visible Go/arrow button; make selecting/replacing the current URL easier (user reports clicking the blank area does not select all; Ctrl+A works). Preserve keyboard Enter navigation.
2. **Home/start page:** plan a useful home page instead of Home always navigating directly to Kick; user suggested shortcuts and a search field. Confirm the proposed contents before implementation.
3. **Data folder:** ask for/confirm the exact D: folder path and whether it was selected through KOMOO's Data button or created/configured manually. Verify the app uses the chosen folder and test migration safely without deleting the source.
4. Translation: not implemented in v0.1.0. Design it as a later feature; do not classify it as a failed test of an existing feature.
5. After approved browser UI changes, user validates the new release. Then exercise in-app update (requires a second release; M2).
6. M3: tabs, history, bookmarks, memory saver.
## How to build/release
- Local (Linux): `dotnet run --project tests/Komoo.Tests` (app itself only builds in CI; NuGet is blocked in Claude's cloud).
- Release: change VERSION and merge to main (.github/workflows/build.yml).
