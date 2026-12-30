param(
    [Parameter(Mandatory)][string]$Exe
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$AE = [System.Windows.Automation.AutomationElement]

function Find-Descendant($root, [string]$automationId) {
    $condition = New-Object System.Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $automationId
    @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition))
}
function Wait-Until([scriptblock]$condition, [string]$description, [int]$timeoutSeconds = 60) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ($watch.Elapsed.TotalSeconds -lt $timeoutSeconds) {
        if (& $condition) { return }
        Start-Sleep -Milliseconds 500
    }
    throw "Timed out waiting for $description."
}

$installRoot = Split-Path -Parent (Resolve-Path -LiteralPath $Exe).Path
$realExe = [IO.Path]::GetFullPath((Join-Path $installRoot 'current\KOMOO.exe'))
$launcher = Start-Process -FilePath $Exe -PassThru
$app = $null
try {
    Wait-Until {
        $candidate = Get-CimInstance Win32_Process -Filter "Name='KOMOO.exe'" |
            Where-Object { $_.ExecutablePath -and [IO.Path]::GetFullPath($_.ExecutablePath) -ieq $realExe } |
            Select-Object -First 1
        if ($candidate) {
            $process = Get-Process -Id $candidate.ProcessId -ErrorAction SilentlyContinue
            if ($process) {
                $process.Refresh()
                if ($process.MainWindowHandle -ne 0) { $script:managedApp = $process; return $true }
            }
        }
        return $false
    } 'the managed WPF process and main window' 60
    $app = $script:managedApp
    if (-not $app) { throw 'Managed WPF process was not resolved.' }

    $mainWindow = $AE::FromHandle($app.MainWindowHandle)
    $updateButtons = Find-Descendant $mainWindow 'KOMOO.UpdateButton'
    if ($updateButtons.Count -ne 1 -or -not $updateButtons[0].Current.IsEnabled) {
        throw 'Main window updater button is missing or disabled.'
    }
    $updateButtons[0].GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()

    $updateWindow = $null
    Wait-Until {
        $desktop = $AE::RootElement
        $topWindows = $desktop.FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.Condition]::TrueCondition)
        foreach ($window in $topWindows) {
            if ($window.Current.ProcessId -eq $app.Id -and $window.Current.AutomationId -eq 'KOMOO.UpdateWindow') {
                $script:managedUpdateWindow = $window
                return $true
            }
        }
        return $false
    } 'the managed Core/Components update window' 60
    $updateWindow = $script:managedUpdateWindow

    $coreChecks = Find-Descendant $updateWindow 'KOMOO.CheckCoreUpdate'
    if ($coreChecks.Count -ne 1 -or -not $coreChecks[0].Current.IsEnabled) {
        throw 'Managed install must expose an enabled Core update check.'
    }
    $migrationActions = Find-Descendant $updateWindow 'KOMOO.InstallManagedBuild'
    if ($migrationActions.Count -gt 0 -and -not $migrationActions[0].Current.IsOffscreen) {
        throw 'Managed install must hide the one-time portable-to-managed migration action.'
    }
    Write-Host 'PASS managed install is recognized: Core updater enabled; migration action hidden.'

    try {
        $updateWindow.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    } catch {
        # Closing the app below also closes the updater window.
    }
}
finally {
    if ($app) {
        try {
            $app.Refresh()
            if (-not $app.HasExited) {
                [void]$app.CloseMainWindow()
                if (-not $app.WaitForExit(10000)) { Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue }
            }
        } catch { }
    }
    if ($launcher -and -not $launcher.HasExited) {
        try { $launcher.WaitForExit(5000) } catch { }
    }
}
