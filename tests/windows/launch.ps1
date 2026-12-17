param([switch]$Release)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Only run on a disposable CI runner.' }
$exe = if ($Release) { 'windows/bin/Release/net10.0-windows/win-x64/publish/orAI.exe' } else { "$env:RUNNER_TEMP/app-test/orAI.exe" }
$process = Start-Process -FilePath $exe -PassThru
try {
    if ($Release) {
        for ($i = 0; $i -lt 80; $i++) {
            Start-Sleep -Milliseconds 500
            $process.Refresh()
            if ($process.HasExited) { throw "Unexpected exit $($process.ExitCode)" }
            if ($process.MainWindowTitle -eq 'orAI - Valdymas') {
                Write-Output 'PASS Release EXE loaded WebView2 with persisted Lithuanian preference'
                return
            }
        }
        throw "Unexpected window title $($process.MainWindowTitle)"
    }
    $finished = $process.WaitForExit(60000)
    $log = Join-Path ([IO.Path]::GetTempPath()) 'orAI-test.txt'
    if (Test-Path $log) { Get-Content $log }
    if (!$finished -or $process.ExitCode -ne 0 -or !(Test-Path $log) -or (Get-Content $log -Tail 1) -ne 'COMPLETE') {
        throw 'Desktop checks failed'
    }
} catch {
    Add-Type -AssemblyName UIAutomationClient
    Add-Type -AssemblyName UIAutomationTypes
    $filter = [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::ProcessIdProperty, [int]$process.Id)
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    $windows = $root.FindAll([System.Windows.Automation.TreeScope]::Children, $filter)
    foreach ($window in $windows) {
        $window.Current.Name
        $items = $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
        $items | Select-Object -First 24 | ForEach-Object { $_.Current.Name }
    }
    throw
} finally {
    if (!$process.HasExited) { $process.Kill() }
}
