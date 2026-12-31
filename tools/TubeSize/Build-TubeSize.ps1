# Builds the TubeSize browser extension (MIT) from its own unmodified source at a pinned commit.
param(
    [Parameter(Mandatory = $true)]
    [string]$Destination
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$upstream = 'https://github.com/MohamedSayed0573/TubeSize_Extension.git'
$commit = '766a580554bdfa9561c3fc64226c8334ff852ce3' # extension-v3.0.4
$workRoot = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { [System.IO.Path]::GetTempPath() }
$checkout = Join-Path $workRoot "komoo-tubesize-$commit"
if (Test-Path -LiteralPath $checkout) { Remove-Item -LiteralPath $checkout -Recurse -Force }

git init -q $checkout
git -C $checkout fetch -q --depth 1 $upstream $commit
git -C $checkout checkout -q --detach FETCH_HEAD
if ((git -C $checkout rev-parse HEAD).Trim() -ne $commit) { throw 'TubeSize source pin mismatch.' }

$destinationPath = [System.IO.Path]::GetFullPath($Destination)
npm install -g bun@1.5.0
$env:HUSKY = '0'
Push-Location $checkout
try {
    bun install --frozen-lockfile
    bun run build
}
finally { Pop-Location }

if (Test-Path -LiteralPath $destinationPath) { Remove-Item -LiteralPath $destinationPath -Recurse -Force }
Copy-Item -LiteralPath (Join-Path $checkout '.output/chrome-mv3') -Destination $destinationPath -Recurse
Copy-Item -LiteralPath (Join-Path $checkout 'LICENSE') -Destination (Join-Path $destinationPath 'UPSTREAM-LICENSE.txt')
if (-not (Test-Path -LiteralPath (Join-Path $destinationPath 'manifest.json'))) { throw 'TubeSize build has no manifest.' }
