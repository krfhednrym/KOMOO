# Decisions (proposed)
| Area | Choice | Alternatives | Why | Cost / limit |
|---|---|---|---|---|
| UI | C# .NET 10 + WPF | WinUI 3; Electron/Tauri | mature, RTL, runs on Win10, lighter than Electron | plainer look without a theme kit |
| Browser | WebView2 | CEF | system runtime, auto security updates, small download | limited extension APIs |
| Player | libmpv | LibVLCSharp; web player | HLS, hardware decoding, shaders (Anime4K/FSRCNNX) | check LGPL/GPL of the chosen build |
| Updates | Velopack | own updater; MSIX | delta updates from GitHub Releases, MIT | installer layout is Velopack's |
| Storage | SQLite + JSON settings | LiteDB | standard, small | |
| Theme | to choose in M1 (WPF-UI is first candidate) | MaterialDesignInXaml, HandyControl | | audit license/footprint first |
Confidence: medium. Footprint on target laptop: not measured. STT provider: decide at subtitle milestone.
