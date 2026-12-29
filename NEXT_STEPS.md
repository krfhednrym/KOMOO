# Next steps
1. **Browser UX PR #3:** review the implementation and wait for GitHub Actions. It adds the Go arrow, easier address selection, and a bilingual home page with Google search and fixed quick links. Do not claim it is tested on the user's PC.
2. **Data migration PR #2:** GitHub Actions Build run #7 passed. Review the staged-copy/hash-verification behavior and remaining failure-recovery caveats before merging.
3. **Data folder:** confirm the exact D: folder path and whether it was selected through KOMOO's Data button or created/configured manually. Verify app usage and migration safely without deleting the source.
4. Translation: not implemented in v0.1.0. Design it as a later feature; do not classify it as a failed test of an existing feature.
5. After approved browser changes are merged and released, user validates the new release. Then exercise in-app update (requires a second release; M2).
6. M3: tabs, history, bookmarks, memory saver.
## How to build/release
- Local (Linux): `dotnet run --project tests/Komoo.Tests` (app itself only builds in CI; NuGet is blocked in Claude's cloud).
- Release: change VERSION and merge to main (.github/workflows/build.yml).
