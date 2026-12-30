# Drives the published app on a Windows runner through UI Automation, which also exposes the
# visible WebView2 page. The app itself is not modified.
param([Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$AE = [System.Windows.Automation.AutomationElement]

function Find($app, $property, $value) {
    $app.Refresh()
    if ($app.HasExited) { throw "KOMOO exited with code $($app.ExitCode)" }
    if ($app.MainWindowHandle -eq 0) { return @() }
    $c = New-Object System.Windows.Automation.PropertyCondition $property, $value
    @($AE::FromHandle($app.MainWindowHandle).FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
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
$x = [string][char]0x00D7

$app = Start-Process $Exe -PassThru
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
$app = Start-Process $Exe -PassThru
Wait-For { PageShown $app } 'page loads again after restart'

# Verify the in-app updater surface without requiring a production signing key or network feed.
# ShowDialog is synchronous; invoke the toolbar button in a background job so this
# controller can inspect and close the modal while the UIA Invoke call is blocked.
$updateClickJob = Start-Job -ArgumentList $app.Id -ScriptBlock {
    param($targetProcessId)
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    $automationElement = [System.Windows.Automation.AutomationElement]
    $process = Get-Process -Id $targetProcessId
    for ($attempt = 0; $attempt -lt 30 -and $process.MainWindowHandle -eq 0; $attempt++) {
        Start-Sleep -Milliseconds 500
        $process.Refresh()
    }
    if ($process.MainWindowHandle -eq 0) { throw 'KOMOO main window handle was not available for updater click.' }
    Write-Output "Main window handle: $($process.MainWindowHandle)"
    $root = $automationElement::FromHandle([IntPtr]$process.MainWindowHandle)
    $condition = New-Object System.Windows.Automation.PropertyCondition $automationElement::AutomationIdProperty, 'KOMOO.UpdateButton'
    $button = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
    if ($null -eq $button) { throw 'Toolbar Update button AutomationId was not found.' }
    if (-not $button.Current.IsEnabled) { throw 'Toolbar Update button is disabled.' }
    $bounds = $button.Current.BoundingRectangle
    Write-Output "Update button: Name='$($button.Current.Name)' Offscreen=$($button.Current.IsOffscreen) Bounds=$($bounds.X),$($bounds.Y),$($bounds.Width),$($bounds.Height)"
    if ($button.Current.IsOffscreen -or $bounds.IsEmpty -or $bounds.Width -lt 2 -or $bounds.Height -lt 2) {
        throw 'Toolbar Update button is not visibly clickable.'
    }
    Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
public static class KomooNativeMouse {
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, System.UIntPtr extraInfo);
}
'@
    $centerX = [int][Math]::Round($bounds.X + ($bounds.Width / 2))
    $centerY = [int][Math]::Round($bounds.Y + ($bounds.Height / 2))
    if (-not [KomooNativeMouse]::SetCursorPos($centerX, $centerY)) { throw 'Could not position the pointer over the Update button.' }
    Start-Sleep -Milliseconds 200
    [KomooNativeMouse]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 80
    [KomooNativeMouse]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
    Write-Output "Physical click sent to Update button at ($centerX,$centerY)."
}
$modalOpened = $false
for ($attempt = 0; $attempt -lt 60; $attempt++) {
    # Enumerate all top-level windows owned by this process. WPF owned modal
    # windows are not consistently returned by exact-name RootElement searches
    # on hosted Windows runners, even when ShowDialog has created the HWND.
    $processWindows = TopWindowsForProcess $app.Id
    $matchingWindows = @($processWindows | Where-Object {
        $_.Current.AutomationId -eq 'KOMOO.UpdateWindow' -or
        $_.Current.Name -in @('KOMOO Updates', 'تحديثات KOMOO')
    })
    if ($matchingWindows.Count -ge 1) {
        $modalOpened = $true
        break
    }
    if ($updateClickJob.State -eq 'Failed') {
        Receive-Job $updateClickJob -ErrorAction Stop
    }
    Start-Sleep 1
}
if (-not $modalOpened) {
    if ($updateClickJob.State -eq 'Failed') { Receive-Job $updateClickJob -ErrorAction Stop }
    $clickOutput = (Receive-Job $updateClickJob | Out-String).Trim()
    $processWindows = TopWindowsForProcess $app.Id
    $windowDetails = @($processWindows | ForEach-Object {
        "Name='$($_.Current.Name)' AutomationId='$($_.Current.AutomationId)' Class='$($_.Current.ClassName)'"
    }) -join '; '
    $mainProcess = Get-Process -Id $app.Id
    throw "FAIL Update button opens the update manager. JobState=$($updateClickJob.State); ClickOutput=[$clickOutput]; MainWindowTitle='$($mainProcess.MainWindowTitle)'; ProcessWindows=[$windowDetails]"
}
$processWindows = TopWindowsForProcess $app.Id
$updateDialog = @($processWindows | Where-Object {
    $_.Current.AutomationId -eq 'KOMOO.UpdateWindow' -or
    $_.Current.Name -in @('KOMOO Updates', 'تحديثات KOMOO')
})[0]
Wait-For { (Find-InWindowByAutomationId $updateDialog 'KOMOO.CoreUpdateHeader').Count -ge 1 } 'Core update section is visible'
Wait-For { (Find-InWindowByAutomationId $updateDialog 'KOMOO.CoreInstalledVersion').Count -ge 1 } 'Installed Core version is visible'
Wait-For { (Find-InWindowByAutomationId $updateDialog 'KOMOO.ComponentUpdateHeader').Count -ge 1 } 'Components section is visible'
Wait-For { (Find-InWindowByAutomationId $updateDialog 'KOMOO.CheckCoreUpdate').Count -ge 1 } 'Core update check action is visible'
Wait-For { (Find-InWindowByAutomationId $updateDialog 'KOMOO.InstallCoreUpdate').Count -ge 1 } 'Core install action is visible'
Wait-For { (Find-InWindowByAutomationId $updateDialog 'KOMOO.CheckComponents').Count -ge 1 } 'Component check action is visible'
Wait-For {
    $statusElements = Find-InWindowByAutomationId $updateDialog 'KOMOO.UpdateStatus'
    $statusElements.Count -ge 1 -and -not [string]::IsNullOrWhiteSpace($statusElements[0].Current.Name)
} 'component feed status is visible and populated'
$updateDialog.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
Wait-Job $updateClickJob -Timeout 20 | Out-Null
if ($updateClickJob.State -eq 'Failed') { Receive-Job $updateClickJob -ErrorAction Stop }
Remove-Job $updateClickJob -Force
Write-Host 'PASS updater modal closes and returns to the browser'

Stop-Process $app
