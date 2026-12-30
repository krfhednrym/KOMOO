# M5 usage monitor integration plan — 2026-12-30

## Status

PR #32 now wires the UsageLedger to every WebView2 tab through a bounded per-tab Network-domain tracker and adds a bilingual Network Usage Monitor window. The monitor reports session, today, 7-day, 30-day, lifetime, and top-host totals; it excludes cached/service-worker responses and stores host names only. The Core tracker has unit tests for per-tab request-ID isolation, cache exclusion, failure cleanup, and tab-close cleanup. Exact-head Windows build and real-app UI validation are pending. Controlled local HTTP transfer verification is still required before calling the measurement fully accepted.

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
- The current Usage Monitor does not yet display HLS projected estimates; actual CDP transfer bytes remain separate. A future HLS adapter may capture only small .m3u8 response bodies with Network.getResponseBody, parse selected variant bandwidth/duration using HlsEstimator, and stop tracking when the player changes source. Do not capture media segments or store playlist URLs.

## UI and user expectations

- One compact usage button opens a panel with session total, today, 7-day and 30-day totals, top hosts, and a separate HLS estimate line.
- The panel must identify cache-excluded actual network bytes versus estimates. Avoid false precision: browser-level encodedDataLength is not guaranteed to match router/ISP accounting byte-for-byte.
- Provide a user-confirmed clear/reset action; it must also reset UsageLedger's request-ID dedupe state.
- Use a configurable retention cap and a small rotating diagnostic log that never stores full URLs or tokens.

## Required tests before integration/release

- Local HTTP server: known payload sizes, redirects, cache hit, service-worker response, failed request, zero-byte response, and parallel requests across two tabs.
- Verify two tabs with the same CDP requestId do not collide because IDs are namespaced by tab.
- Verify repeated loadingFinished notifications are deduplicated and a cache-served request adds zero network bytes.
- Verify a tab closed while requests are outstanding releases tracker state.
- Verify Clear resets persisted totals and in-memory dedupe IDs.
- Compare a known payload transfer with the reported total and document expected header/framing/cache differences.
- Test on Windows 10 and the target 8 GB laptop; measure CPU, memory, and file-write frequency with several tabs.

## API references

- Microsoft Learn: CoreWebView2.GetDevToolsProtocolEventReceiver: https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2.getdevtoolsprotocoleventreceiver
- Microsoft Learn: CoreWebView2DevToolsProtocolEventReceiver: https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2devtoolsprotocoleventreceiver
- Chrome DevTools Protocol Network domain: https://chromedevtools.github.io/devtools-protocol/tot/Network/
