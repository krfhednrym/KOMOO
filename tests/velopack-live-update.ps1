param(
    [Parameter(Mandatory)][string]$InstallRoot,
    [Parameter(Mandatory)][string]$FeedDirectory,
    [Parameter(Mandatory)][string]$FinalFeedDirectory,
    [Parameter(Mandatory)][string]$RollbackFeedDirectory,
    [string]$FromVersion = '0.1.1',
    [string]$ToVersion = '0.1.2',
    [string]$FinalVersion = '0.1.3',
    [string]$MarkerFile = 'komoo-delta-probe.txt'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms
$AE = [System.Windows.Automation.AutomationElement]
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
public static class KomooWindowDiscovery {
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);
    public static List<IntPtr> ForProcess(uint targetPid) {
        var found = new List<IntPtr>();
        EnumWindows((hWnd, lParam) => {
            uint pid;
            GetWindowThreadProcessId(hWnd, out pid);
            if (pid == targetPid && IsWindowVisible(hWnd)) found.Add(hWnd);
            return true;
        }, IntPtr.Zero);
        return found;
    }
    public static string Title(IntPtr hWnd) {
        var text = new StringBuilder(512);
        GetWindowText(hWnd, text, text.Capacity);
        return text.ToString();
    }
    public static void ActivateWindow(IntPtr hWnd) {
        if (hWnd != IntPtr.Zero) {
            SetForegroundWindow(hWnd);
            Thread.Sleep(150);
        }
    }
    public static void ClickAt(int x, int y) {
        if (!SetCursorPos(x, y)) throw new InvalidOperationException("Could not move the pointer to the UIA target.");
        Thread.Sleep(75);
        mouse_event(0x0002, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(60);
        mouse_event(0x0004, 0, 0, 0, UIntPtr.Zero);
    }
}
'@
$realExe = [IO.Path]::GetFullPath((Join-Path $InstallRoot 'current\KOMOO.exe'))
$rootExe = Join-Path $InstallRoot 'KOMOO.exe'
$sqVersion = Join-Path $InstallRoot 'current\sq.version'
$markerPath = Join-Path $InstallRoot "current\$MarkerFile"
$diagnosticsPath = Join-Path $env:LOCALAPPDATA 'KOMOO\logs\update-diagnostics.log'

function Find-Descendant($root, [string]$automationId) {
    $condition = New-Object System.Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $automationId
    @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition))
}
function Find-TopWindow([int]$processId, [string]$automationId) {
    foreach ($handle in [KomooWindowDiscovery]::ForProcess([uint32]$processId)) {
        $title = [KomooWindowDiscovery]::Title($handle)
        if ($title -in @('KOMOO Updates', 'تحديثات KOMOO')) {
            return $AE::FromHandle($handle)
        }
    }
    return $null
}
function Wait-Until([scriptblock]$condition, [string]$description, [int]$timeoutSeconds = 60) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ($watch.Elapsed.TotalSeconds -lt $timeoutSeconds) {
        if (& $condition) { return }
        Start-Sleep -Milliseconds 500
    }
    throw "Timed out waiting for $description."
}
function Wait-ManagedApp {
    Wait-Until {
        $candidate = Get-CimInstance Win32_Process -Filter "Name='KOMOO.exe'" |
            Where-Object { $_.ExecutablePath -and [IO.Path]::GetFullPath($_.ExecutablePath) -ieq $realExe } |
            Select-Object -First 1
        if ($candidate) {
            $process = Get-Process -Id $candidate.ProcessId -ErrorAction SilentlyContinue
            if ($process) {
                $process.Refresh()
                if ($process.MainWindowHandle -ne 0) { $script:liveApp = $process; return $true }
            }
        }
        return $false
    } 'managed KOMOO main window' 60
    if (-not $script:liveApp) { throw 'Could not resolve the managed KOMOO process.' }
    return $script:liveApp
}
function Start-ManagedApp {
    [void](Start-Process -FilePath $rootExe -PassThru)
    return (Wait-ManagedApp)
}
function Close-ManagedApp($app) {
    if (-not $app) { return }
    try {
        $app.Refresh()
        if (-not $app.HasExited) {
            [void]$app.CloseMainWindow()
            if (-not $app.WaitForExit(10000)) { Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue }
        }
    } catch { }
}
function Invoke-AccessibleElement($element, [string]$description, $window = $null) {
    $pattern = $null
    try {
        if ($element.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$pattern)) {
            $pattern.Invoke()
            Write-Host "Invoked $description with UIA InvokePattern."
            return
        }
    } catch { Write-Verbose ('InvokePattern unavailable for ' + $description + ': ' + $_.Exception.Message) }

    $legacy = $null
    try {
        if ($element.TryGetCurrentPattern([System.Windows.Automation.LegacyIAccessiblePattern]::Pattern, [ref]$legacy)) {
            $legacy.DoDefaultAction()
            Write-Host "Invoked $description with LegacyIAccessiblePattern."
            return
        }
    } catch { Write-Verbose ('LegacyIAccessiblePattern unavailable for ' + $description + ': ' + $_.Exception.Message) }

    # Some WebView2 DOM buttons expose neither InvokePattern nor a focusable UIA
    # node. Activate their owning native window and click the center of the
    # current UIA bounding rectangle instead of assuming SetFocus will succeed.
    $handle = [IntPtr]::Zero
    if ($window) {
        try { $handle = [IntPtr]$window.Current.NativeWindowHandle } catch { }
    }
    if ($handle -eq [IntPtr]::Zero) {
        try { $handle = [IntPtr]$element.Current.NativeWindowHandle } catch { }
    }
    [KomooWindowDiscovery]::ActivateWindow($handle)
    $rect = $element.Current.BoundingRectangle
    if ($rect.IsEmpty -or $rect.Width -le 0 -or $rect.Height -le 0) {
        throw "UIA target '$description' has no clickable on-screen rectangle."
    }
    $x = [int][Math]::Round($rect.X + ($rect.Width / 2))
    $y = [int][Math]::Round($rect.Y + ($rect.Height / 2))
    [KomooWindowDiscovery]::ClickAt($x, $y)
    Start-Sleep -Milliseconds 300
    Write-Host "Invoked $description using native window mouse fallback."
}
function Invoke-UpdateButton($app, [string]$automationId) {
    $main = $AE::FromHandle($app.MainWindowHandle)
    $buttons = Find-Descendant $main $automationId
    if ($buttons.Count -ne 1 -or -not $buttons[0].Current.IsEnabled) {
        throw "Expected one enabled button '$automationId'."
    }
    Invoke-AccessibleElement $buttons[0] $automationId $main
}
function Confirm-Update($processId) {
    Wait-Until {
        foreach ($handle in [KomooWindowDiscovery]::ForProcess([uint32]$processId)) {
            if ([KomooWindowDiscovery]::Title($handle) -ne 'KOMOO') { continue }
            $dialog = $AE::FromHandle($handle)
            foreach ($name in @('Yes', 'نعم')) {
                $condition = New-Object System.Windows.Automation.PropertyCondition $AE::NameProperty, $name
                $buttons = $dialog.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
                if ($buttons.Count -gt 0) { $script:confirmYes = $buttons[0]; $script:confirmDialog = $dialog; return $true }
            }
        }
        return $false
    } 'the update confirmation dialog' 90
    Invoke-AccessibleElement $script:confirmYes 'update confirmation' $script:confirmDialog
}
function Apply-FeedUpdate([string]$source, [bool]$allowDowngrade, [string]$targetVersion, [string]$expectedMarker, [bool]$requireDelta = $false) {
    $env:KOMOO_TEST_UPDATE_SOURCE = $source
    $env:KOMOO_TEST_ALLOW_DOWNGRADE = if ($allowDowngrade) { 'true' } else { 'false' }

    $app = Start-ManagedApp
    try {
        Write-Host "Opening updater window for installed version $FromVersion/$ToVersion test."
        Invoke-UpdateButton $app 'KOMOO.UpdateButton'
        $updateWindow = $null
        Wait-Until {
            $window = Find-TopWindow $app.Id 'KOMOO.UpdateWindow'
            if ($window) { $script:liveUpdateWindow = $window; return $true }
            return $false
        } 'KOMOO updater window' 30
        $updateWindow = $script:liveUpdateWindow

        $checks = Find-Descendant $updateWindow 'KOMOO.CheckCoreUpdate'
        if ($checks.Count -ne 1 -or -not $checks[0].Current.IsEnabled) { throw 'Core update check is not enabled.' }
        Invoke-AccessibleElement $checks[0] 'CheckCoreUpdate' $updateWindow

        $install = $null
        Wait-Until {
            $buttons = Find-Descendant $updateWindow 'KOMOO.InstallCoreUpdate'
            if ($buttons.Count -eq 1 -and $buttons[0].Current.IsEnabled) {
                $script:liveInstallButton = $buttons[0]
                return $true
            }
            return $false
        } "Core update $targetVersion becomes available" 90
        $install = $script:liveInstallButton

        $log = if (Test-Path -LiteralPath $diagnosticsPath) { Get-Content -LiteralPath $diagnosticsPath -Raw } else { '' }
        $planLine = @($log -split "`r?`n" | Where-Object { $_ -match "Update plan: target=$([regex]::Escape($targetVersion));" } | Select-Object -Last 1)
        if ($planLine.Count -ne 1) { throw "Update diagnostics do not show target $targetVersion. Full diagnostics: $log" }
        Write-Host "Observed update plan: $($planLine[0])"
        if ($allowDowngrade) {
            if ($planLine[0] -notmatch 'downgrade=True' -or $planLine[0] -notmatch 'deltaCount=0') {
                throw "Rollback feed did not produce a full-package downgrade plan. Observed: $($planLine[0])"
            }
        } elseif ($planLine[0] -notmatch 'downgrade=False') {
            throw "Expected a forward update plan, got: $($planLine[0])"
        } elseif ($requireDelta -and $planLine[0] -notmatch 'deltaCount=1') {
            Write-Host 'Update diagnostic trace:'
            $log -split '\r?\n' | Where-Object { $_ -match 'TEST ONLY|TEST SOURCE DOWNLOAD|Check started|Update plan' } | ForEach-Object { Write-Host $_ }
            Write-Host 'Installed package-cache inventory:'
            foreach ($candidate in @($InstallRoot, (Join-Path $env:LOCALAPPDATA 'KOMOO'))) {
                if (Test-Path -LiteralPath $candidate -PathType Container) {
                    Get-ChildItem -LiteralPath $candidate -Filter '*.nupkg' -Recurse -File -ErrorAction SilentlyContinue |
                        ForEach-Object { Write-Host "$($_.FullName) ($($_.Length) bytes)" }
                }
            }
            $feedFiles = @(Get-ChildItem -LiteralPath $source -File | ForEach-Object { "$($_.Name) ($($_.Length) bytes)" }) -join '; '
            $feedManifest = if (Test-Path -LiteralPath (Join-Path $source 'releases.win.json')) {
                Get-Content -LiteralPath (Join-Path $source 'releases.win.json') -Raw
            } else { 'releases.win.json is missing' }
            throw "The post-bootstrap v2-to-v3 update did not select exactly one delta. Plan=[$($planLine[0])]; FeedFiles=[$feedFiles]; FeedManifest=[$feedManifest]"
        }

        $oldProcessId = $app.Id
        Invoke-AccessibleElement $install 'InstallCoreUpdate' $updateWindow
        Confirm-Update $oldProcessId

        Wait-Until {
            $old = Get-Process -Id $oldProcessId -ErrorAction SilentlyContinue
            return (-not $old) -or $old.HasExited
        } 'old app process to exit for Velopack apply/restart' 60

        $newApp = Wait-ManagedApp
        try {
            $versionText = Get-Content -LiteralPath $sqVersion -Raw
            if ($versionText -notmatch [regex]::Escape($targetVersion)) {
                throw "sq.version does not contain expected version $targetVersion. Content: $versionText"
            }
            if (-not (Test-Path -LiteralPath $markerPath -PathType Leaf)) { throw "Updated marker missing: $markerPath" }
            $markerText = (Get-Content -LiteralPath $markerPath -Raw).Trim()
            if ($markerText -ne $expectedMarker) {
                throw "Expected marker '$expectedMarker' after update, got '$markerText'."
            }
            $log = Get-Content -LiteralPath $diagnosticsPath -Raw
            if (-not $allowDowngrade -and $requireDelta) {
                if ($log -notmatch "TEST SOURCE DOWNLOAD: .*-$targetVersion-delta\.nupkg") {
                    throw 'The installed app did not request the required post-bootstrap delta asset.'
                }
                if ($log -match "TEST SOURCE DOWNLOAD: .*-$targetVersion-full\.nupkg") {
                    throw 'The installed app fell back to the full package instead of applying the available post-bootstrap delta.'
                }
                Write-Host "PASS installed app downloaded the post-bootstrap delta, applied it, restarted, and reached $targetVersion."
            } elseif (-not $allowDowngrade) {
                $deltaRequested = $log -match "TEST SOURCE DOWNLOAD: .*-$targetVersion-delta\.nupkg"
                $fullRequested = $log -match "TEST SOURCE DOWNLOAD: .*-$targetVersion-full\.nupkg"
                if ($deltaRequested -eq $fullRequested) {
                    throw "The initial MSI bootstrap must request exactly one package asset (delta or full); delta=$deltaRequested full=$fullRequested."
                }
                Write-Host "PASS initial MSI bootstrap updated to $targetVersion using $(if ($deltaRequested) { 'delta' } else { 'full package' })."
            } else {
                if ($log -notmatch "TEST SOURCE DOWNLOAD: .*-$targetVersion-full\.nupkg") {
                    throw 'The rollback/downgrade path did not download the expected full package.'
                }
                Write-Host "PASS installed app downgraded to $targetVersion and restarted successfully."
            }
        }
        finally {
            Close-ManagedApp $newApp
        }
    }
    finally {
        Close-ManagedApp $app
    }
}

if (-not (Test-Path -LiteralPath $rootExe -PathType Leaf)) { throw "Managed root launcher missing: $rootExe" }
if (-not (Test-Path -LiteralPath $FeedDirectory -PathType Container)) { throw "Bootstrap update feed missing: $FeedDirectory" }
if (-not (Test-Path -LiteralPath $FinalFeedDirectory -PathType Container)) { throw "Post-bootstrap update feed missing: $FinalFeedDirectory" }
if (-not (Test-Path -LiteralPath $RollbackFeedDirectory -PathType Container)) { throw "Rollback feed missing: $RollbackFeedDirectory" }

Remove-Item -LiteralPath $diagnosticsPath -Force -ErrorAction SilentlyContinue
Apply-FeedUpdate $FeedDirectory $false $ToVersion 'v2'
Apply-FeedUpdate $FinalFeedDirectory $false $FinalVersion 'v3' $true
Apply-FeedUpdate $RollbackFeedDirectory $true $FromVersion 'v1'
Write-Host 'PASS live installed-app MSI bootstrap, subsequent delta apply/restart, and manual downgrade recovery test.'
