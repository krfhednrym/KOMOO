# Work log
## 2026-12-29
- Repo created by user (initial commit only). Inspected user's Kicker fork: Android 10 work only, no Windows code.
- User chose upstream Kicker 1.3.3 as reference.
- Cloned Kicker (e9c5e4d) and TubeSize (3cf8e20) read-only; wrote plan docs. No app code yet.
- Added AI collaboration log and rules; compared Kick feature addendum. Docs only.
- M1: Komoo.Core (settings, data folder, address, AR/EN) + tests; WPF + WebView2 shell; CI with smoke test; released v0.1.0.
- Problems met: NuGet and artifact downloads are blocked in the cloud session (CI used instead; screenshot not viewed). `gh pr create` needs GraphQL, which is blocked: use REST `gh api .../pulls`.
- Choice: own small XAML theme instead of WPF-UI (fewer dependencies).
