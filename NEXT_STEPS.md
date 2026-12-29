# Next steps
1. User: download KOMOO-win-Portable.zip (v0.1.0), extract on D:, run, report (screenshot).
2. Fix what he reports on branch claude/<topic>, bump VERSION to 0.1.1, PR, merge: the release is automatic. He presses "تحديث البرنامج" (this verifies delta updates, M2).
3. M3: tabs, history, bookmarks, memory saver.
## How to build/release
- Local (Linux): `dotnet run --project tests/Komoo.Tests` (app itself only builds in CI; NuGet is blocked in Claude's cloud).
- Release: change VERSION and merge to main (.github/workflows/build.yml).
