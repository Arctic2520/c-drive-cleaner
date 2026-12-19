# End-to-end test with a fake LocalAppData directory.
# It runs the real scan -> plan -> preview -> clean -> preview flow while
# overriding LOCALAPPDATA/APPDATA only in this process tree. No real cache is
# touched. On exit the original environment variables are restored.
$ErrorActionPreference = 'Continue'
$skillRoot = Split-Path -Parent $PSScriptRoot
$scriptsDir = Join-Path $skillRoot 'scripts'
$psExe = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
. (Join-Path $scriptsDir '_lib.ps1')

$passed = 0
$failed = 0
function Check {
    param([bool]$Condition, [string]$Name)
    if ($Condition) { $script:passed++; Write-Host ("PASS  " + $Name) }
    else { $script:failed++; Write-Host ("FAIL  " + $Name) }
}
function Check-Equal {
    param($Actual, $Expected, [string]$Name)
    Check -Condition ($Actual -eq $Expected) -Name ($Name + " (expected=$Expected actual=$Actual)")
}
function New-FixtureFile {
    param([string]$Path, [int]$Size, [DateTime]$WriteTimeUtc)
    $parent = Split-Path -Parent $Path
    if ($parent -and -not [IO.Directory]::Exists($parent)) { [void][IO.Directory]::CreateDirectory($parent) }
    [IO.File]::WriteAllText($Path, ('x' * $Size))
    (Get-Item -LiteralPath $Path).LastWriteTimeUtc = $WriteTimeUtc
}

$oldLocal = $env:LOCALAPPDATA
$oldRoaming = $env:APPDATA
$tempLeafPrefix = 'windows-c-drive-cleanup-e2e-'
$sandbox = Join-Path ([IO.Path]::GetTempPath()) ($tempLeafPrefix + [Guid]::NewGuid().ToString('N'))
$envWasChanged = $false
try {
    $fakeLocal = Join-Path $sandbox 'LocalAppData'
    $fakeRoaming = Join-Path $sandbox 'Roaming'
    $fakeTemp = Join-Path $fakeLocal 'Temp'
    $reportDir = Join-Path $sandbox 'report'
    [void][IO.Directory]::CreateDirectory($fakeTemp)
    [void][IO.Directory]::CreateDirectory($fakeRoaming)
    $oldTime = [DateTime]::UtcNow.AddDays(-10)
    $newTime = [DateTime]::UtcNow.AddMinutes(-10)
    $oldA = Join-Path $fakeTemp 'old-a.tmp'
    $oldB = Join-Path $fakeTemp 'nested\old-b.tmp'
    $newKeep = Join-Path $fakeTemp 'new-keep.tmp'
    New-FixtureFile -Path $oldA -Size 1024 -WriteTimeUtc $oldTime
    New-FixtureFile -Path $oldB -Size 2048 -WriteTimeUtc $oldTime
    New-FixtureFile -Path $newKeep -Size 777 -WriteTimeUtc $newTime
    [IO.File]::SetAttributes($oldB, [IO.FileAttributes]::ReadOnly)

    $env:LOCALAPPDATA = $fakeLocal
    $env:APPDATA = $fakeRoaming
    $envWasChanged = $true

    & $psExe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $scriptsDir 'scan-c-drive.ps1') -OutputDirectory $reportDir | Out-Null
    Check-Equal -Actual $LASTEXITCODE -Expected 0 -Name 'scan process exits 0'
    $scanPath = Join-Path $reportDir 'scan.json'
    Check -Condition ([IO.File]::Exists($scanPath)) -Name 'scan.json written'
    $scan = Read-JsonFile -Path $scanPath
    Check -Condition ($null -eq $scan.Inventory) -Name 'default fast scan skips optional inventory'
    $candidate = @($scan.Candidates | Where-Object { $_.Id -eq 'user-temp' })
    Check-Equal -Actual $candidate.Count -Expected 1 -Name 'fake user-temp candidate exists'
    if ($candidate.Count -eq 1) {
        $ut = $candidate[0]
        Check-Equal -Actual $ut.EligibleFiles -Expected 2 -Name 'fake temp eligible files (old only)'
        Check-Equal -Actual $ut.EligibleBytes -Expected 3072 -Name 'fake temp eligible bytes'
        Check-Equal -Actual $ut.TotalFiles -Expected 3 -Name 'fake temp total files'
        Check -Condition (@($ut.Roots) -contains $fakeTemp) -Name 'fake temp root was resolved from overridden env'
    }
    Check -Condition ([IO.File]::Exists($oldA) -and [IO.File]::Exists($oldB) -and [IO.File]::Exists($newKeep)) -Name 'scan did not delete anything'

    $planPath = Join-Path $reportDir 'e2e-plan.json'
    & $psExe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $scriptsDir 'new-cleanup-plan.ps1') -ScanJson $scanPath -ItemIds 'user-temp' -OutputPath $planPath -UserConfirmed | Out-Null
    Check-Equal -Actual $LASTEXITCODE -Expected 0 -Name 'plan creation exits 0'
    Check -Condition ([IO.File]::Exists($planPath)) -Name 'plan exists'

    & $psExe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $scriptsDir 'invoke-cleanup.ps1') -PlanPath $planPath | Out-Null
    Check-Equal -Actual $LASTEXITCODE -Expected 0 -Name 'preview exits 0'
    $previewJson = @(Get-ChildItem -LiteralPath $reportDir -Filter 'cleanup-preview-*.json' | Sort-Object LastWriteTime | Select-Object -Last 1)
    Check-Equal -Actual $previewJson.Count -Expected 1 -Name 'preview JSON written'
    if ($previewJson.Count -eq 1) {
        $pv = Read-JsonFile -Path $previewJson[0].FullName
        Check-Equal -Actual $pv.Mode -Expected 'preview' -Name 'preview mode recorded'
        Check-Equal -Actual $pv.Summary.TotalDeletedFiles -Expected 0 -Name 'preview reports zero deleted files'
        Check-Equal -Actual $pv.Items[0].Status -Expected 'preview' -Name 'preview item status'
        Check-Equal -Actual $pv.Items[0].EligibleBytes -Expected 3072 -Name 'preview eligible bytes'
    }
    Check -Condition ([IO.File]::Exists($oldA) -and [IO.File]::Exists($oldB) -and [IO.File]::Exists($newKeep)) -Name 'preview did not delete anything'

    & $psExe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $scriptsDir 'invoke-cleanup.ps1') -PlanPath $planPath -ConfirmClean | Out-Null
    Check-Equal -Actual $LASTEXITCODE -Expected 0 -Name 'confirmed cleanup exits 0'
    $resultJson = @(Get-ChildItem -LiteralPath $reportDir -Filter 'cleanup-result-*.json' | Sort-Object LastWriteTime | Select-Object -Last 1)
    Check-Equal -Actual $resultJson.Count -Expected 1 -Name 'cleanup result JSON written'
    if ($resultJson.Count -eq 1) {
        $rr = Read-JsonFile -Path $resultJson[0].FullName
        Check-Equal -Actual $rr.Mode -Expected 'clean' -Name 'clean mode recorded'
        Check-Equal -Actual $rr.Summary.TotalDeletedFiles -Expected 2 -Name 'cleanup deleted exactly two old files'
        Check-Equal -Actual $rr.Summary.TotalDeletedBytes -Expected 3072 -Name 'cleanup deleted logical bytes'
        Check-Equal -Actual $rr.Summary.TotalFailedFiles -Expected 0 -Name 'cleanup has zero failures'
        Check-Equal -Actual $rr.Items[0].Status -Expected 'cleaned' -Name 'cleanup item status cleaned'
        Check-Equal -Actual $rr.Items[0].DeletedFiles -Expected 2 -Name 'item deleted file count'
        Check -Condition ($null -ne $rr.Summary.FreeBytesBefore -and $null -ne $rr.Summary.FreeBytesAfter -and $null -ne $rr.Summary.FreeBytesDelta) -Name 'volume readings recorded'
    }
    Check -Condition ((-not [IO.File]::Exists($oldA)) -and (-not [IO.File]::Exists($oldB))) -Name 'eligible old files (normal and read-only) were deleted'
    Check -Condition ([IO.File]::Exists($newKeep)) -Name 'recent file was preserved'
    Check -Condition ([IO.Directory]::Exists((Split-Path -Parent $oldB))) -Name 'directories were not removed'

    & $psExe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $scriptsDir 'invoke-cleanup.ps1') -PlanPath $planPath | Out-Null
    Check-Equal -Actual $LASTEXITCODE -Expected 0 -Name 'second preview exits 0'
    $previewJson2 = @(Get-ChildItem -LiteralPath $reportDir -Filter 'cleanup-preview-*.json' | Sort-Object LastWriteTime | Select-Object -Last 1)
    if ($previewJson2.Count -eq 1) {
        $pv2 = Read-JsonFile -Path $previewJson2[0].FullName
        Check-Equal -Actual $pv2.Items[0].Status -Expected 'skipped-no-eligible' -Name 'second preview sees no eligible files'
    }
}
catch {
    $script:failed++
    Write-Host ("FAIL  unexpected test error: " + $_.Exception.Message)
    Write-Host $_.ScriptStackTrace
}
finally {
    if ($envWasChanged) {
        $env:LOCALAPPDATA = $oldLocal
        $env:APPDATA = $oldRoaming
    }
    if ([IO.Directory]::Exists($sandbox)) {
        $resolved = [IO.Path]::GetFullPath($sandbox)
        $leaf = Split-Path -Leaf $resolved
        $parentPath = [IO.Path]::GetFullPath((Split-Path -Parent $resolved)).TrimEnd('\')
        $expectedParent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
        if ($leaf.StartsWith($tempLeafPrefix, [StringComparison]::OrdinalIgnoreCase) -and $parentPath.Equals($expectedParent, [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $resolved -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

Write-Host ''
Write-Host ("Passed: " + $passed + "  Failed: " + $failed)
if ($failed -gt 0) { exit 1 }
Write-Host 'END-TO-END TEST PASSED'
