[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$PlanPath,
    [switch]$ConfirmClean,
    [string]$LogDirectory
)

# Executes an explicitly approved plan. Without -ConfirmClean this is a
# read-only preview. All deletion roots come from the built-in allowlist; plan
# files only select item IDs. Paths, sizes, or commands in a plan are never
# executed.
Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '_lib.ps1')

$planPath = Resolve-ExistingPath -Path $PlanPath
$plan = Read-JsonFile -Path $planPath
if ($null -eq $plan -or $null -eq $plan.PSObject.Properties['SchemaVersion'] -or $plan.SchemaVersion -ne 1 -or
    $null -eq $plan.PSObject.Properties['Kind'] -or $plan.Kind -ne 'windows-c-drive-cleanup-plan') {
    throw "Not a supported cleanup plan: $planPath"
}
if ($null -eq $plan.PSObject.Properties['UserConfirmed'] -or -not [bool]$plan.UserConfirmed) {
    throw 'Plan is not marked UserConfirmed; create it with New-CleanupPlan.ps1 only after the user explicitly approved the exact items.'
}
if ($null -eq $plan.PSObject.Properties['Items'] -or @($plan.Items).Count -eq 0) {
    throw 'The plan contains no selected items.'
}
if ($null -eq $plan.PSObject.Properties['MinimumAgeDays']) {
    throw 'The plan is missing MinimumAgeDays.'
}
$minimumAgeDays = [int]$plan.MinimumAgeDays
if ($minimumAgeDays -lt 1 -or $minimumAgeDays -gt 3650) {
    throw "The plan has an invalid MinimumAgeDays value: $minimumAgeDays"
}
$acceptCaution = $false
if ($null -ne $plan.PSObject.Properties['AcceptCaution']) { $acceptCaution = [bool]$plan.AcceptCaution }

$planDir = Split-Path -Parent $planPath
if ([string]::IsNullOrWhiteSpace($LogDirectory)) {
    $LogDirectory = $planDir
} else {
    $LogDirectory = Resolve-OutputPath -Path $LogDirectory
}
if (-not [IO.Directory]::Exists($LogDirectory)) { [void][IO.Directory]::CreateDirectory($LogDirectory) }

$mode = if ($ConfirmClean) { 'clean' } else { 'preview' }
$startedLocal = Get-Date
$startedUtc = [DateTime]::UtcNow
$cutoffUtc = $startedUtc.AddDays(-$minimumAgeDays)
$isAdmin = Test-IsAdministrator
$volumeBefore = Get-SystemVolumeInfo
if ($null -eq $volumeBefore) { throw "Cannot read volume information for system drive '$env:SystemDrive'." }

$catalogById = @{}
foreach ($t in @(Get-CleanupCatalog)) { $catalogById[[string]$t.Id] = $t }

$results = New-Object 'System.Collections.Generic.List[object]'
$seen = @{}
$totalDeletedFiles = [long]0
$totalDeletedBytes = [long]0
$totalFailedFiles = [long]0
$totalFailedBytes = [long]0

foreach ($planned in @($plan.Items)) {
    if ($null -eq $planned -or $null -eq $planned.PSObject.Properties['Id']) {
        throw 'A plan item is missing its Id.'
    }
    $id = [string]$planned.Id
    $key = $id.ToLowerInvariant()
    if ($seen.ContainsKey($key)) { throw "Duplicate plan item: $id" }
    $seen[$key] = $true
    if (-not $catalogById.ContainsKey($id)) {
        throw "Plan item '$id' is not in the built-in allowlist. Refusing to continue."
    }
    $target = $catalogById[$id]
    if (@('safe', 'caution') -notcontains [string]$target.Tier) {
        throw "Plan item '$id' has a non-executable tier '$($target.Tier)'."
    }
    if ([string]$target.Tier -eq 'caution' -and -not $acceptCaution) {
        throw "Plan item '$id' is a caution item but the plan does not record the required AcceptCaution acknowledgement."
    }

    $base = [ordered]@{
        Id = $id
        Title = [string]$target.Title
        Tier = [string]$target.Tier
        Status = ''
        EligibleFiles = [long]0
        EligibleBytes = [long]0
        DeletedFiles = [long]0
        DeletedBytes = [long]0
        FailedFiles = [long]0
        FailedBytes = [long]0
        EnumerationErrors = [int]0
        ReparseSkipped = [int]0
        ErrorSamples = @()
        FreeBeforeBytes = $null
        FreeAfterBytes = $null
    }
    $result = [pscustomobject]$base

    $resolution = Resolve-TargetRoots -Target $target
    $roots = @($resolution.Roots)
    if ($roots.Count -eq 0) {
        $result.Status = 'skipped-no-roots'
        [void]$results.Add($result)
        continue
    }
    if ([bool]$target.RequiresAdmin -and -not $isAdmin) {
        $result.Status = 'skipped-needs-admin'
        [void]$results.Add($result)
        continue
    }
    if (@($target.ProcessNames).Count -gt 0) {
        $running = @(Get-RunningProcessNames -Names $target.ProcessNames)
        if ($running.Count -gt 0) {
            $result.Status = 'skipped-process-running'
            [void]$results.Add($result)
            continue
        }
    }

    $freeBeforeItem = $null
    try { $freeBeforeItem = [long](Get-SystemVolumeInfo).FreeBytes } catch { }
    $result.FreeBeforeBytes = $freeBeforeItem

    if ($ConfirmClean) {
        $errorSamples = New-Object 'System.Collections.Generic.List[object]'
        $eligibleFiles = [long]0
        $eligibleBytes = [long]0
        $deletedFiles = [long]0
        $deletedBytes = [long]0
        $failedFiles = [long]0
        $failedBytes = [long]0
        $enumErrors = [int]0
        $reparseSkipped = [int]0
        foreach ($root in $roots) {
            $r = Remove-EligibleFiles -Root $root -CutoffUtc $cutoffUtc -MaxErrorSamples 20
            $eligibleFiles += [long]$r.EligibleFiles
            $eligibleBytes += [long]$r.EligibleBytes
            $deletedFiles += [long]$r.DeletedFiles
            $deletedBytes += [long]$r.DeletedBytes
            $failedFiles += [long]$r.FailedFiles
            $failedBytes += [long]$r.FailedBytes
            $enumErrors += [int]$r.EnumerationErrors
            $reparseSkipped += [int]$r.ReparseSkipped
            foreach ($sample in @($r.ErrorSamples)) {
                if ($errorSamples.Count -lt 30) { [void]$errorSamples.Add($sample) }
            }
        }
        $result.EligibleFiles = $eligibleFiles
        $result.EligibleBytes = $eligibleBytes
        $result.DeletedFiles = $deletedFiles
        $result.DeletedBytes = $deletedBytes
        $result.FailedFiles = $failedFiles
        $result.FailedBytes = $failedBytes
        $result.EnumerationErrors = $enumErrors
        $result.ReparseSkipped = $reparseSkipped
        $result.ErrorSamples = @($errorSamples.ToArray())
        $freeAfterItem = $null
        try { $freeAfterItem = [long](Get-SystemVolumeInfo).FreeBytes } catch { }
        $result.FreeAfterBytes = $freeAfterItem
        if ($deletedFiles -gt 0) {
            if ($failedFiles -gt 0 -or $enumErrors -gt 0) { $result.Status = 'partial' } else { $result.Status = 'cleaned' }
        } elseif ($eligibleFiles -eq 0 -and $enumErrors -eq 0) {
            $result.Status = 'skipped-no-eligible'
        } else {
            $result.Status = 'failed'
        }
        $totalDeletedFiles += $deletedFiles
        $totalDeletedBytes += $deletedBytes
        $totalFailedFiles += $failedFiles
        $totalFailedBytes += $failedBytes
    } else {
        $eligibleFiles = [long]0
        $eligibleBytes = [long]0
        $enumErrors = [int]0
        $reparseSkipped = [int]0
        foreach ($root in $roots) {
            $m = Measure-DirectoryTree -Path $root -CountEligible -CutoffUtc $cutoffUtc
            $eligibleFiles += [long]$m.EligibleFiles
            $eligibleBytes += [long]$m.EligibleBytes
            $enumErrors += [int]$m.Errors
            $reparseSkipped += [int]$m.ReparseSkipped
        }
        $result.EligibleFiles = $eligibleFiles
        $result.EligibleBytes = $eligibleBytes
        $result.EnumerationErrors = $enumErrors
        $result.ReparseSkipped = $reparseSkipped
        $result.Status = if ($eligibleFiles -gt 0) { 'preview' } else { 'skipped-no-eligible' }
    }
    [void]$results.Add($result)
}

$completedLocal = Get-Date
$completedUtc = [DateTime]::UtcNow
$volumeAfter = Get-SystemVolumeInfo
$freeBefore = [long]$volumeBefore.FreeBytes
$freeAfter = $null
if ($null -ne $volumeAfter) { $freeAfter = [long]$volumeAfter.FreeBytes }
$freeDelta = $null
if ($null -ne $freeAfter) { $freeDelta = [long]($freeAfter - $freeBefore) }

$resultArray = @($results.ToArray())
$cleanedCount = @($resultArray | Where-Object { $_.Status -eq 'cleaned' -or $_.Status -eq 'partial' }).Count
$previewCount = @($resultArray | Where-Object { $_.Status -eq 'preview' }).Count
$skippedCount = @($resultArray | Where-Object { $_.Status -like 'skipped-*' }).Count

$summary = [pscustomobject]@{
    Mode = $mode
    ItemCount = $resultArray.Count
    CleanedOrPartialItems = $cleanedCount
    PreviewItems = $previewCount
    SkippedItems = $skippedCount
    TotalDeletedFiles = $totalDeletedFiles
    TotalDeletedBytes = $totalDeletedBytes
    TotalFailedFiles = $totalFailedFiles
    TotalFailedBytes = $totalFailedBytes
    FreeBytesBefore = $freeBefore
    FreeBytesAfter = $freeAfter
    FreeBytesDelta = $freeDelta
}

$output = [pscustomobject]@{
    SchemaVersion = 1
    Kind = 'windows-c-drive-cleanup-result'
    Mode = $mode
    ConfirmClean = [bool]$ConfirmClean
    PlanPath = $planPath
    ScanId = [string]$plan.ScanId
    StartedAt = $startedLocal.ToString('o')
    CompletedAt = $completedLocal.ToString('o')
    IsAdministrator = $isAdmin
    MinimumAgeDays = $minimumAgeDays
    Summary = $summary
    Items = $resultArray
}

# --- Console + saved result report ------------------------------------------
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + ([Guid]::NewGuid().ToString('N').Substring(0, 4))
$baseName = if ($ConfirmClean) { 'cleanup-result-' + $stamp } else { 'cleanup-preview-' + $stamp }
$jsonPath = Join-Path $LogDirectory ($baseName + '.json')
$mdPath = Join-Path $LogDirectory ($baseName + '.md')
Write-JsonFile -Path $jsonPath -Object $output

$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add("# C 盘清理结果 — " + $(if ($ConfirmClean) { '实际执行' } else { '仅预览，未删除任何内容' })) | Out-Null
$lines.Add('') | Out-Null
$lines.Add("- **模式**：$(if ($ConfirmClean) { '实际执行（-ConfirmClean）' } else { '默认预览（未传 -ConfirmClean）' })") | Out-Null
$lines.Add("- **计划**：$planPath") | Out-Null
$lines.Add("- **扫描编号**：$($plan.ScanId)") | Out-Null
$lines.Add("- **开始时间**：$($startedLocal.ToString('yyyy-MM-dd HH:mm:ss zzz'))") | Out-Null
$lines.Add("- **管理员权限**：$(if ($isAdmin) { '是' } else { '否' })") | Out-Null
$lines.Add("- **年龄阈值**：$minimumAgeDays 天") | Out-Null
$lines.Add('') | Out-Null
$lines.Add('## 汇总') | Out-Null
$lines.Add('') | Out-Null
$lines.Add('| 指标 | 数值 |') | Out-Null
$lines.Add('|---|---:|') | Out-Null
$beforeLabel = if ($ConfirmClean) { '清理前 C 盘可用' } else { '预览开始时 C 盘可用' }
$afterLabel = if ($ConfirmClean) { '清理后 C 盘可用' } else { '预览结束时 C 盘可用' }
$lines.Add("| $beforeLabel | $(Format-ByteSize $freeBefore) |") | Out-Null
$lines.Add("| $afterLabel | $(Format-ByteSize $freeAfter) |") | Out-Null
$lines.Add("| 期间可用空间实测变化 | $(if ($null -eq $freeDelta) { '—' } else { $d = Format-ByteSize $freeDelta; if ($freeDelta -gt 0) { '+' + $d } else { $d } }) |") | Out-Null
$lines.Add("| 实际删除文件数 | $totalDeletedFiles |") | Out-Null
$lines.Add("| 删除文件逻辑大小合计 | $(Format-ByteSize $totalDeletedBytes) |") | Out-Null
$lines.Add("| 删除失败 / 枚举错误文件数 | $totalFailedFiles |") | Out-Null
$lines.Add('') | Out-Null
$lines.Add('> 「删除文件逻辑大小合计」是成功删除文件的 Length 之和；「可用空间实测变化」来自 DriveInfo，期间可能受 Windows 更新、缓存重建或其他程序写入影响，二者不必相等。') | Out-Null
$lines.Add('') | Out-Null
$lines.Add('## 分项结果') | Out-Null
$lines.Add('') | Out-Null
$lines.Add('| ID | 项目 | 状态 | 符合条件文件 | 已删除 | 失败 | 说明 |') | Out-Null
$lines.Add('|---|---|---|---:|---|---:|---|') | Out-Null
foreach ($r in $resultArray) {
    $note = ''
    switch ($r.Status) {
        'cleaned' { $note = '清理完成。' }
        'partial' { $note = '已删除部分文件；其余可能被占用、权限不足或枚举受限，详见 JSON 的 ErrorSamples。' }
        'failed' { $note = '没有成功删除；可能全部被占用或无权限，详见 JSON 的 ErrorSamples。' }
        'preview' { $note = '仅预览，没有删除。' }
        'skipped-needs-admin' { $note = '需管理员权限；本次未尝试删除。可在提升的 PowerShell 中重试同一计划。' }
        'skipped-process-running' { $note = '相关应用正在运行；请完全退出后重试同一计划。' }
        'skipped-no-eligible' { $note = '没有达到年龄阈值且可读的文件。' }
        'skipped-no-roots' { $note = '白名单目录不存在或不可用。' }
        default { $note = '' }
    }
    $lines.Add("| ``$($r.Id)`` | $(ConvertTo-MarkdownText $r.Title) | $(Get-CleanupStatusLabel $r.Status) | $(Format-ByteSize $r.EligibleBytes) / $($r.EligibleFiles) | $(Format-ByteSize $r.DeletedBytes) / $($r.DeletedFiles) | $($r.FailedFiles) | $note |") | Out-Null
}
$lines.Add('') | Out-Null
$lines.Add('## 下一步') | Out-Null
$lines.Add('') | Out-Null
if (-not $ConfirmClean) {
    $lines.Add('这只是预览，未删除任何文件。只有用户明确同意后，助手才可以对同一计划传入 `-ConfirmClean` 执行。') | Out-Null
} else {
    $lines.Add('建议重新运行快速扫描或查看「清理后可用空间」，核对剩余候选与用户数据是否正常。被跳过的管理员目标可在提升的 PowerShell 中重试同一计划。') | Out-Null
}
$lines.Add('如果 `-ConfirmClean` 成功，脚本也不会自动清理管理员系统任务（休眠、虚拟内存、WinSxS、还原点等）；这些需另行明确同意并参考 `references/manual-cleanup.md`。') | Out-Null
$lines.Add('') | Out-Null
$lines.Add("- **结果数据**：$jsonPath") | Out-Null
Write-Utf8TextFile -Path $mdPath -Text ($lines -join "`n")

Write-Output ("Mode: " + $mode)
Write-Output ("ResultData: " + $jsonPath)
Write-Output ("ResultReport: " + $mdPath)
Write-Output ("Summary: cleanedItems=" + $cleanedCount + " previewItems=" + $previewCount + " skippedItems=" + $skippedCount + " deletedFiles=" + $totalDeletedFiles + " deletedBytes=" + $totalDeletedBytes + " failedFiles=" + $totalFailedFiles)
Write-Output ("FreeBytes: " + $freeBefore + " -> " + $freeAfter + " (delta " + $freeDelta + ")")
if (-not $ConfirmClean) { Write-Output 'PREVIEW ONLY: no files were deleted. Re-run with -ConfirmClean only after explicit user approval.' }
