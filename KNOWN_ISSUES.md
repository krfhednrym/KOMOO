# Known issues and risks
| Issue | State |
|---|---|
| Address field has no visible Go/arrow button; selecting/replacing the full URL is inconvenient | UI improvement requested; Enter navigation works |
| Home control navigates to Kick; user wants a useful start page with shortcuts and search | proposed browser feature; design/confirm before implementation |
| Page translation is absent in v0.1.0 | not implemented; planned feature, not a test failure |
| User-created D: data folder: exact path and selection/migration route not confirmed | open: confirm and verify safely |
| Cloud session cannot run/test a Windows GUI; user must test each release | open |
| Kick's private web APIs may change or reject non-browser requests (not tested) | open: test in M3 |
| User's laptop had VIDEO_TDR_FAILURE blue screens (Nov 2026); confirm fixed before GPU features | ask user |
| WebView2 supports only a subset of extension APIs; TubeSize may not run | plan: native port |
| Windows 10 support horizons (WebView2 updates to Oct 2028 per Microsoft) | watch |
| First update (delta) not exercised until a second release | open |
| Setup.exe installs under C: by default; use the Portable zip on D: | documented |
| Builds are unsigned: Windows SmartScreen may warn | expected |
| Actions v4 warn about Node 20 deprecation | open, harmless now |
