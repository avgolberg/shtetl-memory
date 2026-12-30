<#
Validates ShtetlMemory in a disposable copy, so the open Unity Editor, the real saves and the git working tree are
never touched. One way only: the real project is read, the copy is written. Nothing is ever copied back.

  .\Validation\Run-Validation.ps1                 # refresh the copy, apply the story setup, capture, run the tests
  .\Validation\Run-Validation.ps1 -Steps Tests    # only the play-mode tests on the copy as it is
  Steps: Refresh, Rewrite, Capture, Tests (any subset, in this order)
  Play (only when asked for): the finished development build (Builds\Dev) plays four complete games by itself, side by side,
  on four screen shapes, each with a save of its own. Needs a desktop; about 5 minutes.

Safety guarantees (checked below):
- The copy (D:\ShtetlValidationCopy) is a different folder with no .git, so git commands can't reach the working tree.
- robocopy /MIR changes only the copy. Assets, Packages and DevSaves are mirrored; ProjectSettings and Library are
  copied only when the copy has none yet (first run), so the copy keeps its own product name.
- The copy's product name is "ShtetlValidationCopy": its own save folder (...\LocalLow\DefaultCompany\ShtetlValidationCopy).
  The play-mode tests also point the game at a save file in the copy's Temp folder (SaveController.TestSavePathKey).
- Unity is only ever started with -projectPath set to the copy. Unity itself refuses to open a project that is open.
Results (all inside the copy; nothing is written to the real project): D:\ShtetlValidationCopy\ValidationResults\
(logs, tests.xml) and the captures in D:\ShtetlValidationCopy\Snapshots\.
#>
param(
    [string[]]$Steps = @("Refresh", "Rewrite", "Capture", "Tests"),
    [string]$Copy = "D:\ShtetlValidationCopy",
    [string]$Unity = "D:\Unity\6000.2.13f1\Editor\Unity.exe"
)
$ErrorActionPreference = "Stop"
$Source = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path.TrimEnd('\')
$Copy = $Copy.TrimEnd('\')
$Results = Join-Path $Copy "ValidationResults" #Inside the copy: nothing is written to the real project
New-Item -ItemType Directory -Force $Results | Out-Null

if ($Copy -ieq $Source -or $Copy.StartsWith($Source + "\", [StringComparison]::OrdinalIgnoreCase)) { throw "The copy must be outside the real project." }
if (Test-Path (Join-Path $Copy ".git")) { throw "$Copy contains .git: refusing (it must not be a working tree)." }

function Run-Unity([string]$name, [string[]]$arguments) {
    $log = Join-Path $Results "$name.log"
    $all = @("-batchmode", "-projectPath", $Copy, "-logFile", $log) + $arguments
    & $Unity @all | Out-Null #Piped, so PowerShell waits for Unity (a GUI program) to exit; paths with spaces stay one argument
    $code = $LASTEXITCODE
    Write-Host ("{0}: exit {1} (log {2})" -f $name, $code, $log)
    return $code
}

if ($Steps -contains "Refresh") {
    foreach ($dir in "Assets", "Packages", "DevSaves") {
        robocopy (Join-Path $Source $dir) (Join-Path $Copy $dir) /MIR /R:1 /W:1 /NFL /NDL /NP /NJH /NJS /XD (Join-Path $Source "Assets\_Recovery") | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "robocopy failed for $dir ($LASTEXITCODE)" }
    }
    foreach ($dir in "ProjectSettings", "Library") {
        if (-not (Test-Path (Join-Path $Copy $dir))) {
            "First run: copying $dir (Library takes a few minutes)"
            robocopy (Join-Path $Source $dir) (Join-Path $Copy $dir) /E /R:1 /W:1 /NFL /NDL /NP /NJH /NJS /XF UnityLockfile | Out-Null
            if ($LASTEXITCODE -ge 8) { throw "robocopy failed for $dir ($LASTEXITCODE)" }
        }
    }
    $settings = Join-Path $Copy "ProjectSettings\ProjectSettings.asset"
    $text = [IO.File]::ReadAllText($settings)
    if ($text -notmatch "productName: ShtetlValidationCopy") {
        [IO.File]::WriteAllText($settings, ($text -replace "productName: .*", "productName: ShtetlValidationCopy"))
    }
    "Refreshed $Copy from $Source"
}
$failed = $false
if ($Steps -contains "Rewrite") { if ((Run-Unity "rewrite" @("-executeMethod", "HouseOfCultureStorySetup.RewriteBatch")) -ne 0) { $failed = $true } }
if ($Steps -contains "Capture") {
    if ((Run-Unity "capture" @("-executeMethod", "LocationCapture.CaptureAllBatch")) -ne 0) { $failed = $true }
}
if ($Steps -contains "Tests") {
    $xml = Join-Path $Results "tests.xml"
    if (Test-Path $xml) { Remove-Item $xml } #An old result must never be read as this run's result
    if ((Run-Unity "tests" @("-runTests", "-testPlatform", "EditMode", "-testFilter", "HouseOfCulturePlayTests", "-testResults", $xml)) -ne 0) { $failed = $true }
    if (-not (Test-Path $xml)) { "Tests: NOT RUN (no result file; see tests.log)"; $failed = $true }
    else {
        $run = ([xml](Get-Content $xml -Raw)).'test-run'
        "Tests: {0} passed, {1} failed of {2}" -f $run.passed, $run.failed, $run.total
        ([xml](Get-Content $xml -Raw)).SelectNodes("//test-case[@result!='Passed']") | ForEach-Object { "  FAILED {0}: {1}" -f $_.name, $_.failure.message.'#cdata-section' }
    }
}
if ($Steps -contains "Play") {
    $exe = Join-Path $Source "Builds\Dev\ShtetlMemory.exe"
    if (-not (Test-Path $exe)) { throw "No development build: run GameBuild.DevelopmentBatch first." }
    $runs = foreach ($r in @(@("full", 1280, 720), @("short", 1024, 768), @("girl", 1280, 800), @("early", 1720, 720))) {
        $dir = Join-Path $Results ("play_" + $r[0])
        if (Test-Path $dir) { Remove-Item $dir -Recurse } #This script's own earlier output
        New-Item -ItemType Directory $dir | Out-Null
        $a = "-autopilot {0} -shots `"{1}`" -save `"{1}\save.json`" -screen-fullscreen 0 -screen-width {2} -screen-height {3} -logFile `"{1}\player.log`"" -f $r[0], $dir, $r[1], $r[2]
        @{ Name = $r[0]; Dir = $dir; Process = (Start-Process $exe $a -PassThru) }
    }
    foreach ($run in $runs) {
        if (-not $run.Process.WaitForExit(600000)) { $run.Process.Kill() }
        $file = Join-Path $run.Dir "result.txt"
        $result = if (Test-Path $file) { @(Get-Content $file)[0] } else { "NOT FINISHED" }
        "Play {0}: {1}" -f $run.Name, $result
        if ($result -ne "PASS") { $failed = $true }
    }
}
if ($failed) { exit 1 }
