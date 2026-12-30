# Drives the published app on a Windows runner through UI Automation, which also exposes the
# visible WebView2 page. The app itself is not modified.
param([Parameter(Mandatory)][string]$Exe, [switch]$ManagedInstall)
$ErrorActionPreference = 'Stop'
$diagnosticsPath = Join-Path $env:LOCALAPPDATA 'KOMOO\logs\update-diagnostics.log'
Remove-Item $diagnosticsPath -Force -ErrorAction SilentlyContinue
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$AE = [System.Windows.Automation.AutomationElement]

function Find($app, $property, $value) {
    $app.Refresh()
    if ($app.HasExited) { throw "KOMOO exited with code $($app.ExitCode)" }
    if ($app.MainWindowHandle -eq 0) { return @() }
    $c = New-Object System.Windows.Automation.PropertyCondition $property, $value
    try {
        @($AE::FromHandle($app.MainWindowHandle).FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
    }
    catch [System.Runtime.InteropServices.COMException] {
        # WebView2's UIA provider can transiently reject tree queries while a tab
        # is being created or destroyed. Treat that poll as "not found"; Wait-For
        # will retry instead of aborting the entire real-app smoke test.
        Write-Verbose "Transient UI Automation provider error: $($_.Exception.Message)"
        @()
    }
    catch [System.Windows.Automation.ElementNotAvailableException] {
        Write-Verbose "UI Automation element was replaced during a tree query."
        @()
    }
}
# Toolbar glyphs also appear as text children, so keep only real buttons.
function Buttons($app, $name) {
    @(Find $app $AE::NameProperty $name | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button })
}
function TopWindow($name) {
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::NameProperty, $name
    @($AE::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $c))
}
function Find-InWindow($window, $name) {
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::NameProperty, $name
    @($window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
}
function Find-ByAutomationId($app, $id) {
    $root = $AE::FromHandle([IntPtr]$app.MainWindowHandle)
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id
    @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
}
function TopWindowByAutomationId($id) {
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id
    @($AE::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $c))
}
function TopWindowsForProcess($processId) {
    $all = $AE::RootElement.FindAll(
        [System.Windows.Automation.TreeScope]::Children,
        [System.Windows.Automation.Condition]::TrueCondition)
    @($all | Where-Object {
        try { $_.Current.ProcessId -eq $processId } catch { $false }
    })
}
function Find-InWindowByAutomationId($window, $id) {
    $c = New-Object System.Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id
    @($window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
}
function PageShown($app) { (Find $app $AE::NameProperty 'KOMOO Home - Web content').Count -ge 1 }
function Wait-For([scriptblock]$test, $what) {
    foreach ($i in 1..60) { if (& $test) { Write-Host "PASS $what"; return }; Start-Sleep 1 }
    throw "FAIL $what"
}
function Click($element) { $element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }
function Renderers { @(Get-CimInstance Win32_Process -Filter "name='msedgewebview2.exe'" | Where-Object CommandLine -match '--type=renderer').Count }
function Start-KOMOO([string]$path, [bool]$managed) {
    $launcher = Start-Process $path -PassThru
    if (-not $managed) { return $launcher }

    # Velopack's root-level EXE is a launcher stub. UI Automation must attach to
    # the real process under current, not the root stub process.
    $installRoot = Split-Path -Parent $path
    $realExe = [IO.Path]::GetFullPath((Join-Path $installRoot 'current\KOMOO.exe'))
    foreach ($attempt in 1..30) {
        $candidate = Get-CimInstance Win32_Process -Filter "Name='KOMOO.exe'" |
            Where-Object { $_.ExecutablePath -and [IO.Path]::GetFullPath($_.ExecutablePath) -ieq $realExe } |
            Select-Object -First 1
        if ($candidate) { return Get-Process -Id $candidate.ProcessId }
        Start-Sleep 1
    }
    throw "Velopack launcher did not start the managed executable at '$realExe'. Launcher PID=$($launcher.Id), exited=$($launcher.HasExited)"
}
$x = [string][char]0x00D7

$app = Start-KOMOO -path $Exe -managed $ManagedInstall.IsPresent
Wait-For { PageShown $app } 'first tab shows the home page'
Start-Sleep 5
Wait-For { (Buttons $app $x).Count -eq 1 } 'starts with one tab'
$before = Renderers
Click (Buttons $app '+')[0]
Wait-For { (Buttons $app $x).Count -eq 2 -and (PageShown $app) } 'second tab opens and shows the home page'
Start-Sleep 3
$two = Renderers
Write-Host "renderer processes: $before with one tab, $two with two tabs"
Click (Buttons $app $x)[1]
Wait-For { (Buttons $app $x).Count -eq 1 -and (PageShown $app) } 'closing the second tab returns to the first'
Start-Sleep 5
Write-Host "renderer processes after closing: $(Renderers)"

$app.CloseMainWindow() | Out-Null
if (-not $app.WaitForExit(20000)) { throw 'FAIL app did not close' }
Write-Host 'PASS app closes'
Start-Sleep 5
$app = Start-KOMOO -path $Exe -managed $ManagedInstall.IsPresent
Wait-For { PageShown $app } 'page loads again after restart'

# Verify the in-app updater surface without requiring a production signing key or network feed.
# ShowDialog is synchronous; invoke the toolbar button in a background job so this
# controller can inspect and close the modal while the UIA Invoke call is blocked.
# Run the modal observer/closer in a separate process, but invoke the toolbar
# button on this controller thread. UIA Invoke works for the other toolbar buttons
# from this process; input injection from a background PowerShell job is not routed
# to the hosted WPF desktop reliably.
$managedModeText = if ($ManagedInstall.IsPresent) { 'true' } else { 'false' }
$updateWatchJob = Start-Job -ArgumentList @($app.Id, $managedModeText) -ScriptBlock {
    param($targetProcessId, $managedModeText)
    $isManagedInstall = [string]::Equals([string]$managedModeText, 'true', [StringComparison]::OrdinalIgnoreCase)
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
public static class KomooWindowDiscovery {
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam);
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
}
'@
    $automationElement = [System.Windows.Automation.AutomationElement]
    $dialog = $null
    $dialogHandle = [IntPtr]::Zero
    $lastWindows = @()
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        $handles = [KomooWindowDiscovery]::ForProcess([uint32]$targetProcessId)
        $lastWindows = @($handles | ForEach-Object {
            [pscustomobject]@{ Handle = $_; Title = [KomooWindowDiscovery]::Title($_) }
        })
        $match = $lastWindows | Where-Object {
            $_.Title -in @('KOMOO Updates', 'تحديثات KOMOO')
        } | Select-Object -First 1
        if ($null -ne $match) {
            $dialogHandle = $match.Handle
            $dialog = $automationElement::FromHandle($dialogHandle)
            break
        }
        Start-Sleep 1
    }
    if ($null -eq $dialog) {
        $details = @($lastWindows | ForEach-Object { "Handle=$($_.Handle) Title='$($_.Title)'" }) -join '; '
        # Release a synchronous ShowDialog if an unexpected owned window appeared.
        $extra = @($lastWindows | Where-Object { $_.Title -ne 'KOMOO 1.0.0' -and $_.Title -ne '' })
        foreach ($window in $extra) { [KomooWindowDiscovery]::PostMessage($window.Handle, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }
        throw "Updater dialog was not found by native top-level window enumeration. Windows=[$details]"
    }
    $requiredIds = @(
        'KOMOO.CoreUpdateHeader',
        'KOMOO.CoreInstalledVersion',
        'KOMOO.ComponentUpdateHeader',
        'KOMOO.CheckCoreUpdate',
        'KOMOO.InstallCoreUpdate',
        'KOMOO.CheckComponents'
    )
    foreach ($id in $requiredIds) {
        $condition = New-Object System.Windows.Automation.PropertyCondition $automationElement::AutomationIdProperty, $id
        $found = $dialog.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
        if ($found.Count -lt 1) { throw "Updater dialog is missing required UI element '$id'." }
        Write-Output "PASS updater contains $id"
    }
    $migrationCondition = New-Object System.Windows.Automation.PropertyCondition $automationElement::AutomationIdProperty, 'KOMOO.InstallManagedBuild'
    $migrationElements = $dialog.FindAll([System.Windows.Automation.TreeScope]::Descendants, $migrationCondition)
    $coreCheckCondition = New-Object System.Windows.Automation.PropertyCondition $automationElement::AutomationIdProperty, 'KOMOO.CheckCoreUpdate'
    $coreCheckElements = $dialog.FindAll([System.Windows.Automation.TreeScope]::Descendants, $coreCheckCondition)
    if ($coreCheckElements.Count -ne 1) { throw 'Core update check control is missing.' }
    if ($isManagedInstall) {
        if ($migrationElements.Count -ne 0) { throw 'Managed install must hide the one-time migration action.' }
        if (-not $coreCheckElements[0].Current.IsEnabled) { throw 'Managed install must enable the Velopack core update check.' }
        Write-Output 'PASS managed install is recognized and enables the in-app core updater'
    }
    else {
        if ($migrationElements.Count -ne 1 -or -not $migrationElements[0].Current.IsEnabled) {
            throw 'Portable build must expose one enabled one-time managed-installer action.'
        }
        if ($coreCheckElements[0].Current.IsEnabled) {
            throw 'Portable build must not offer the Velopack in-app update check before migration.'
        }
        Write-Output 'PASS portable build exposes migration action and disables managed updater controls'
    }
    $statusCondition = New-Object System.Windows.Automation.PropertyCondition $automationElement::AutomationIdProperty, 'KOMOO.UpdateStatus'
    $statusElements = $dialog.FindAll([System.Windows.Automation.TreeScope]::Descendants, $statusCondition)
    if ($statusElements.Count -lt 1 -or [string]::IsNullOrWhiteSpace($statusElements[0].Current.Name)) {
        throw 'Updater component feed status is missing or empty.'
    }
    Write-Output 'PASS component feed status is visible and populated'
    $dialog.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    Write-Output 'PASS updater modal closes'
}

$updateButtons = Find-ByAutomationId $app 'KOMOO.UpdateButton'
if ($updateButtons.Count -ne 1) { throw "Expected one Update toolbar button; found $($updateButtons.Count)." }
if (-not $updateButtons[0].Current.IsEnabled) { throw 'Toolbar Update button is disabled.' }
Click $updateButtons[0]
Wait-Job $updateWatchJob -Timeout 65 | Out-Null
if ($updateWatchJob.State -ne 'Completed') {
    Stop-Job $updateWatchJob -ErrorAction SilentlyContinue
    $watchOutput = (Receive-Job $updateWatchJob 2>&1 | Out-String).Trim()
    $button = $updateButtons[0]
    $bounds = $button.Current.BoundingRectangle
    $diagnosticPath = Join-Path $env:LOCALAPPDATA 'KOMOO\\logs\\update-diagnostics.log'
    $appDiagnostics = if (Test-Path -LiteralPath $diagnosticPath) {
        (Get-Content -LiteralPath $diagnosticPath -Tail 30 | Out-String).Trim()
    } else { 'No app updater diagnostic log was created.' }
    Remove-Job $updateWatchJob -Force
    throw "Updater modal observer did not complete. State=$($updateWatchJob.State); ButtonName='$($button.Current.Name)' Enabled=$($button.Current.IsEnabled) Offscreen=$($button.Current.IsOffscreen) Bounds=$($bounds.X),$($bounds.Y),$($bounds.Width),$($bounds.Height); Observer=[$watchOutput]; AppDiagnostics=[$appDiagnostics]"
}
$watchOutput = Receive-Job $updateWatchJob -ErrorAction Stop
$watchOutput | ForEach-Object { Write-Host $_ }
Remove-Job $updateWatchJob -Force


Stop-Process $app
