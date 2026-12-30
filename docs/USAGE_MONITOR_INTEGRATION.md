# M5 usage monitor integration plan — 2026-12-30

## Status — implementation in PR #35

The UsageLedger and HLS estimator originated in PR #10. PR #35 now wires actual browser network-byte accounting into the multi-WebView2 MainWindow:
- Core NetworkUsageTracker correlates CDP requests by tab and records normalized host + bytes only.
- App NetworkUsageMonitor attaches and retains the five Network-domain event receivers for every tab before navigation, enables Network once per CoreWebView2, serializes event processing on the WPF dispatcher, and saves on a four-second debounce plus shutdown.
- UsageMonitorWindow exposes session, today, 7-day, 30-day, lifetime totals, top hosts, and confirmed clear.
- The real-app test uses a local HTTP server with a unique 32 KiB payload and verifies non-zero session bytes plus the 127.0.0.1 host row.
- Core tracker tests cover per-tab IDs, duplicate suppression, cache/service-worker exclusion, failed requests, redirect final-host attribution, tab cleanup, and clearing in-flight requests.

Status remains **CI pending**. Do not claim Windows build or live app acceptance until the exact branch head passes the Windows Build/Real App workflows.

## WebView2 telemetry surface

- After each WebView2 instance is initialized, call CoreWebView2.GetDevToolsProtocolEventReceiver for Network.requestWillBeSent, Network.responseReceived, Network.requestServedFromCache, Network.loadingFinished, and Network.loadingFailed.
- Enable the Network domain once per CoreWebView2 with CallDevToolsProtocolMethodAsync("Network.enable", "{}"). Attach receivers before the first page navigation.
- requestWillBeSent supplies requestId and request.url; responseReceived supplies response.url and cache/service-worker flags; requestServedFromCache is an explicit cache signal; loadingFinished supplies encodedDataLength; loadingFailed closes an incomplete request.
- Prefer loadingFinished.encodedDataLength as the transferred-byte measure. Do not count encodedBodyLength as network usage: it is the body size before content encoding and excludes headers/transfer framing. Do not count cache/service-worker responses as network bytes.
- CDP request IDs are scoped to a WebView2/CoreWebView2 session. Namespace every ledger ID with the KOMOO tab ID. Handle redirects deliberately; if requestWillBeSent contains redirectResponse, account for the redirect response separately or document that redirect overhead is excluded.
- Keep only a bounded map of outstanding request IDs; remove entries on loadingFinished/loadingFailed and clear them when a tab's WebView2 is disposed.
- Do not persist full URLs, query strings, headers, cookies, or request bodies. Extract only the host using Uri.IdnHost.ToLowerInvariant(); do not claim eTLD+1 grouping unless a Public Suffix List implementation is added.

## Tracker design

Create a small testable CoreWebView2-independent NetworkUsageTracker that accepts normalized events and a UsageLedger. The WPF adapter parses WebView2 event JSON and forwards:
1. Request started: store tabId + requestId -> host + cache flags + redirect generation.
2. Response received: update final URL/host and mark fromDiskCache/fromServiceWorker.
3. Cache event: mark request as cached.
4. Loading finished: if not cached/service-worker, parse finite positive encodedDataLength and call UsageLedger.Record(tabId + requestId + generation, host, bytes, fromCache:false).
5. Loading failed: remove pending state without recording a successful byte total.

Call UsageLedger.Save on a 3–5 second debounce and on orderly app shutdown, not once per request. The tracker must be per CoreWebView2 but share one UsageLedger across all tabs. If events arrive off the UI dispatcher, marshal the mutation to one serialized context or make the ledger explicitly thread-safe.

## Downloads and HLS

- WebView2 DownloadStarting/DownloadOperation byte counters need a separate adapter. Check whether CDP loadingFinished reports the download; avoid double-counting. Record only the final transferred bytes once or maintain a clearly labelled live estimate.
- HLS playlist/variant parsing is an estimate, not actual network traffic. Keep actual bytes and HLS projected bytes in separate fields/UI labels. Do not add the estimate to the actual usage total.
- A future HLS adapter may capture only small .m3u8 response bodies with Network.getResponseBody, parse selected variant bandwidth/duration using HlsEstimator, and stop tracking when the player changes source. Do not capture media segments or store playlist URLs.

## UI and user expectations

- One compact usage button opens a bilingual panel with session total, today, 7-day and 30-day totals, lifetime total, and top hosts.
- The panel identifies actual browser-level transferred bytes and explicitly states that this is not Windows-wide or ISP/router usage.
- HLS estimates remain separate and are not currently shown in this panel or added to actual-byte totals.
- Provide a user-confirmed clear/reset action; the implementation clears both UsageLedger and all in-flight tracker requests.
- aria2 downloads run in a separate process and are not included in WebView2 CDP totals. A future aria2 adapter must avoid double-counting.
- Do not store full URLs, query strings, headers, cookies, tokens, or page content. Diagnostics contain event names/errors only.
- Browser-level encodedDataLength is not guaranteed to match router/ISP accounting byte-for-byte.

## Tests and remaining acceptance

- Implemented core tests: two tabs with overlapping CDP IDs do not collide; repeated IDs are deduplicated; disk-cache and service-worker responses add zero; failed requests are discarded; redirects are attributed to the final response host; tab close clears only that tab's pending requests; ClearAll discards all pending requests.
- Implemented real-app test: local HTTP server returns a unique 32 KiB payload; the app navigates via its actual address bar; Usage Monitor must show non-zero session bytes and a 127.0.0.1 host entry.
- Still required after CI: Windows 10 acceptance on the target 8 GB laptop; measure CPU, memory, and write frequency with several tabs; validate exact CDP byte semantics for redirects/cache against a known payload. These checks must not be replaced by an unverified claim.

## API references

- Microsoft Learn: CoreWebView2.GetDevToolsProtocolEventReceiver: https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2.getdevtoolsprotocoleventreceiver
- Microsoft Learn: CoreWebView2DevToolsProtocolEventReceiver: https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2devtoolsprotocoleventreceiver
- Chrome DevTools Protocol Network domain: https://chromedevtools.github.io/devtools-protocol/tot/Network/
