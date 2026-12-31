param(
    [Parameter(Mandatory = $true)]
    [string]$Destination
)

$ErrorActionPreference = 'Stop'
$upstream = 'https://github.com/berkaygediz/uKick.git'
$commit = '1f8549494986ee0d1f548dda85ad6c0e45c004cb'
$workRoot = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { $env:TEMP }
if (-not $workRoot) { $workRoot = [System.IO.Path]::GetTempPath() }
$checkout = Join-Path $workRoot "komoo-ukick-$commit"

if (Test-Path -LiteralPath $checkout) {
    Remove-Item -LiteralPath $checkout -Recurse -Force
}
New-Item -ItemType Directory -Path $checkout -Force | Out-Null

& git -C $checkout init
if ($LASTEXITCODE -ne 0) { throw 'Could not initialize the pinned uKick source checkout.' }
& git -C $checkout remote add origin $upstream
if ($LASTEXITCODE -ne 0) { throw 'Could not configure the uKick upstream remote.' }
& git -C $checkout fetch --depth 1 origin $commit
if ($LASTEXITCODE -ne 0) { throw 'Could not fetch the pinned uKick source commit.' }
& git -C $checkout checkout --detach FETCH_HEAD
if ($LASTEXITCODE -ne 0) { throw 'Could not check out the pinned uKick source commit.' }
$actualCommit = (& git -C $checkout rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $actualCommit -ne $commit) {
    throw "uKick source pin mismatch. Expected $commit; received $actualCommit."
}

$source = Join-Path $checkout 'chromium'
if (-not (Test-Path -LiteralPath (Join-Path $source 'manifest.json'))) {
    throw 'Pinned uKick Chromium extension source is missing its manifest.'
}

$destinationPath = [System.IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $destinationPath) {
    Remove-Item -LiteralPath $destinationPath -Recurse -Force
}
New-Item -ItemType Directory -Path $destinationPath -Force | Out-Null
Copy-Item -Path (Join-Path $source '*') -Destination $destinationPath -Recurse -Force

Copy-Item -LiteralPath (Join-Path $checkout 'LICENSE') -Destination (Join-Path $destinationPath 'UPSTREAM-LICENSE.txt') -Force
Copy-Item -LiteralPath (Join-Path $checkout 'README.md') -Destination (Join-Path $destinationPath 'UPSTREAM-README.md') -Force
Copy-Item -LiteralPath (Join-Path $source 'manifest.json') -Destination (Join-Path $destinationPath 'UPSTREAM-manifest.json') -Force

$manifestPath = Join-Path $destinationPath 'manifest.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json -AsHashtable
foreach ($key in @('background', 'action', 'options_page', 'optional_permissions', 'optional_host_permissions')) {
    $manifest.Remove($key)
}

$kickMatches = @('https://kick.com/*', 'https://*.kick.com/*')
$manifest['name'] = 'KOMOO Kick Tools'
$manifest['short_name'] = 'KOMOO Kick Tools'
$manifest['description'] = 'In-page Kick chat and player enhancements, based on the Apache-2.0-licensed uKick project.'
$manifest['version'] = '4.0.0.0'
# Stable public key pins the unpacked extension ID across installs and updates.
$manifest['key'] = 'MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAxw2A2PbZhvHO70jr+Vk2OIq64Td66NFG+nvaIs9icvOukLjCJ3H6X/bzbJyB8Ezz5TwMxE++7m9a+gYoWnq1XsjmzN/XYxbPtM2igno4yrvXkpZ/pqVwb6joAPR/poxeIOh+/3mtA/C7Byx3JQQjZ3I8UgmZpfRMeJ2G0wLPCESyjHEeyXIaTBBhpiT+0gqB3D4hUU+gaEnUW04/9LUIpMe/LXmKChmc5dPkLBp9pHW8DWXt541ASw+7dLzBcoVbg3m17q0NmYHwfjXQZ+NJfQOEY42kxv21MK967JJe1kGavPo6uu+PmODQ6K56UBQnTfy8LhvBGhxT6PmgD8QhsQIDAQAB'
$manifest['homepage_url'] = 'https://github.com/berkaygediz/uKick'
$manifest['permissions'] = @('storage')
$manifest['host_permissions'] = $kickMatches
$manifest['content_scripts'][0]['matches'] = $kickMatches
$manifest['web_accessible_resources'][0]['matches'] = $kickMatches
$json = $manifest | ConvertTo-Json -Depth 100
[System.IO.File]::WriteAllText($manifestPath, $json, [System.Text.UTF8Encoding]::new($false))

$mainPath = Join-Path $destinationPath 'modules/main.js'
$main = Get-Content -LiteralPath $mainPath -Raw
$newline = [char]10
$required = @(
    'import { initPlatformRedirect } from "./features/platform.js";',
    'import { initAutoQualityControl } from "./features/quality.js";',
    'initAutoQualityControl();',
    'if (await initPlatformRedirect()) return;',
    '}, 50),'
)
foreach ($fragment in $required) {
    if (-not $main.Contains($fragment)) {
        throw "Pinned uKick main.js changed unexpectedly; expected modification anchor: $fragment"
    }
}
$main = [regex]::Replace($main, '(?m)^import \{ initPlatformRedirect \} from "\./features/platform\.js";\r?\n', '')
$main = [regex]::Replace($main, '(?m)^import \{ initAutoQualityControl \} from "\./features/quality\.js";\r?\n', '')
$main = [regex]::Replace($main, '(?m)^initAutoQualityControl\(\);\r?\n', '')
$main = [regex]::Replace($main, '(?m)^\s*if \(await initPlatformRedirect\(\)\) return;\r?\n', '')
$main = $main.Replace('}, 50),', '}, 100),')
if ($main.Contains('initPlatformRedirect') -or $main.Contains('initAutoQualityControl')) {
    throw 'KOMOO-owned Kick playback features must not conflict with uKick auto-quality or TV redirection.'
}
$main = "// KOMOO modifications: disable TV redirection and uKick auto-quality (KOMOO owns per-channel quality memory); use a 100ms DOM debounce to reduce repeated work." + $newline + $main
[System.IO.File]::WriteAllText($mainPath, $main, [System.Text.UTF8Encoding]::new($false))

foreach ($file in @('background.js', 'options.html', 'options.js', 'popup.html', 'popup.js')) {
    $path = Join-Path $destinationPath $file
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
}
$integrations = Join-Path $destinationPath 'modules/integrations'
if (Test-Path -LiteralPath $integrations) {
    Remove-Item -LiteralPath $integrations -Recurse -Force
}

$notice = @"
KOMOO KICK TOOLS — THIRD-PARTY NOTICE

This component is derived from uKick 4.0.0.0 by berkaygediz.
Upstream repository: https://github.com/berkaygediz/uKick
Pinned source commit: $commit
License: Apache License 2.0. The complete upstream license is included as UPSTREAM-LICENSE.txt.
The upstream README is preserved as UPSTREAM-README.md.

KOMOO modifications:
- Rebranded the extension as KOMOO Kick Tools.
- Added a fixed public manifest key so the unpacked extension keeps a stable Chromium ID across installs and updates.
- Restricted host access and content injection to HTTPS Kick domains.
- Removed the background service worker, popup/options pages, optional native-messaging permission, alarms permission, and broad optional host permissions. This omits the Meshranium/native-messaging and remote-list subscription integrations.
- Removed the uKick TV redirection and auto-quality controller. KOMOO's own Kick playback-memory feature owns per-channel quality selection.
- Increased the main DOM observer debounce from 50ms to 100ms to reduce repeated work on busy pages.
- Kept the in-page chat filtering/block controls, chat layout, danmaku, active-user display, volume, theme, and screenshot features.
"@
Set-Content -LiteralPath (Join-Path $destinationPath 'KOMOO-MODIFICATIONS.txt') -Value $notice -Encoding utf8

$finalManifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json -AsHashtable
if ($finalManifest.background -or $finalManifest.action -or $finalManifest.options_page -or
    $finalManifest.optional_permissions -or $finalManifest.optional_host_permissions) {
    throw 'KOMOO Kick Tools package still contains a removed background, popup, options, or optional permission surface.'
}
$expectedKickHosts = @('https://kick.com/*', 'https://*.kick.com/*')
if ($finalManifest.host_permissions.Count -ne 2 -or
    $finalManifest.host_permissions -notcontains $expectedKickHosts[0] -or
    $finalManifest.host_permissions -notcontains $expectedKickHosts[1] -or
    $finalManifest.content_scripts[0].matches.Count -ne 2 -or
    $finalManifest.web_accessible_resources[0].matches.Count -ne 2) {
    throw 'KOMOO Kick Tools host permissions, content matches, or web-accessible resources are not HTTPS Kick-only.'
}
if ($finalManifest.name -ne 'KOMOO Kick Tools' -or
    $finalManifest.key -ne 'MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAxw2A2PbZhvHO70jr+Vk2OIq64Td66NFG+nvaIs9icvOukLjCJ3H6X/bzbJyB8Ezz5TwMxE++7m9a+gYoWnq1XsjmzN/XYxbPtM2igno4yrvXkpZ/pqVwb6joAPR/poxeIOh+/3mtA/C7Byx3JQQjZ3I8UgmZpfRMeJ2G0wLPCESyjHEeyXIaTBBhpiT+0gqB3D4hUU+gaEnUW04/9LUIpMe/LXmKChmc5dPkLBp9pHW8DWXt541ASw+7dLzBcoVbg3m17q0NmYHwfjXQZ+NJfQOEY42kxv21MK967JJe1kGavPo6uu+PmODQ6K56UBQnTfy8LhvBGhxT6PmgD8QhsQIDAQAB' -or
    $finalManifest.permissions.Count -ne 1 -or
    $finalManifest.permissions[0] -ne 'storage' -or
    -not (Test-Path -LiteralPath (Join-Path $destinationPath 'UPSTREAM-LICENSE.txt')) -or
    -not (Test-Path -LiteralPath (Join-Path $destinationPath 'content.js')) -or
    -not (Test-Path -LiteralPath (Join-Path $destinationPath 'modules/main.js'))) {
    throw 'KOMOO Kick Tools package validation failed.'
}

$requiredFeatures = @(
    'modules/features/chat.js',
    'modules/features/chatlayout.js',
    'modules/features/danmaku.js',
    'modules/features/activeusers.js',
    'modules/features/volume.js'
)
foreach ($feature in $requiredFeatures) {
    if (-not (Test-Path -LiteralPath (Join-Path $destinationPath $feature))) {
        throw "KOMOO Kick Tools package is missing required in-page feature module: $feature"
    }
}
$packageBytes = (Get-ChildItem -LiteralPath $destinationPath -File -Recurse | Measure-Object -Property Length -Sum).Sum
Write-Host "KOMOO Kick Tools package size: $packageBytes bytes"
Write-Host "PASS pinned uKick source packaged and sanitized: $actualCommit"
Write-Host "PASS background/native messaging/remote optional permissions removed; HTTPS Kick-only scope retained"
