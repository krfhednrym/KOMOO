param(
    [Parameter(Mandatory)][string]$PublishDirectory,
    [Parameter(Mandatory)][string]$TargetPublishDirectory,
    [Parameter(Mandatory)][string]$FinalPublishDirectory
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$publishV1 = (Resolve-Path -LiteralPath $PublishDirectory).Path
$publishV2 = (Resolve-Path -LiteralPath $TargetPublishDirectory).Path
$publishV3 = (Resolve-Path -LiteralPath $FinalPublishDirectory).Path
$vpkCommand = Get-Command vpk -ErrorAction SilentlyContinue
if (-not $vpkCommand) {
    dotnet tool install --global vpk --version 1.2.161
    $toolPath = Join-Path $env:USERPROFILE '.dotnet\tools\vpk.exe'
    if (-not (Test-Path -LiteralPath $toolPath)) { throw 'vpk 1.2.161 was not installed.' }
    $vpk = $toolPath
}
else { $vpk = $vpkCommand.Source }

$root = Join-Path $env:RUNNER_TEMP 'KOMOO-Velopack-Migration-Test'
$feed = Join-Path $root 'feed'
$bootstrapFeed = Join-Path $root 'bootstrap-feed'
$v1 = Join-Path $root 'publish-v1'
$v2 = Join-Path $root 'publish-v2'
$v3 = Join-Path $root 'publish-v3'
$installRoot = Join-Path $root 'managed-install'
if ([IO.Path]::GetPathRoot($installRoot) -ne 'D:\') { throw "Expected the hosted MSI test install root to be on D:, got '$installRoot'" }
New-Item -ItemType Directory -Force -Path $root,$feed,$v1,$v2,$v3 | Out-Null

# Build two deterministic package payloads from separate CI test builds whose
# assembly versions match their Velopack package versions.
Copy-Item -Path (Join-Path $publishV1 '*') -Destination $v1 -Recurse -Force
Copy-Item -Path (Join-Path $publishV2 '*') -Destination $v2 -Recurse -Force
Copy-Item -Path (Join-Path $publishV3 '*') -Destination $v3 -Recurse -Force
Set-Content -LiteralPath (Join-Path $v1 'komoo-delta-probe.txt') -Value 'v1' -NoNewline
Set-Content -LiteralPath (Join-Path $v2 'komoo-delta-probe.txt') -Value 'v2' -NoNewline
Set-Content -LiteralPath (Join-Path $v3 'komoo-delta-probe.txt') -Value 'v3' -NoNewline

$common = @('--packId','KOMOO','--mainExe','KOMOO.exe','--runtime','win-x64','--msi','--instLocation','Either','--outputDir',$feed)
$packV1 = $common + @('--packVersion','0.1.1','--packDir',$v1)
& $vpk pack @packV1
if ($LASTEXITCODE -ne 0) { throw "vpk pack 0.1.1 failed: $LASTEXITCODE" }

# vpk names the MSI by target RID, not package version. Preserve v1 before v2 overwrites it.
$msiV1 = Join-Path $feed 'KOMOO-win.msi'
if (-not (Test-Path -LiteralPath $msiV1 -PathType Leaf)) { throw "vpk did not create the expected x64 MSI: $msiV1" }
$msi = Join-Path $root 'KOMOO-0.1.1.msi'
Copy-Item -LiteralPath $msiV1 -Destination $msi -Force

$packV2 = $common + @('--packVersion','0.1.2','--packDir',$v2)
& $vpk pack @packV2
if ($LASTEXITCODE -ne 0) { throw "vpk pack 0.1.2 failed: $LASTEXITCODE" }

# Keep a v1+v2-only feed for the initial MSI bootstrap; the later feed will
# additionally contain v3 so the already-updated v2 install sees only v3 as latest.
New-Item -ItemType Directory -Force -Path $bootstrapFeed | Out-Null
Copy-Item -Path (Join-Path $feed '*') -Destination $bootstrapFeed -Recurse -Force

# v3 is a second update after the MSI bootstrap. This is the delta that must be
# selected after the v2 full package has been downloaded and cached locally.
$packV3 = $common + @('--packVersion','0.1.3','--packDir',$v3)
& $vpk pack @packV3
if ($LASTEXITCODE -ne 0) { throw "vpk pack 0.1.3 failed: $LASTEXITCODE" }

$fullV1 = Get-Item (Join-Path $feed 'KOMOO-0.1.1-full.nupkg') -ErrorAction Stop
$fullV2 = Get-Item (Join-Path $feed 'KOMOO-0.1.2-full.nupkg') -ErrorAction Stop
$delta = Get-Item (Join-Path $feed 'KOMOO-0.1.2-delta.nupkg') -ErrorAction Stop
$fullV3 = Get-Item (Join-Path $feed 'KOMOO-0.1.3-full.nupkg') -ErrorAction Stop
$deltaV3 = Get-Item (Join-Path $feed 'KOMOO-0.1.3-delta.nupkg') -ErrorAction Stop
if ($deltaV3.Length -ge $fullV3.Length) {
    throw "Expected the second test update to produce a smaller delta. Delta=$($deltaV3.Length), full=$($fullV3.Length)"
}
if ($delta.Length -ge $fullV2.Length) {
    throw "Expected the small test change to produce a smaller delta. Delta=$($delta.Length), full=$($fullV2.Length)"
}

# Reconstruct v2 from v1 + delta, then compare exact bytes with the v2 full package.
$reconstructed = Join-Path $root 'KOMOO-0.1.2-reconstructed.nupkg'
& $vpk delta patch --base $fullV1.FullName --patch $delta.FullName --output $reconstructed
if ($LASTEXITCODE -ne 0) { throw "vpk delta patch failed: $LASTEXITCODE" }
$expectedHash = (Get-FileHash -LiteralPath $fullV2.FullName -Algorithm SHA256).Hash
$actualHash = (Get-FileHash -LiteralPath $reconstructed -Algorithm SHA256).Hash
if ($actualHash -ne $expectedHash) { throw 'Delta reconstruction does not match the exact target full package SHA-256.' }
Write-Host "PASS first delta generated and reconstructed exactly: $($delta.Length) bytes delta / $($fullV2.Length) bytes full"
$reconstructedV3 = Join-Path $root 'KOMOO-0.1.3-reconstructed.nupkg'
& $vpk delta patch --base $fullV2.FullName --patch $deltaV3.FullName --output $reconstructedV3
if ($LASTEXITCODE -ne 0) { throw "vpk v3 delta patch failed: $LASTEXITCODE" }
$expectedV3Hash = (Get-FileHash -LiteralPath $fullV3.FullName -Algorithm SHA256).Hash
$actualV3Hash = (Get-FileHash -LiteralPath $reconstructedV3 -Algorithm SHA256).Hash
if ($actualV3Hash -ne $expectedV3Hash) { throw 'v3 delta reconstruction does not match the exact target full package SHA-256.' }
Write-Host "PASS second delta generated and reconstructed exactly: $($deltaV3.Length) bytes delta / $($fullV3.Length) bytes full"

# A v1-only local feed is used to exercise the managed app's explicit downgrade path.
$rollbackFeed = Join-Path $root 'rollback-feed'
New-Item -ItemType Directory -Force -Path $rollbackFeed | Out-Null
$rollbackPack = @('--packId','KOMOO','--packVersion','0.1.1','--packDir',$v1,'--mainExe','KOMOO.exe','--runtime','win-x64','--outputDir',$rollbackFeed)
& $vpk pack @rollbackPack
if ($LASTEXITCODE -ne 0) { throw "vpk rollback feed pack failed: $LASTEXITCODE" }
if (-not (Test-Path -LiteralPath (Join-Path $rollbackFeed 'releases.win.json') -PathType Leaf)) {
    throw 'Rollback feed is missing releases.win.json.'
}

# The preceding app-test.ps1 invocation already launched the portable publish and verified
# its portable-only updater UI. Reuse the real profile created by that run.
$settingsPath = Join-Path $env:APPDATA 'KOMOO\settings.json'
if (-not (Test-Path -LiteralPath $settingsPath)) { throw "Portable app did not create its settings file: $settingsPath" }
$settingsBefore = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
$dataFolder = [string]$settingsBefore.DataFolder
if ([string]::IsNullOrWhiteSpace($dataFolder) -or -not (Test-Path -LiteralPath $dataFolder -PathType Container)) {
    throw "Portable profile data folder is missing or invalid: '$dataFolder'"
}
if ([IO.Path]::GetPathRoot([IO.Path]::GetFullPath($dataFolder)) -ne 'D:\') {
    throw "Expected the portable app to select D: for its data folder on this runner, got '$dataFolder'"
}
$marker = Join-Path $dataFolder 'migration-preservation-marker.txt'
$markerContent = "Created by portable-profile migration test at $([DateTime]::UtcNow.ToString('O'))"
Set-Content -LiteralPath $marker -Value $markerContent -NoNewline
$markerHash = (Get-FileHash -LiteralPath $marker -Algorithm SHA256).Hash
$settingsDataFolderBefore = $dataFolder

$msi = Get-Item -LiteralPath $msi -ErrorAction Stop
$msiLog = Join-Path $root 'msiexec-install.log'
$installArgs = @('/i',$msi.FullName,'/qn','/norestart',"VELOPACK_INSTALLDIR=$installRoot",'/l*v',$msiLog)
$install = Start-Process -FilePath 'msiexec.exe' -ArgumentList $installArgs -Wait -PassThru
if ($install.ExitCode -notin @(0,3010)) {
    throw "MSI installation failed with exit code $($install.ExitCode). Log: $msiLog"
}

$required = @(
    (Join-Path $installRoot 'KOMOO.exe'),
    (Join-Path $installRoot 'Update.exe'),
    (Join-Path $installRoot 'current\KOMOO.exe'),
    (Join-Path $installRoot 'current\sq.version')
)
foreach ($path in $required) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Velopack MSI layout is incomplete; missing $path" }
}
Write-Host "PASS MSI installed into isolated runner path: $installRoot"

function Assert-ProfilePreserved([string]$stage) {
    $settingsAfter = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
    if ([string]$settingsAfter.DataFolder -ne $settingsDataFolderBefore) {
        throw "Existing data-folder setting changed ${stage}: '$($settingsAfter.DataFolder)'"
    }
    if (-not (Test-Path -LiteralPath $marker -PathType Leaf)) { throw "Existing user data marker disappeared $stage." }
    $markerHashAfter = (Get-FileHash -LiteralPath $marker -Algorithm SHA256).Hash
    if ($markerHashAfter -ne $markerHash) { throw "Existing user data marker content changed $stage." }
    Write-Host "PASS existing AppData settings and data-folder marker preserved ${stage}: $dataFolder"
}
Assert-ProfilePreserved 'immediately after MSI install'

# This launches the MSI-installed root stub, then checks the real UI's IsInstalled-derived
# state: the migration button is hidden and the in-app Core update check is enabled.
& (Join-Path $PSScriptRoot 'app-test.ps1') -Exe (Join-Path $installRoot 'KOMOO.exe') -ManagedInstall
if ($LASTEXITCODE -ne 0) { throw "Managed-install real-app UI test failed: $LASTEXITCODE" }
Assert-ProfilePreserved 'after managed app startup'

# Exercise the installed app's MSI bootstrap, then a subsequent real delta download/apply/restart, then downgrade to v1.
& (Join-Path $PSScriptRoot 'velopack-live-update.ps1') -InstallRoot $installRoot -FeedDirectory $bootstrapFeed -FinalFeedDirectory $feed -RollbackFeedDirectory $rollbackFeed -FinalVersion '0.1.3'
if ($LASTEXITCODE -ne 0) { throw "Live installed-app update/downgrade test failed: $LASTEXITCODE" }

$result = [ordered]@{
    msi = $msi.Name
    installRoot = $installRoot
    dataFolder = $dataFolder
    profileSettingsPath = $settingsPath
    markerSha256 = $markerHash
    v1FullBytes = $fullV1.Length
    v2FullBytes = $fullV2.Length
    v2DeltaBytes = $delta.Length
    v3FullBytes = $fullV3.Length
    v3DeltaBytes = $deltaV3.Length
    v2DeltaReconstructionSha256 = $actualHash
    v2TargetFullSha256 = $expectedHash
    v3DeltaReconstructionSha256 = $actualV3Hash
    v3TargetFullSha256 = $expectedV3Hash
    installExitCode = $install.ExitCode
    managedInstallUi = 'PASS'
    profilePreservation = 'PASS'
    deltaGenerationAndReconstruction = 'PASS'
    actualInstalledAppBootstrapAndSecondDeltaApplyRestart = 'PASS'
    manualDowngradeRecovery = 'PASS'
    failedUpdateRecovery = 'NOT TESTED'
}
$result | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $root 'migration-test-result.json')
Write-Host "MIGRATION_TEST_RESULT=$($result | ConvertTo-Json -Compress -Depth 4)"
Write-Host 'PASS installed app completed its MSI bootstrap, applied the subsequent v2-to-v3 delta, restarted, then manually downgraded/restarted into v1 using a local feed.'
Write-Host 'NOTE: Corrupted-package failure recovery and a user-facing production rollback control remain separate work.'
