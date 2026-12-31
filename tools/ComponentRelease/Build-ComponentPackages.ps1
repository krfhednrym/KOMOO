[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$DraftPath,
    [Parameter(Mandatory = $true)][string]$SourceRoot,
    [Parameter(Mandatory = $true)][string]$PackageRoot
)

$ErrorActionPreference = 'Stop'
$sourceRootFull = [System.IO.Path]::GetFullPath($SourceRoot)
if (-not (Test-Path -LiteralPath $sourceRootFull -PathType Container)) { throw 'Component source root does not exist.' }

$draft = Get-Content -LiteralPath $DraftPath -Raw | ConvertFrom-Json -AsHashtable
if ($draft.schemaVersion -ne 1 -or $draft.appId -ne 'KOMOO' -or $null -eq $draft.components -or $draft.components.Count -eq 0 -or $draft.components.Count -gt 100) {
    throw 'Component manifest draft has an invalid schema or component count.'
}

[System.IO.Directory]::CreateDirectory($PackageRoot) | Out-Null
$seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)

foreach ($component in $draft.components) {
    $id = [string]$component.id
    $version = [string]$component.version
    $packageName = [string]$component.packageFile

    if ($id -notmatch '^[a-z0-9][a-z0-9._-]{0,63}$' -or -not $seen.Add($id)) { throw 'Component ID is invalid or duplicated.' }
    $parsedVersion = [version]::new(0, 0)
    if (-not [version]::TryParse($version, [ref]$parsedVersion)) { throw "Invalid component version for '$id'." }
    $expectedName = "$id-$version.zip"
    if ($packageName -ne $expectedName) { throw "Component '$id' package must be named '$expectedName'." }

    $source = [System.IO.Path]::GetFullPath((Join-Path $sourceRootFull $id))
    $sourcePrefix = $sourceRootFull.TrimEnd([System.IO.Path]::DirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar
    if (-not $source.StartsWith($sourcePrefix, [System.StringComparison]::OrdinalIgnoreCase) -or -not (Test-Path -LiteralPath $source -PathType Container)) {
        throw "Missing or unsafe source folder for component '$id'."
    }
    $sourceItems = @(Get-ChildItem -LiteralPath $source -Force -Recurse)
    foreach ($entry in $sourceItems) {
        if (($entry.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Reparse point is not allowed in component source '$id'." }
    }

    $destination = Join-Path $PackageRoot $packageName
    if (Test-Path -LiteralPath $destination) { Remove-Item -LiteralPath $destination -Force }

    if ($null -ne $component.sourceUrl) {
        $uri = [Uri]([string]$component.sourceUrl)
        $escapedVersion = [regex]::Escape($version)
        $pathPattern = "^/uBlockOrigin/uBOL-home/releases/download/$escapedVersion/uBOLite_$escapedVersion\.chromium\.zip$"
        $approvedUrl = ($uri.Scheme -eq 'https') -and ($uri.Host -eq 'github.com') -and ($uri.AbsolutePath -match $pathPattern)
        if (-not $approvedUrl) { throw "Remote source URL is not an approved, version-pinned uBOL Chromium release for '$id'." }

        $expectedHash = [string]$component.sourceSha256
        $expectedSize = [long]$component.sourceSize
        if ($expectedHash -notmatch '^[a-fA-F0-9]{64}$' -or $expectedSize -le 0 -or $expectedSize -gt 128MB) {
            throw "Remote source hash or size is invalid for '$id'."
        }

        $tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("komoo-component-" + [guid]::NewGuid().ToString('N'))
        $downloadPath = Join-Path $tempRoot 'upstream.zip'
        $payloadRoot = Join-Path $tempRoot 'payload'
        try {
            New-Item -ItemType Directory -Path $payloadRoot -Force | Out-Null
            Invoke-WebRequest -Uri $uri -OutFile $downloadPath -MaximumRedirection 5 -TimeoutSec 180

            $downloaded = Get-Item -LiteralPath $downloadPath
            if ($downloaded.Length -ne $expectedSize) { throw "Upstream package byte size mismatch for '$id'." }
            $actualHash = (Get-FileHash -LiteralPath $downloadPath -Algorithm SHA256).Hash
            if (-not [string]::Equals($actualHash, $expectedHash, [System.StringComparison]::OrdinalIgnoreCase)) {
                throw "Upstream package SHA-256 mismatch for '$id'."
            }

            Add-Type -AssemblyName System.IO.Compression
            Add-Type -AssemblyName System.IO.Compression.FileSystem
            $archive = [System.IO.Compression.ZipFile]::OpenRead($downloadPath)
            try {
                if ($archive.Entries.Count -eq 0 -or $archive.Entries.Count -gt 20000) { throw "Upstream archive entry count is invalid for '$id'." }
                $expandedBytes = [long]0
                foreach ($entry in $archive.Entries) {
                    $entryName = $entry.FullName.Replace('\', '/')
                    if ($entryName.StartsWith('/') -or $entryName -match '(^|/)\.\.?(/|$)' -or $entryName -match '^[A-Za-z]:') {
                        throw "Unsafe path in upstream archive for '$id'."
                    }
                    $unixType = ($entry.ExternalAttributes -shr 16) -band 0xF000
                    if ($unixType -eq 0xA000) { throw "Symlink entry is not allowed in upstream archive for '$id'." }
                    $expandedBytes += [long]$entry.Length
                    if ($expandedBytes -gt 512MB) { throw "Upstream archive expands beyond the allowed size for '$id'." }
                }
            }
            finally { $archive.Dispose() }

            [System.IO.Compression.ZipFile]::ExtractToDirectory($downloadPath, $payloadRoot)
            $manifestPath = Join-Path $payloadRoot 'manifest.json'
            if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) { throw "Upstream extension manifest is missing for '$id'." }
            $extensionManifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json -AsHashtable
            $extensionVersionMatches = [string]$extensionManifest.version -eq $version
            $extensionNameMatches = [string]$extensionManifest.name -in @([string]$component.extensionName, '__MSG_extName__')
            if (-not $extensionVersionMatches -or -not $extensionNameMatches) {
                throw "Upstream extension identity/version does not match the pinned component draft for '$id'."
            }

            if ($id -eq 'adblock') {
                # The upstream unpacked source has no Chrome Web Store signing key.
                # Pin a public manifest key so WebView2 derives the same extension ID
                # regardless of the version-directory path used for the component.
                $extensionManifest['key'] = 'MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAqg8iVhYwkwcEbz5nak2/005ZZEgC4+jCIW8YxLVV83hQyKmAMHg6J9lz2p7TVq+PoqIkwzhGxsnSpr+RSB3+TJKRFXsnAX1FXJA328tZ/nkO+GHXSx0h5zGyTGAtbAXgZummOil4GF19q4zhpxcRRIiJ5HgCmDQ0A2cJrSCHTEsH+zxe3KNaOBSfk476A82lGjchO9dQn4DmiKJ167Ie4vi6LdAfsiQ3vQ4yJgdrZ0Gc3D9X86uZ6WKIlpwXVuiGQlkbssWJOaYqxgnSW9qtlTY6XsbMLMooyB2/DXcuV375E9F6a/0l3W3/Aw0czaqoFM03a6ZY2YJE2/xK3PPJjwIDAQAB'
                [System.IO.File]::WriteAllText(
                    $manifestPath,
                    ($extensionManifest | ConvertTo-Json -Depth 100),
                    [System.Text.UTF8Encoding]::new($false))
                $verifiedManifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
                if ([string]$verifiedManifest.key -ne 'MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAqg8iVhYwkwcEbz5nak2/005ZZEgC4+jCIW8YxLVV83hQyKmAMHg6J9lz2p7TVq+PoqIkwzhGxsnSpr+RSB3+TJKRFXsnAX1FXJA328tZ/nkO+GHXSx0h5zGyTGAtbAXgZummOil4GF19q4zhpxcRRIiJ5HgCmDQ0A2cJrSCHTEsH+zxe3KNaOBSfk476A82lGjchO9dQn4DmiKJ167Ie4vi6LdAfsiQ3vQ4yJgdrZ0Gc3D9X86uZ6WKIlpwXVuiGQlkbssWJOaYqxgnSW9qtlTY6XsbMLMooyB2/DXcuV375E9F6a/0l3W3/Aw0czaqoFM03a6ZY2YJE2/xK3PPJjwIDAQAB') {
                    throw 'The uBlock component stable public manifest key was not preserved.'
                }
            }

            foreach ($file in $sourceItems) {
                if (-not $file.PSIsContainer) {
                    Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $payloadRoot $file.Name) -Force
                }
            }
            $payloadItems = @(Get-ChildItem -LiteralPath $payloadRoot -Force -Recurse)
            foreach ($entry in $payloadItems) {
                if (($entry.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Reparse point is not allowed in expanded package '$id'." }
            }
            Compress-Archive -Path (Join-Path $payloadRoot '*') -DestinationPath $destination -CompressionLevel Optimal
        }
        finally {
            if (Test-Path -LiteralPath $tempRoot) { Remove-Item -LiteralPath $tempRoot -Recurse -Force }
        }
    }
    else {
        if ($sourceItems.Count -eq 0) { throw "Component source folder '$id' is empty." }
        Compress-Archive -Path (Join-Path $source '*') -DestinationPath $destination -CompressionLevel Optimal
    }

    $size = (Get-Item -LiteralPath $destination).Length
    if ($size -le 0 -or $size -gt 128MB) { throw "Generated package '$packageName' is outside the 128 MiB limit." }
}

Write-Host "Created $($draft.components.Count) versioned component package(s)."
