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
    if (-not ($source.StartsWith($sourcePrefix, [System.StringComparison]::OrdinalIgnoreCase)) -or -not (Test-Path -LiteralPath $source -PathType Container)) {
        throw "Missing or unsafe source folder for component '$id'."
    }
    $sourceItems = @(Get-ChildItem -LiteralPath $source -Force -Recurse)
    if ($sourceItems.Count -eq 0) { throw "Component source folder '$id' is empty." }
    foreach ($entry in $sourceItems) {
        if (($entry.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Reparse point is not allowed in component source '$id'." }
    }
    $destination = Join-Path $PackageRoot $packageName
    if (Test-Path -LiteralPath $destination) { Remove-Item -LiteralPath $destination -Force }
    Compress-Archive -Path (Join-Path $source '*') -DestinationPath $destination -CompressionLevel Optimal
    $size = (Get-Item -LiteralPath $destination).Length
    if ($size -le 0 -or $size -gt 128MB) { throw "Generated package '$packageName' is outside the 128 MiB limit." }
}
Write-Host "Created $($draft.components.Count) versioned component package(s)."