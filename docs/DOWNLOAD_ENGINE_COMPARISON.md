# Download engine comparison — 2026-12-30

## Decision context

Claude's PR #12 currently uses the official aria2 1.37.0 Windows x64 executable as a separate process. Its tests pass, and the engine uses aria2's adjacent .aria2 control file to resume a partially downloaded file. Before the downloader is wired into KOMOO's UI or packaged, compare that baseline with the more actively maintained aria2-next fork.

## Comparison

| | Official aria2 1.37.0 | aria2-next 3.1.5 |
|---|---|---|
| License | GPL-2.0-or-later | GPL-2.0-or-later |
| Latest release evidence | 1.37.0, Nov 2023 | 3.1.5, Dec 15 2026 |
| Windows x64 asset | Official ZIP containing aria2c.exe; ZIP ~5.5 MB in current package listings | Standalone Windows x64 executable; v3.0.8 was ~18.3 MB. Exact v3.1.5 binary size was not verified |
| CLI compatibility | Native aria2 CLI | Preserves most aria2 CLI/config/session/RPC surfaces; retired options may be mapped or skipped |
| Resume model | Adjacent .aria2 control files; matches PR #12's current process-per-download design | Uses persistent --state-dir / checkpoint records; README explicitly says original .aria2 control files are not imported |
| Runtime stack | Mature single executable; documented typical memory ~4 MiB for normal HTTP/FTP and ~9 MiB for BitTorrent with disk cache off (upstream project claim) | Rebuilt around libcurl, libtorrent, GPAC/FFmpeg, SQLite, Boost.Asio/Beast and JSON; likely larger deployment footprint |
| Strengths | Small distribution, straightforward CLI, already exercised by PR #12 tests, easy process-per-download integration | Active maintenance, modern HTTP range/resume fixes, persistent task state, JSON-RPC, HLS/DASH and more current dependencies |
| Limitations | Upstream release is old; fewer recent bug fixes | Not a drop-in replacement for the .aria2 resume-file behavior; requires a state-dir/session/RPC design change and fresh integration tests |
| Integration effort | Low; current PR #12 already works and passes CI | Medium/high; rework pause/resume and persistence, verify option compatibility and task lifecycle |
| Recommendation | **Keep as the first lightweight MVP engine**, subject to pause/kill race fixes and GPL packaging compliance | **Benchmark as a future alternative**, not a drop-in swap. Only switch if its newer protocol/resume benefits justify the larger binary and new state architecture |

## Acceptance test before release

- Verify the exact official aria2 binary and SHA-256 used in packaging; include GPL-2.0-or-later license and upstream source link.
- Confirm graceful pause, abrupt process termination, restart, and resumed byte ranges; no data loss or silent overwrite.
- Verify multi-connection behavior on servers that support and do not support HTTP Range.
- Measure package size, idle/peak RAM, CPU, and disk I/O on Windows 10 and the target 8 GB laptop.
- Test invalid URL, HTTP 404, disk full, filename collision, missing destination drive, and cancellation races.
- If testing aria2-next, create a separate adapter prototype using --state-dir / checkpoint persistence; do not assume its state is compatible with .aria2 control files.

## Sources

- aria2 official project and memory/feature notes: https://aria2.github.io/
- aria2 official Windows x64 release/package metadata: https://github.com/aria2/aria2/releases/tag/release-1.37.0
- aria2 manual exit statuses/options: https://aria2.github.io/manual/en/html/aria2c.html
- aria2-next repository/architecture/compatibility/state model: https://github.com/AnInsomniacy/aria2-next
- aria2-next v3.1.5 release notes and Windows assets: https://github.com/AnInsomniacy/aria2-next/releases/tag/v3.1.5


## GPL source delivery refinement — PR #32

The Windows packaging workflows now download the official upstream `aria2-1.37.0.tar.gz` source release, verify SHA-256 `8e7021c6d5e8f8240c9cc19482e0c8589540836747744724d86bf8af5a21f0e8`, and include it as `tools/aria2-1.37.0-source.tar.gz` beside the executable and GPL notice. The real-app test verifies that the source archive is present and hash-correct. This improves source availability for the separately invoked GPL executable; it does not replace a final review of all transitive library/build-script obligations before public release.
