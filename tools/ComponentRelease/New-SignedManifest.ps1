[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$DraftPath,
    [Parameter(Mandatory = $true)][string]$PackageRoot,
    [Parameter(Mandatory = $true)][string]$OutputDirectory,
    [Parameter(Mandatory = $true)][string]$Repository,
    [Parameter(Mandatory = $true)][string]$ReleaseTag
)

$ErrorActionPreference = 'Stop'
$privatePem = $env:KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM
if ([string]::IsNullOrWhiteSpace($privatePem)) {
    throw 'KOMOO_COMPONENT_SIGNING_PRIVATE_KEY_PEM is not configured. No unsigned manifest was produced.'
}
if ($Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$' -or $ReleaseTag -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,127}$') {
    throw 'Repository or release tag is invalid.'
}

$root = [System.IO.Path]::GetFullPath($PackageRoot)
if (-not (Test-Path -LiteralPath $root -PathType Container)) { throw 'Component package root does not exist.' }
$draft = Get-Content -LiteralPath $DraftPath -Raw | ConvertFrom-Json -AsHashtable
if ($draft.schemaVersion -ne 1 -or $draft.appId -ne 'KOMOO' -or
    [string]::IsNullOrWhiteSpace($draft.minimumAppVersion) -or
    $null -eq $draft.components -or $draft.components.Count -gt 100) {
    throw 'Component manifest draft has an unsupported schema or invalid application metadata.'
}

$minimumApp = [version]::new(0, 0)
if (-not [version]::TryParse([string]$draft.minimumAppVersion, [ref]$minimumApp)) {
    throw 'Manifest minimumAppVersion is invalid.'
}
if ($null -ne $draft.maximumAppVersion) {
    $maximumApp = [version]::new(0, 0)
    if (-not [version]::TryParse([string]$draft.maximumAppVersion, [ref]$maximumApp) -or $maximumApp -lt $minimumApp) {
        throw 'Manifest maximumAppVersion is invalid or below minimumAppVersion.'
    }
}

$baseUrl = "https://github.com/$Repository/releases/download/$ReleaseTag"
$components = [System.Collections.Generic.List[object]]::new()
$seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($item in $draft.components) {
    if ([string]::IsNullOrWhiteSpace($item.id) -or
        $item.id -notmatch '^[a-z0-9][a-z0-9._-]{0,63}$' -or
        -not $seen.Add([string]$item.id) -or
        [string]::IsNullOrWhiteSpace($item.version) -or
        [string]::IsNullOrWhiteSpace($item.minimumAppVersion) -or
        [string]::IsNullOrWhiteSpace($item.packageFile)) {
        throw 'A component entry has a missing/invalid ID, version, package path, or duplicate ID.'
    }

    $componentVersion = [version]::new(0, 0)
    $componentMinimum = [version]::new(0, 0)
    if (-not [version]::TryParse([string]$item.version, [ref]$componentVersion) -or
        -not [version]::TryParse([string]$item.minimumAppVersion, [ref]$componentMinimum)) {
        throw "Component '$($item.id)' has invalid version metadata."
    }
    if ($null -ne $item.maximumAppVersion) {
        $componentMaximum = [version]::new(0, 0)
        if (-not [version]::TryParse([string]$item.maximumAppVersion, [ref]$componentMaximum) -or $componentMaximum -lt $componentMinimum) {
            throw "Component '$($item.id)' has an invalid compatibility range."
        }
    }
    if ($null -ne $item.releaseNotes) {
        $notes = [string]$item.releaseNotes
        if ($notes.Length -gt 4000) { throw "Component '$($item.id)' release notes exceed 4000 characters." }
    }

    $relative = [string]$item.packageFile
    if ([System.IO.Path]::IsPathRooted($relative) -or
        [System.IO.Path]::GetFileName($relative) -ne $relative -or
        $relative -notmatch '^[A-Za-z0-9._-]+\.zip$') {
        throw "Unsafe component package filename for '$($item.id)'."
    }
    $packagePath = [System.IO.Path]::GetFullPath((Join-Path $root $relative))
    $rootPrefix = $root.TrimEnd([System.IO.Path]::DirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar
    if (-not ($packagePath.StartsWith($rootPrefix, [System.StringComparison]::OrdinalIgnoreCase)) -or
        -not (Test-Path -LiteralPath $packagePath -PathType Leaf)) {
        throw "Component package for '$($item.id)' is missing or outside the package root."
    }
    $file = Get-Item -LiteralPath $packagePath
    if ($file.Length -le 0 -or $file.Length -gt 128MB) {
        throw "Component package '$relative' is outside the allowed size limit."
    }
    $hash = (Get-FileHash -LiteralPath $packagePath -Algorithm SHA256).Hash.ToLowerInvariant()
    $components.Add([ordered]@{
        id = [string]$item.id
        version = [string]$item.version
        minimumAppVersion = [string]$item.minimumAppVersion
        maximumAppVersion = $item.maximumAppVersion
        releaseNotes = $item.releaseNotes
        packageUrl = "$baseUrl/$relative"
        packageSize = [long]$file.Length
        sha256 = $hash
    })
}

$manifest = [ordered]@{
    schemaVersion = 1
    appId = 'KOMOO'
    minimumAppVersion = [string]$draft.minimumAppVersion
    maximumAppVersion = $draft.maximumAppVersion
    components = @($components.ToArray())
}
$json = ConvertTo-Json -InputObject $manifest -Depth 10
$bytes = [System.Text.UTF8Encoding]::new($false).GetBytes($json)
[System.IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null

$ecdsa = [System.Security.Cryptography.ECDsa]::Create()
try {
    $ecdsa.ImportFromPem($privatePem)
    $signature = $ecdsa.SignData($bytes, [System.Security.Cryptography.HashAlgorithmName]::SHA256)
    [System.IO.File]::WriteAllBytes((Join-Path $OutputDirectory 'manifest.json'), $bytes)
    [System.IO.File]::WriteAllText((Join-Path $OutputDirectory 'manifest.sig'), [Convert]::ToBase64String($signature), [System.Text.UTF8Encoding]::new($false))
}
finally { $ecdsa.Dispose() }

Write-Host "Signed manifest created for $($components.Count) component(s). Private key material was not written to disk."
 -or $ReleaseTag -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,127}) {
    throw 'Repository or release tag is invalid.'
}

$root = [System.IO.Path]::GetFullPath($PackageRoot)
if (-not (Test-Path -LiteralPath $root -PathType Container)) { throw 'Component package root does not exist.' }
$draft = Get-Content -LiteralPath $DraftPath -Raw | ConvertFrom-Json -AsHashtable
if ($draft.schemaVersion -ne 1 -or $draft.appId -ne 'KOMOO' -or
    [string]::IsNullOrWhiteSpace($draft.minimumAppVersion) -or
    $null -eq $draft.components -or $draft.components.Count -gt 100) {
    throw 'Component manifest draft has an unsupported schema or invalid application metadata.'
}

$minimumApp = [version]::new(0, 0)
if (-not [version]::TryParse([string]$draft.minimumAppVersion, [ref]$minimumApp)) {
    throw 'Manifest minimumAppVersion is invalid.'
}
if ($null -ne $draft.maximumAppVersion) {
    $maximumApp = [version]::new(0, 0)
    if (-not [version]::TryParse([string]$draft.maximumAppVersion, [ref]$maximumApp) -or $maximumApp -lt $minimumApp) {
        throw 'Manifest maximumAppVersion is invalid or below minimumAppVersion.'
    }
}

$baseUrl = "https://github.com/$Repository/releases/download/$ReleaseTag"
$components = [System.Collections.Generic.List[object]]::new()
$seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($item in $draft.components) {
    if ([string]::IsNullOrWhiteSpace($item.id) -or
        $item.id -notmatch '^[a-z0-9][a-z0-9._-]{0,63}$' -or
        -not $seen.Add([string]$item.id) -or
        [string]::IsNullOrWhiteSpace($item.version) -or
        [string]::IsNullOrWhiteSpace($item.minimumAppVersion) -or
        [string]::IsNullOrWhiteSpace($item.packageFile)) {
        throw 'A component entry has a missing/invalid ID, version, package path, or duplicate ID.'
    }

    $componentVersion = [version]::new(0, 0)
    $componentMinimum = [version]::new(0, 0)
    if (-not [version]::TryParse([string]$item.version, [ref]$componentVersion) -or
        -not [version]::TryParse([string]$item.minimumAppVersion, [ref]$componentMinimum)) {
        throw "Component '$($item.id)' has invalid version metadata."
    }
    if ($null -ne $item.maximumAppVersion) {
        $componentMaximum = [version]::new(0, 0)
        if (-not [version]::TryParse([string]$item.maximumAppVersion, [ref]$componentMaximum) -or $componentMaximum -lt $componentMinimum) {
            throw "Component '$($item.id)' has an invalid compatibility range."
        }
    }
    if ($null -ne $item.releaseNotes) {
        $notes = [string]$item.releaseNotes
        if ($notes.Length -gt 4000) { throw "Component '$($item.id)' release notes exceed 4000 characters." }
    }

    $relative = [string]$item.packageFile
    if ([System.IO.Path]::IsPathRooted($relative) -or
        [System.IO.Path]::GetFileName($relative) -ne $relative -or
        $relative -notmatch '^[A-Za-z0-9._-]+\.zip$') {
        throw "Unsafe component package filename for '$($item.id)'."
    }
    $packagePath = [System.IO.Path]::GetFullPath((Join-Path $root $relative))
    $rootPrefix = $root.TrimEnd([System.IO.Path]::DirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar
    if (-not ($packagePath.StartsWith($rootPrefix, [System.StringComparison]::OrdinalIgnoreCase)) -or
        -not (Test-Path -LiteralPath $packagePath -PathType Leaf)) {
        throw "Component package for '$($item.id)' is missing or outside the package root."
    }
    $file = Get-Item -LiteralPath $packagePath
    if ($file.Length -le 0 -or $file.Length -gt 128MB) {
        throw "Component package '$relative' is outside the allowed size limit."
    }
    $hash = (Get-FileHash -LiteralPath $packagePath -Algorithm SHA256).Hash.ToLowerInvariant()
    $components.Add([ordered]@{
        id = [string]$item.id
        version = [string]$item.version
        minimumAppVersion = [string]$item.minimumAppVersion
        maximumAppVersion = $item.maximumAppVersion
        releaseNotes = $item.releaseNotes
        packageUrl = "$baseUrl/$relative"
        packageSize = [long]$file.Length
        sha256 = $hash
    })
}

$manifest = [ordered]@{
    schemaVersion = 1
    appId = 'KOMOO'
    minimumAppVersion = [string]$draft.minimumAppVersion
    maximumAppVersion = $draft.maximumAppVersion
    components = @($components.ToArray())
}
$json = ConvertTo-Json -InputObject $manifest -Depth 10
$bytes = [System.Text.UTF8Encoding]::new($false).GetBytes($json)
[System.IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null

$ecdsa = [System.Security.Cryptography.ECDsa]::Create()
try {
    $ecdsa.ImportFromPem($privatePem)
    $signature = $ecdsa.SignData($bytes, [System.Security.Cryptography.HashAlgorithmName]::SHA256)
    [System.IO.File]::WriteAllBytes((Join-Path $OutputDirectory 'manifest.json'), $bytes)
    [System.IO.File]::WriteAllText((Join-Path $OutputDirectory 'manifest.sig'), [Convert]::ToBase64String($signature), [System.Text.UTF8Encoding]::new($false))
}
finally { $ecdsa.Dispose() }

Write-Host "Signed manifest created for $($components.Count) component(s). Private key material was not written to disk."
) {
    throw 'Repository or release tag is invalid.'
}

$root = [System.IO.Path]::GetFullPath($PackageRoot)
if (-not (Test-Path -LiteralPath $root -PathType Container)) { throw 'Component package root does not exist.' }
$draft = Get-Content -LiteralPath $DraftPath -Raw | ConvertFrom-Json -AsHashtable
if ($draft.schemaVersion -ne 1 -or $draft.appId -ne 'KOMOO' -or
    [string]::IsNullOrWhiteSpace($draft.minimumAppVersion) -or
    $null -eq $draft.components -or $draft.components.Count -gt 100) {
    throw 'Component manifest draft has an unsupported schema or invalid application metadata.'
}

$minimumApp = [version]::new(0, 0)
if (-not [version]::TryParse([string]$draft.minimumAppVersion, [ref]$minimumApp)) {
    throw 'Manifest minimumAppVersion is invalid.'
}
if ($null -ne $draft.maximumAppVersion) {
    $maximumApp = [version]::new(0, 0)
    if (-not [version]::TryParse([string]$draft.maximumAppVersion, [ref]$maximumApp) -or $maximumApp -lt $minimumApp) {
        throw 'Manifest maximumAppVersion is invalid or below minimumAppVersion.'
    }
}

$baseUrl = "https://github.com/$Repository/releases/download/$ReleaseTag"
$components = [System.Collections.Generic.List[object]]::new()
$seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($item in $draft.components) {
    if ([string]::IsNullOrWhiteSpace($item.id) -or
        $item.id -notmatch '^[a-z0-9][a-z0-9._-]{0,63}$' -or
        -not $seen.Add([string]$item.id) -or
        [string]::IsNullOrWhiteSpace($item.version) -or
        [string]::IsNullOrWhiteSpace($item.minimumAppVersion) -or
        [string]::IsNullOrWhiteSpace($item.packageFile)) {
        throw 'A component entry has a missing/invalid ID, version, package path, or duplicate ID.'
    }

    $componentVersion = [version]::new(0, 0)
    $componentMinimum = [version]::new(0, 0)
    if (-not [version]::TryParse([string]$item.version, [ref]$componentVersion) -or
        -not [version]::TryParse([string]$item.minimumAppVersion, [ref]$componentMinimum)) {
        throw "Component '$($item.id)' has invalid version metadata."
    }
    if ($null -ne $item.maximumAppVersion) {
        $componentMaximum = [version]::new(0, 0)
        if (-not [version]::TryParse([string]$item.maximumAppVersion, [ref]$componentMaximum) -or $componentMaximum -lt $componentMinimum) {
            throw "Component '$($item.id)' has an invalid compatibility range."
        }
    }
    if ($null -ne $item.releaseNotes) {
        $notes = [string]$item.releaseNotes
        if ($notes.Length -gt 4000) { throw "Component '$($item.id)' release notes exceed 4000 characters." }
    }

    $relative = [string]$item.packageFile
    if ([System.IO.Path]::IsPathRooted($relative) -or
        [System.IO.Path]::GetFileName($relative) -ne $relative -or
        $relative -notmatch '^[A-Za-z0-9._-]+\.zip$') {
        throw "Unsafe component package filename for '$($item.id)'."
    }
    $packagePath = [System.IO.Path]::GetFullPath((Join-Path $root $relative))
    $rootPrefix = $root.TrimEnd([System.IO.Path]::DirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar
    if (-not ($packagePath.StartsWith($rootPrefix, [System.StringComparison]::OrdinalIgnoreCase)) -or
        -not (Test-Path -LiteralPath $packagePath -PathType Leaf)) {
        throw "Component package for '$($item.id)' is missing or outside the package root."
    }
    $file = Get-Item -LiteralPath $packagePath
    if ($file.Length -le 0 -or $file.Length -gt 128MB) {
        throw "Component package '$relative' is outside the allowed size limit."
    }
    $hash = (Get-FileHash -LiteralPath $packagePath -Algorithm SHA256).Hash.ToLowerInvariant()
    $components.Add([ordered]@{
        id = [string]$item.id
        version = [string]$item.version
        minimumAppVersion = [string]$item.minimumAppVersion
        maximumAppVersion = $item.maximumAppVersion
        releaseNotes = $item.releaseNotes
        packageUrl = "$baseUrl/$relative"
        packageSize = [long]$file.Length
        sha256 = $hash
    })
}

$manifest = [ordered]@{
    schemaVersion = 1
    appId = 'KOMOO'
    minimumAppVersion = [string]$draft.minimumAppVersion
    maximumAppVersion = $draft.maximumAppVersion
    components = @($components.ToArray())
}
$json = ConvertTo-Json -InputObject $manifest -Depth 10
$bytes = [System.Text.UTF8Encoding]::new($false).GetBytes($json)
[System.IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null

$ecdsa = [System.Security.Cryptography.ECDsa]::Create()
try {
    $ecdsa.ImportFromPem($privatePem)
    $signature = $ecdsa.SignData($bytes, [System.Security.Cryptography.HashAlgorithmName]::SHA256)
    [System.IO.File]::WriteAllBytes((Join-Path $OutputDirectory 'manifest.json'), $bytes)
    [System.IO.File]::WriteAllText((Join-Path $OutputDirectory 'manifest.sig'), [Convert]::ToBase64String($signature), [System.Text.UTF8Encoding]::new($false))
}
finally { $ecdsa.Dispose() }

Write-Host "Signed manifest created for $($components.Count) component(s). Private key material was not written to disk."
