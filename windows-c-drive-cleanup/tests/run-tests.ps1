Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'

$skillRoot = Split-Path -Parent $PSScriptRoot
$scriptsDir = Join-Path $skillRoot 'scripts'
. (Join-Path $scriptsDir '_lib.ps1')

$script:Passed = 0
$script:Failed = 0

function Assert-True {
    param([bool]$Condition, [string]$Name)
    if ($Condition) {
        $script:Passed++
        Write-Host ("PASS  " + $Name)
    } else {
        $script:Failed++
        Write-Host ("FAIL  " + $Name)
    }
}

function Assert-Equal {
    param($Actual, $Expected, [string]$Name)
    $ok = ($Actual -eq $Expected)
    Assert-True -Condition $ok -Name ($Name + " (expected=$Expected actual=$Actual)")
}

function New-FixtureFile {
    param([string]$Path, [int]$Size, [Nullable[DateTime]]$WriteTimeUtc)
    $parent = Split-Path -Parent $Path
    if ($parent -and -not [IO.Directory]::Exists($parent)) { [void][IO.Directory]::CreateDirectory($parent) }
    [IO.File]::WriteAllText($Path, ('x' * $Size))
    if ($null -ne $WriteTimeUtc) { (Get-Item -LiteralPath $Path).LastWriteTimeUtc = $WriteTimeUtc }
}

Write-Host '== Syntax and encoding =='
$allPs1 = @(Get-ChildItem -LiteralPath $scriptsDir -Filter *.ps1) + @(Get-Item -LiteralPath $PSCommandPath)
foreach ($file in $allPs1) {
    $tokens = $null
    $parseErrors = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile($file.FullName, [ref]$tokens, [ref]$parseErrors)
    Assert-True -Condition ($parseErrors.Count -eq 0) -Name ("parses: " + $file.Name)
    $bytes = [IO.File]::ReadAllBytes($file.FullName)
    $hasBom = ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
    Assert-True -Condition $hasBom -Name ("UTF-8 BOM (PowerShell 5.1 safe): " + $file.Name)
}

Write-Host '== Catalog =='
$catalog = @(Get-CleanupCatalog)
Assert-True -Condition ($catalog.Count -ge 10) -Name 'catalog has targets'
$ids = @()
foreach ($t in $catalog) {
    $ids += $t.Id
    Assert-True -Condition ($t.Id -match '^[a-z0-9]+(?:-[a-z0-9]+)*$') -Name ("kebab id: " + $t.Id)
    Assert-True -Condition (@('safe', 'caution') -contains $t.Tier) -Name ("allowed tier: " + $t.Id)
    Assert-True -Condition (@($t.RootPatterns).Count -gt 0) -Name ("has roots: " + $t.Id)
    Assert-True -Condition (-not [string]::IsNullOrWhiteSpace($t.Title)) -Name ("has title: " + $t.Id)
}
Assert-Equal -Actual (($ids | Select-Object -Unique).Count) -Expected $catalog.Count -Name 'catalog IDs are unique'

Write-Host '== AI cache target guardrails =='
$aiTargets = @($catalog | Where-Object { $_.Category -eq 'AI 工具缓存' })
Assert-Equal -Actual $aiTargets.Count -Expected 11 -Name 'AI cache targets present'
Assert-Equal -Actual (@($aiTargets | Where-Object { $_.Tier -ne 'caution' }).Count) -Expected 0 -Name 'AI cache targets are caution-tier'
$forbiddenAiPath = '\\sessions(\\|$)|\\memories(\\|$)|\\projects(\\|$)|\\backups(\\|$)|\\worktrees(\\|$)|\\extensions(\\|$)|\\skills(\\|$)|\\plugins(\\|$)|\\attachments(\\|$)|\\storages(\\|$)|\\auth(\\|$)|\\credentials(\\|$)|\\settings(\\|$)'
$unsafeAiRoots = @()
foreach ($t in $aiTargets) {
    foreach ($p in @($t.RootPatterns)) {
        if ($p -match $forbiddenAiPath) { $unsafeAiRoots += ($t.Id + ':' + $p) }
    }
}
Assert-Equal -Actual $unsafeAiRoots.Count -Expected 0 -Name 'AI cache roots exclude user-data/settings paths'
$codexTarget = @($aiTargets | Where-Object { $_.Id -eq 'ai-codex-cache' })[0]
Assert-True -Condition (@($codexTarget.RootPatterns | Where-Object { $_ -match 'codex-primary-runtime\.previous-\*$' }).Count -eq 1) -Name 'Codex only matches previous runtime directories'

Write-Host '== Byte formatting =='
Assert-Equal -Actual (Format-ByteSize 0) -Expected '0 B' -Name 'zero bytes'
Assert-True -Condition ((Format-ByteSize 1536) -match 'KB') -Name 'kilobytes formatting'
Assert-True -Condition ((Format-ByteSize (-1GB)) -like '-1.00 GB') -Name 'negative size formatting'
Assert-Equal -Actual (Format-ByteSize $null) -Expected '—' -Name 'null size formatting'

Write-Host '== Path guard =='
Assert-True -Condition ($null -ne (Get-CleanupRootProblem -Path 'C:\')) -Name 'reject drive root'
Assert-True -Condition ($null -ne (Get-CleanupRootProblem -Path $env:SystemRoot)) -Name 'reject Windows directory itself'
Assert-True -Condition ($null -ne (Get-CleanupRootProblem -Path (Join-Path $env:SystemRoot 'System32'))) -Name 'reject System32'
Assert-True -Condition ($null -ne (Get-CleanupRootProblem -Path $env:USERPROFILE)) -Name 'reject the whole user profile'
Assert-True -Condition ($null -ne (Get-CleanupRootProblem -Path $env:LOCALAPPDATA)) -Name 'reject the whole LocalAppData'
Assert-True -Condition ($null -ne (Get-CleanupRootProblem -Path (Join-Path $env:TEMP 'definitely-missing-xyz'))) -Name 'reject missing directory'

$tempLeafPrefix = 'windows-c-drive-cleanup-unit-'
$sandbox = Join-Path ([IO.Path]::GetTempPath()) ($tempLeafPrefix + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($sandbox)
$linkPath = $null
$lockStream = $null
try {
    Write-Host '== Fixture tree measurement (junction must not be followed) =='
    $tree = Join-Path $sandbox 'tree'
    $outside = Join-Path $sandbox 'outside'
    [void][IO.Directory]::CreateDirectory($tree)
    [void][IO.Directory]::CreateDirectory($outside)
    $old = [DateTime]::UtcNow.AddDays(-10)
    $new = [DateTime]::UtcNow.AddHours(-1)
    $cutoff = [DateTime]::UtcNow.AddDays(-7)
    New-FixtureFile -Path (Join-Path $tree 'sub\old.txt') -Size 1000 -WriteTimeUtc $old
    New-FixtureFile -Path (Join-Path $tree 'new.txt') -Size 2000 -WriteTimeUtc $new
    New-FixtureFile -Path (Join-Path $outside 'only-through-junction.txt') -Size 5000 -WriteTimeUtc $old
    $linkPath = Join-Path $tree 'link-to-outside'
    & cmd.exe /c mklink /J $linkPath $outside | Out-Null
    Assert-Equal -Actual $LASTEXITCODE -Expected 0 -Name 'fixture junction created'
    $measured = Measure-DirectoryTree -Path $tree -CountEligible -CutoffUtc $cutoff
    Assert-Equal -Actual $measured.TotalFiles -Expected 2 -Name 'measure excludes junction contents'
    Assert-Equal -Actual $measured.TotalBytes -Expected 3000 -Name 'measure total excludes junction bytes'
    Assert-Equal -Actual $measured.EligibleFiles -Expected 1 -Name 'measure eligible excludes recent file'
    Assert-Equal -Actual $measured.EligibleBytes -Expected 1000 -Name 'measure eligible bytes'
    Assert-True -Condition ($measured.ReparseSkipped -ge 1) -Name 'measure reports a skipped reparse point'
    Assert-True -Condition ($null -eq (Get-CleanupRootProblem -Path $tree)) -Name 'ordinary workspace fixture is a valid root'

    Write-Host '== Fixture deletion =='
    $delTree = Join-Path $sandbox 'delete-tree'
    $oldA = Join-Path $delTree 'a-old.txt'
    $oldReadonly = Join-Path $delTree 'nested\b-old-readonly.txt'
    $oldLocked = Join-Path $delTree 'c-old-locked.txt'
    $newKeep = Join-Path $delTree 'd-new.txt'
    New-FixtureFile -Path $oldA -Size 100 -WriteTimeUtc $old
    New-FixtureFile -Path $oldReadonly -Size 200 -WriteTimeUtc $old
    New-FixtureFile -Path $oldLocked -Size 400 -WriteTimeUtc $old
    New-FixtureFile -Path $newKeep -Size 300 -WriteTimeUtc $new
    [IO.File]::SetAttributes($oldReadonly, [IO.FileAttributes]::ReadOnly)
    $lockStream = [IO.File]::Open($oldLocked, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
    $deleted = Remove-EligibleFiles -Root $delTree -CutoffUtc $cutoff -MaxErrorSamples 5
    Assert-Equal -Actual $deleted.EligibleFiles -Expected 3 -Name 'delete eligible count'
    Assert-Equal -Actual $deleted.EligibleBytes -Expected 700 -Name 'delete eligible bytes'
    Assert-Equal -Actual $deleted.DeletedFiles -Expected 2 -Name 'delete includes normal and read-only old files'
    Assert-Equal -Actual $deleted.DeletedBytes -Expected 300 -Name 'deleted bytes'
    Assert-Equal -Actual $deleted.FailedFiles -Expected 1 -Name 'locked file reported as failed'
    Assert-Equal -Actual $deleted.FailedBytes -Expected 400 -Name 'failed bytes counted'
    Assert-True -Condition (-not [IO.File]::Exists($oldA)) -Name 'old file deleted'
    Assert-True -Condition (-not [IO.File]::Exists($oldReadonly)) -Name 'old read-only file deleted'
    Assert-True -Condition ([IO.File]::Exists($newKeep)) -Name 'recent file preserved'
    Assert-True -Condition ([IO.File]::Exists($oldLocked)) -Name 'locked file left in place'
    Assert-True -Condition ([IO.Directory]::Exists((Split-Path -Parent $oldReadonly))) -Name 'directories are not deleted'
    Assert-True -Condition ($deleted.ErrorSamples.Count -ge 1) -Name 'failure samples recorded'

    Write-Host '== Plan gates =='
    # Expected-failure child processes write to stderr; do not let Windows
    # PowerShell turn that into a terminating NativeCommandError.
    $ErrorActionPreference = 'Continue'
    $fakeScan = [pscustomobject]@{
        SchemaVersion = 1
        Kind = 'windows-c-drive-cleanup-scan'
        ScanId = 'TEST-SCAN-001'
        CreatedAt = (Get-Date).ToString('o')
        MinimumAgeDays = 7
        IsAdministrator = $false
        Candidates = @(
            [pscustomobject]@{ Id = 'user-temp'; Title = 'Fake safe'; Tier = 'safe'; EligibleBytes = 1234; EligibleFiles = 2; RequiresAdmin = $false; ProcessesRunning = @() },
            [pscustomobject]@{ Id = 'chrome-cache'; Title = 'Fake caution'; Tier = 'caution'; EligibleBytes = 5678; EligibleFiles = 3; RequiresAdmin = $false; ProcessesRunning = @() },
            [pscustomobject]@{ Id = 'empty-safe'; Title = 'Fake empty'; Tier = 'safe'; EligibleBytes = 0; EligibleFiles = 0; RequiresAdmin = $false; ProcessesRunning = @() }
        )
    }
    $fakeScanPath = Join-Path $sandbox 'fake-scan.json'
    Write-JsonFile -Path $fakeScanPath -Object $fakeScan
    $planScript = Join-Path $scriptsDir 'new-cleanup-plan.ps1'
    $psExe = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
    $safePlan = Join-Path $sandbox 'safe-plan.json'
    $cautionPlan = Join-Path $sandbox 'caution-plan.json'
    $blockedPlan = Join-Path $sandbox 'blocked-plan.json'
    $noConfirmPlan = Join-Path $sandbox 'no-confirm-plan.json'
    $emptyPlan = Join-Path $sandbox 'empty-plan.json'

    $null = & $psExe -NoProfile -ExecutionPolicy Bypass -File $planScript -ScanJson $fakeScanPath -ItemIds 'user-temp,empty-safe' -OutputPath $blockedPlan -UserConfirmed 2>$null
    Assert-True -Condition ($LASTEXITCODE -ne 0 -and -not [IO.File]::Exists($blockedPlan)) -Name 'zero-byte candidate is refused'

    $null = & $psExe -NoProfile -ExecutionPolicy Bypass -File $planScript -ScanJson $fakeScanPath -ItemIds 'user-temp' -OutputPath $noConfirmPlan 2>$null
    Assert-True -Condition ($LASTEXITCODE -ne 0 -and -not [IO.File]::Exists($noConfirmPlan)) -Name 'plan without UserConfirmed is refused'

    $null = & $psExe -NoProfile -ExecutionPolicy Bypass -File $planScript -ScanJson $fakeScanPath -ItemIds 'user-temp' -OutputPath $emptyPlan 2>$null
    Assert-True -Condition ($LASTEXITCODE -ne 0 -and -not [IO.File]::Exists($emptyPlan)) -Name 'plan with only unconfirmed flag is refused'

    $null = & $psExe -NoProfile -ExecutionPolicy Bypass -File $planScript -ScanJson $fakeScanPath -ItemIds 'chrome-cache' -OutputPath $cautionPlan -UserConfirmed 2>$null
    Assert-True -Condition ($LASTEXITCODE -ne 0 -and -not [IO.File]::Exists($cautionPlan)) -Name 'caution item is refused without AcceptCaution'

    $null = & $psExe -NoProfile -ExecutionPolicy Bypass -File $planScript -ScanJson $fakeScanPath -ItemIds 'user-temp' -OutputPath $safePlan -UserConfirmed
    Assert-Equal -Actual $LASTEXITCODE -Expected 0 -Name 'safe plan succeeds after UserConfirmed'
    Assert-True -Condition ([IO.File]::Exists($safePlan)) -Name 'safe plan file exists'
    $savedPlan = Read-JsonFile -Path $safePlan
    Assert-Equal -Actual $savedPlan.SchemaVersion -Expected 1 -Name 'plan schema version'
    Assert-Equal -Actual $savedPlan.Kind -Expected 'windows-c-drive-cleanup-plan' -Name 'plan kind'
    Assert-Equal -Actual @($savedPlan.Items).Count -Expected 1 -Name 'plan records only selected items'
    Assert-Equal -Actual $savedPlan.Items[0].Id -Expected 'user-temp' -Name 'plan item id'
    Assert-Equal -Actual $savedPlan.MinimumAgeDays -Expected 7 -Name 'plan carries age threshold'
    Assert-True -Condition ([bool]$savedPlan.UserConfirmed) -Name 'plan records confirmation'
    Assert-True -Condition (-not [bool]$savedPlan.AcceptCaution) -Name 'plan without caution keeps flag false'

    $null = & $psExe -NoProfile -ExecutionPolicy Bypass -File $planScript -ScanJson $fakeScanPath -ItemIds 'chrome-cache' -OutputPath $cautionPlan -AcceptCaution -UserConfirmed
    Assert-Equal -Actual $LASTEXITCODE -Expected 0 -Name 'caution plan succeeds with both acknowledgements'
    $savedCautionPlan = Read-JsonFile -Path $cautionPlan
    Assert-True -Condition ([bool]$savedCautionPlan.AcceptCaution) -Name 'caution plan records AcceptCaution'

    $null = & $psExe -NoProfile -ExecutionPolicy Bypass -File $planScript -ScanJson $fakeScanPath -ItemIds 'not-in-scan' -OutputPath (Join-Path $sandbox 'unknown-plan.json') -UserConfirmed 2>$null
    Assert-True -Condition ($LASTEXITCODE -ne 0) -Name 'unknown item id is refused'
}
catch {
    $script:Failed++
    Write-Host ("FAIL  unexpected test error: " + $_.Exception.Message)
    Write-Host $_.ScriptStackTrace
}
finally {
    if ($null -ne $lockStream) { $lockStream.Dispose() }
    if ($null -ne $linkPath -and [IO.Directory]::Exists($linkPath)) {
        [IO.Directory]::Delete($linkPath)
        Assert-True -Condition ([IO.Directory]::Exists((Join-Path $sandbox 'outside'))) -Name 'junction removal leaves outside target intact'
    }
    if ([IO.Directory]::Exists($sandbox)) {
        $resolvedSandbox = [IO.Path]::GetFullPath($sandbox)
        $leaf = Split-Path -Leaf $resolvedSandbox
        $parentPath = [IO.Path]::GetFullPath((Split-Path -Parent $resolvedSandbox)).TrimEnd('\')
        $expectedParent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
        if ($leaf.StartsWith($tempLeafPrefix, [StringComparison]::OrdinalIgnoreCase) -and $parentPath.Equals($expectedParent, [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $resolvedSandbox -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

Write-Host ''
Write-Host ("Passed: " + $script:Passed + "  Failed: " + $script:Failed)
if ($script:Failed -gt 0) { exit 1 }
Write-Host 'ALL TESTS PASSED'
