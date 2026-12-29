# Next steps
1. **Address bar fix (first):** reproduce the user's report that typing a URL in the top field and pressing Enter did not navigate. Inspect focus/keyboard routing in WebView2/WPF; add a regression test where feasible, then publish via a PR and a patch release.
2. **Data folder:** ask for/confirm the exact D: folder path and whether it was selected through KOMOO's Data button or created/configured manually. Verify the app uses the chosen folder and test migration safely without deleting the source.
3. Translation: not implemented in v0.1.0. Design it as a later feature; do not classify as a failed test of an existing feature.
4. After the address-bar patch, user validates the new release. Then exercise in-app update (requires a second release; M2).
5. M3: tabs, history, bookmarks, memory saver.
## How to build/release
- Local (Linux): `dotnet run --project tests/Komoo.Tests` (app itself only builds in CI; NuGet is blocked in Claude's cloud).
- Release: change VERSION and merge to main (.github/workflows/build.yml).
