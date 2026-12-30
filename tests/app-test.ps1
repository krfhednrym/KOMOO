# Drives the published app on a Windows runner through UI Automation, which also exposes the
# visible WebView2 page. The app itself is not modified.
param([Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$AE = [System.Windows.Automation.AutomationElement]

function Find($app, $property, $value) {
    $c = New-Object System.Windows.Automation.PropertyCondition $property, $value
    for ($attempt = 1; $attempt -le 4; $attempt++) {
        $app.Refresh()
        if ($app.HasExited) { throw "KOMOO exited with code $($app.ExitCode)" }
        if ($app.MainWindowHandle -eq 0) { return @() }
        try {
            return @($AE::FromHandle($app.MainWindowHandle).FindAll([System.Windows.Automation.TreeScope]::Descendants, $c))
        }
        catch [System.Runtime.InteropServices.COMException] {
            if ($attempt -eq 4) { throw }
            # WebView2 can transiently invalidate its UIA provider while a tab is attaching/detaching.
            Start-Sleep -Milliseconds (150 * $attempt)
        }
    }
    return @()
}
# Toolbar glyphs also appear as text children, so keep only real buttons.
function Buttons($app, $name) {
    @(Find $app $AE::NameProperty $name | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button })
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
Stop-Process $app
