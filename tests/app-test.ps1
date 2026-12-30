# Drives the published app on a Windows runner: UI Automation for the toolbar and the WebView2
# remote-debugging list to see which pages really loaded. The app itself is not modified.
param([Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
# Runner-only registry policy; the environment variable was not applied by the installed runtime.
$policy = 'HKCU:\Software\Policies\Microsoft\Edge\WebView2\AdditionalBrowserArguments'
New-Item $policy -Force | Out-Null
Set-ItemProperty $policy -Name 'KOMOO.exe' -Value '--remote-debugging-port=9333'
$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--remote-debugging-port=9333'

function Pages {
    try { @(Invoke-RestMethod http://127.0.0.1:9333/json -TimeoutSec 3 | ForEach-Object { $_ } | Where-Object type -eq 'page') }
    catch { @() }
}
function HomePages { @(Pages | Where-Object title -eq 'KOMOO Home').Count }
function Wait-For([scriptblock]$test, $what) {
    foreach ($i in 1..60) { if (& $test) { Write-Host "PASS $what"; return }; Start-Sleep 1 }
    Write-Host "Pages seen:"; Pages | ForEach-Object { Write-Host "  [$($_.title)] $($_.url.Substring(0, [Math]::Min(80, $_.url.Length)))" }
    Write-Host "WebView2 processes: $(@(Get-Process msedgewebview2 -ErrorAction SilentlyContinue).Count)"
    $k = Get-Process KOMOO -ErrorAction SilentlyContinue
    Write-Host "KOMOO title: '$($k.MainWindowTitle)' responding: $($k.Responding)"
    Get-CimInstance Win32_Process -Filter "name='msedgewebview2.exe'" | Where-Object CommandLine -notmatch '--type=' | ForEach-Object { Write-Host "browser args: $($_.CommandLine)" }
    Write-Host "debug port in browser args: $([bool](Get-CimInstance Win32_Process -Filter "name='msedgewebview2.exe'" | Where-Object CommandLine -match 'remote-debugging-port'))"
    if ($k) {
        $names = [System.Windows.Automation.AutomationElement]::FromHandle($k.MainWindowHandle).FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name } | Where-Object { $_ }
        Write-Host "UI names: $($names -join ' | ')"
    }
    throw "FAIL $what"
}
function Buttons($app, $name) {
    $app.Refresh()
    if ($app.HasExited) { throw "KOMOO exited with code $($app.ExitCode)" }
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle)
    $c = New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::NameProperty), $name
    @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
}
function Click($element) { $element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }
$x = [string][char]0x00D7

$app = Start-Process $Exe -PassThru
Wait-For { (HomePages) -eq 1 } 'first tab shows the home page'
Start-Sleep 3
$plus = Buttons $app '+'
if ($plus.Count -ne 1) { throw "FAIL new-tab button: found $($plus.Count)" }
Click $plus[0]
Wait-For { (HomePages) -eq 2 } 'second tab opens and loads'
$close = Buttons $app $x
if ($close.Count -ne 2) { throw "FAIL expected 2 tabs, found $($close.Count)" }
Click $close[1]
Wait-For { (Buttons $app $x).Count -eq 1 -and (Pages).Count -eq 1 } 'closing a tab also ends its page'

$app.CloseMainWindow() | Out-Null
if (-not $app.WaitForExit(20000)) { throw 'FAIL app did not close' }
Write-Host 'PASS app closes'
Start-Sleep 5
$app = Start-Process $Exe -PassThru
Wait-For { (HomePages) -eq 1 } 'page loads again after restart'
Stop-Process $app
