# Upstream Component Research — Evidence and Selection

**Status:** Research baseline; not an implementation or approval to merge.  
**Reviewed:** 2026-12-31.  
**Host observed on main:** WPF, `net10.0-windows`, WebView2 NuGet `1.0.4443.33`, Velopack `1.2.161`.

## Executive decision

Do not replace the current browser host or introduce a generic in-process DLL plugin framework as the universal answer. KOMOO needs a **component manager with multiple runtime adapters**, because browser extensions, external engines and data packs have different execution and security models.

The strongest already-proven path is:
- WebView2's own browser-extension API for Chromium extension packages.
- Supervised helper processes for command-line engines such as aria2 and yt-dlp/FFmpeg/whisper.cpp.
- A small, versioned .NET adapter contract for host integration only.
- Existing signed component updater extended with explicit runtime metadata and fail-closed activation.

## 1. Browser extensions — WebView2 native API (preferred, no replacement framework)

**Official API evidence**
- `CoreWebView2Profile.AddBrowserExtensionAsync(folder)` installs an unpacked extension from a local folder.
- `GetBrowserExtensionsAsync` lists installed extensions.
- `CoreWebView2BrowserExtension.EnableAsync` enables/disables and `RemoveAsync` removes an extension; enabled state persists per profile.
- The environment must be created with `AreBrowserExtensionsEnabled = true`.
- Microsoft documents that extension UI entry points such as toolbar icon, badge and popup are not hosted by WebView2's browser chrome. The extension can load but those entry points are missing.
- WebView2 is not full Edge: browser extensions are off by default and some Edge browser features are unavailable. Do not promise Chrome Web Store installation or complete Edge parity.

**KOMOO consequence**
- Use one profile-scoped extension manager backed by these APIs.
- Keep extension payloads in immutable, versioned component folders. Do not edit a folder after installing it: WebView2 documents that modifying installed extension content can cause removal from the profile.
- For every update: stage new folder, validate package and manifest, remove/reinstall or use a versioned folder, verify it appears in profile, then retire old folder only after success.
- KOMOO must provide its own extension toolbar/popup surface if the extension needs icon, badge or popup UI. This is host UI, not a custom browser engine.
- Test each extension's APIs individually; "Chromium-based" does not guarantee every Chrome API works in WebView2.

**Relevant official references**
- WebView2 Profile API: https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2profile
- Browser extension API: https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2browserextension
- WebView2 feature differences: https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/browser-features

## 2. TubeSize — usage monitor candidate (probe is in Claude's branch)

- Upstream: https://github.com/MohamedSayed0573/TubeSize_Extension
- Claude's probe pins upstream commit `766a580554bdfa9561c3fc64226c8334ff852ce3` and builds the extension unchanged, then installs it through WebView2 and checks whether a known 5 MiB transfer appears on its dashboard.
- The probe is in branch `claude/extension-probe`, commit `764c93e1cad4db8d98f2c5c4bb4fdc0ebc5937c7`; it is not yet a production integration.
- At review time, Actions runs `52869975264` (Build) and `52869975355` (Extension probe) were still in progress. No PASS/FAIL conclusion is available.
- If it passes, evaluate the extension unchanged as a separate component first. Only write a thin WebView2 bridge if a demonstrated host integration gap exists. Preserve upstream notices and license; re-check the exact pinned revision's LICENSE before packaging.

## 3. Downloading — retain aria2, evaluate yt-dlp as a separate engine

- Existing KOMOO source already invokes aria2; do not write another segmented-download engine. Move the executable/package and thin process adapter into a versioned helper-process component.
- yt-dlp is a separate upstream extractor/downloader for supported video sites, not a replacement for aria2's general-purpose transfer queue. Treat it as a distinct component with its own version, arguments, update and notices.
- Subtitle Edit's official third-party-component documentation demonstrates a practical Windows data-folder layout for yt-dlp, FFmpeg and mpv, and documents that it uses specific tested versions. Reuse this packaging/dependency knowledge, not necessarily Subtitle Edit's application UI.
- Before shipping, inspect upstream LICENSE and all bundled dependency licenses for each pinned release; do not infer the license of one project from a different project.

## 4. Playback — mpv/libmpv candidate

- Upstream: https://github.com/mpv-player/mpv
- Prefer libmpv if a native embedded player is required; otherwise assess supervised mpv process integration as the safer first milestone.
- Subtitle Edit documents Windows packaging with `libmpv-2.dll` and the Vulkan loader dependency for recent builds. This is useful real-world evidence of runtime packaging pitfalls.
- The host's architecture is x64 Windows, but confirm target CPU instruction set before choosing optimized builds. Do not select AVX2-only packages as the default.
- Validate playback, subtitles, audio tracks, seeking, GPU decode fallback and process/library shutdown on the actual Windows 10 target before declaring complete.

## 5. Subtitles and speech-to-text — reuse separate engines

Subtitle Edit (MIT-licensed application) documents integration of multiple independent third-party tools:
- FFmpeg/ffprobe for media handling.
- mpv/libmpv for video playback.
- yt-dlp for online media URLs.
- Whisper.cpp for local speech-to-text.
- Tesseract for OCR.

Upstream candidates:
- Subtitle Edit: https://github.com/SubtitleEdit/subtitleedit (MIT; application source and useful integration reference).
- Whisper.cpp: https://github.com/ggml-org/whisper.cpp (verify exact release license/notices and model terms).
- FFmpeg: https://ffmpeg.org/ (license depends on build configuration and enabled codecs; inspect exact build's configuration and notices).
- Tesseract: https://github.com/tesseract-ocr/tesseract (verify exact package/dependency licenses).

**Decision:** Do not port all of Subtitle Edit as a monolith. Use it as a map of proven engine combinations and package layout. Keep transcription, OCR, playback and extraction independently installable. Models are separate data assets with their own size, license and storage policy.

## 6. Generic .NET plugin frameworks — not selected yet

Candidate: https://github.com/weikio/PluginFramework
- Project advertises WPF/WinForms/ASP.NET/Blazor support and MIT license.
- Its published README still describes a .NET Core 3.1 package baseline. KOMOO targets .NET 10.
- Therefore it is **not approved** until the exact current NuGet package, supported target frameworks, maintenance status, dependency isolation and unload behavior are verified. A generic in-process assembly loader would also violate the preferred process isolation for third-party engines.
- We should not add this dependency merely to label everything a plugin. The existing updater plus explicit runtime adapters is currently the lower-risk route.

## 7. Required next decisions

1. Receive Claude's TubeSize probe result and compare its source/API findings with the current KOMOO usage monitor.
2. Inspect exact pinned upstream licenses and dependency manifests for aria2, uKick, uBlock Origin Lite, TubeSize, mpv, yt-dlp, FFmpeg and whisper.cpp.
3. Define component IDs/runtime types and package boundaries, then add missing-handler fail-closed behavior and runtime-type validation to the existing updater.
4. Implement WebView2 extension adapter and helper-process supervisor as separate handlers; do not mix them.
5. Keep every candidate unaccepted until actual installed-app verification. CI passing is necessary but not sufficient.

## References used for this review

- Microsoft WebView2 Profile API: https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2profile
- Microsoft WebView2 BrowserExtension API: https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2browserextension
- Microsoft WebView2 feature differences: https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/browser-features
- Subtitle Edit third-party components: https://github.com/SubtitleEdit/subtitleedit/blob/main/docs/third-party-components.md
- Subtitle Edit license: https://github.com/SubtitleEdit/subtitleedit/blob/main/LICENSE
- Weikio Plugin Framework: https://github.com/weikio/PluginFramework


## 2026-12-31 — runtime probe results received after the prior review

### TubeSize — PASS on the dedicated WebView2 probe
- GitHub Actions run 52869975355 completed successfully on branch claude/extension-probe, head 764c93e1cad4db8d98f2c5c4bb4fdc0ebc5937c7.
- The pinned upstream TubeSize source built unchanged, then the probe installed it in WebView2, transferred a known 5 MiB payload, opened the extension dashboard and verified the displayed usage matched the expected 5 MB range.
- This is evidence that this exact pinned build's traffic accounting works in the tested WebView2 runtime and probe scenario. It is not proof of every API/site/traffic type or a full production integration.
- Recommendation: keep TubeSize as the leading candidate for a standalone usage-monitor extension component. Before release, complete a permission/privacy review (especially broad host permissions and webRequest), confirm exact upstream LICENSE/NOTICE from the pinned commit, and verify that the host can surface the extension dashboard because WebView2 has no native extension toolbar popup UI.

### uBlock Origin Lite — live lifecycle probe PASS; integrated app workflow still incomplete
- In the Build workflow for the same candidate head, the dedicated live uBOL enable/disable/update/rollback probe completed successfully.
- The core test suite, usage test suite, component manifest signing tests, repository component package/signing tests, app publish, pinned aria2 runtime verification and package inventory steps also completed successfully.
- At the last check, the full Build workflow was still in progress at the app startup/screenshot smoke step; real app navigation and in-app updater UI steps had not yet completed. Therefore there is no overall integrated Build PASS yet.
- This validates the tested uBOL lifecycle path in the CI harness, not production feed availability: the main app still has no pinned production public key and no live signed component feed.

### Decision update
- TubeSize and uBOL are now supported by runtime probe evidence, so they can move from “unproven candidate” to “CI-probed candidate”.
- Neither is approved as a released KOMOO feature until package signing/feed, user-visible UI, failure recovery, permissions/privacy, and actual installed application behavior are verified.


### TubeSize pinned-source privacy and permission review
- Verified the exact pinned source commit's LICENSE: MIT, copyright Mohamed Sayed (2026). Preserve the notice and license with any redistributed package.
- The exact pinned manifest declares Manifest V3, host_permissions `<all_urls>`, and permissions `activeTab`, `storage`, `webRequest` (plus Chromium `favicon`). The background listener observes completed requests across `<all_urls>` and reads Content-Length response headers; the page-world script patches fetch/XHR and classic workers to count streaming/chunked responses without Content-Length. The probe demonstrates a successful 5.24 MB reading for a known 5 MiB response.
- Its pinned PRIVACY.md says usage totals and video metadata stay in local IndexedDB/storage and are not sent to the developer; size-estimate requests go directly from the user's browser to YouTube/Twitch/Kick endpoints/CDNs and may include site cookies when logged in. It stores origin-level usage, video IDs, titles/channel metadata and some Twitch/Kick page URLs. This is a local-first design, but the broad `<all_urls>` permission is still powerful and must be shown clearly to users.
- Recommendation: do not strip `<all_urls>` blindly because all-sites tracking is the product's core feature. Instead expose a clear opt-in for all-sites monitoring, explain that traffic metadata is processed locally, provide an obvious disable/clear-data action, and make sure the user can choose narrower host access if they only want supported video sites. Audit every network call and verify no telemetry endpoints are introduced by dependencies/build changes.
- The probe passed with MSB3277 WindowsBase version conflict warnings because the test harness uses WinForms while the WebView2 package also resolves its WPF assembly. The runtime test succeeded, but the harness should be aligned to WPF or the conflict explicitly resolved to avoid warning noise and ensure it reflects KOMOO's actual host technology.


### Integrated Windows CI — final result
- Build workflow run 52869975264 completed with conclusion **success** on candidate head 764c93e1cad4db8d98f2c5c4bb4fdc0ebc5937c7 (branch claude/extension-probe; based on current main at the time).
- The completed steps include core tests, usage tests, component manifest signing, repository component packaging/signing, live uBlock Origin Lite enable/disable/update/rollback probe, self-contained win-x64 publish, pinned aria2 runtime verification, dependency inventory, app startup/screenshot smoke, and real app navigation plus in-app updater UI test.
- Dedicated TubeSize probe run 52869975355 also completed successfully and its log explicitly shows WebView2 Runtime 158.0.4370.61, TubeSize installed/enabled, 5 MiB transfer, dashboard totals 5.24 MB and `PROBE PASSED`.
- Scope limitation: this validates the tested CI runner environment and the current main app snapshot. It does not mean the feature set is complete, that the signed component feed is production-configured, or that the user's installed Windows 10 machine has been tested. The CI probe harness also emitted non-fatal MSB3277 WindowsBase reference-conflict warnings.
