[CmdletBinding()]
param(
    [string]$OutputDirectory,
    [ValidateRange(1, 3650)][int]$MinimumAgeDays = 7,
    [switch]$Inventory,
    [ValidateRange(1, 100)][int]$TopFileCount = 15,
    [ValidateRange(1, 100000)][int]$LargeFileThresholdMB = 200
)

# Read-only scan for the windows-c-drive-cleanup skill.
# It never deletes, moves, or modifies user data. The only writes are report.md
# and scan.json inside OutputDirectory.
Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot '_lib.ps1')

$startedLocal = Get-Date
$startedUtc = [DateTime]::UtcNow
$isAdmin = Test-IsAdministrator
$driveRoot = Get-SystemDriveRoot

if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path (Get-Location).ProviderPath ('c-drive-cleanup-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
$OutputDirectory = Resolve-OutputPath -Path $OutputDirectory
if (-not [IO.Directory]::Exists($OutputDirectory)) {
    [void][IO.Directory]::CreateDirectory($OutputDirectory)
}

$scanId = 'CDR-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + (Get-Random -Minimum 1000 -Maximum 10000)
$volume = Get-SystemVolumeInfo
if ($null -eq $volume) {
    throw "Cannot read volume information for system drive '$env:SystemDrive'."
}

# --- 1. Whitelist candidates (read-only) ------------------------------------
$warnings = New-Object 'System.Collections.Generic.List[string]'
$candidateList = New-Object 'System.Collections.Generic.List[object]'
foreach ($target in @(Get-CleanupCatalog)) {
    $resolution = Resolve-TargetRoots -Target $target
    foreach ($warning in @($resolution.Warnings)) { [void]$warnings.Add([string]$warning) }
    $roots = @($resolution.Roots)
    if ($roots.Count -eq 0) { continue }
    $measurement = Measure-CleanupTarget -Target $target -Roots $roots -NowUtc $startedUtc -MinimumAgeDays $MinimumAgeDays -IsAdmin $isAdmin
    [void]$candidateList.Add($measurement)
}
$candidates = @($candidateList.ToArray())
$safeCandidates = @($candidates | Where-Object { $_.Tier -eq 'safe' })
$cautionCandidates = @($candidates | Where-Object { $_.Tier -eq 'caution' })
$safeEligibleBytes = [long]0
foreach ($c in $safeCandidates) { $safeEligibleBytes += [long]$c.EligibleBytes }
$cautionEligibleBytes = [long]0
foreach ($c in $cautionCandidates) { $cautionEligibleBytes += [long]$c.EligibleBytes }

# --- 2. Read-only inventory --------------------------------------------------
$inventoryData = $null
if ($Inventory) {
    $stopwatch = [Diagnostics.Stopwatch]::StartNew()
    $topFiles = New-Object 'System.Collections.Generic.List[object]'
    $dirEntries = New-Object 'System.Collections.Generic.List[object]'
    $rootFileEntries = New-Object 'System.Collections.Generic.List[object]'
    $invErrors = [int]0
    $invReparse = [int]0
    $largeFileThresholdBytes = [long]$LargeFileThresholdMB * 1MB
    $rootInfo = New-Object System.IO.DirectoryInfo($driveRoot)
    try {
        foreach ($entry in $rootInfo.EnumerateFileSystemInfos()) {
            try {
                if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                    $invReparse++
                    continue
                }
                if ($entry -is [System.IO.DirectoryInfo]) {
                    $m = Measure-DirectoryTree -Path $entry.FullName -LargeFileThresholdBytes $largeFileThresholdBytes -LargeFileList $topFiles
                    $invErrors += $m.Errors
                    $invReparse += $m.ReparseSkipped
                    [void]$dirEntries.Add([pscustomobject]@{
                        Name = $entry.Name
                        Path = $entry.FullName
                        Bytes = [long]$m.TotalBytes
                        Files = [long]$m.TotalFiles
                        AccessErrors = [int]$m.Errors
                        ReparseSkipped = [int]$m.ReparseSkipped
                    })
                } elseif ($entry -is [System.IO.FileInfo]) {
                    $length = [long]$entry.Length
                    [void]$rootFileEntries.Add([pscustomobject]@{ Name = $entry.Name; Path = $entry.FullName; Bytes = $length })
                    if ($length -ge $largeFileThresholdBytes) {
                        [void]$topFiles.Add([pscustomobject]@{ Path = $entry.FullName; Bytes = $length })
                    }
                }
            } catch {
                $invErrors++
            }
        }
    } catch {
        $invErrors++
    }
    $stopwatch.Stop()
    $sortedDirs = @($dirEntries | Sort-Object -Property Bytes -Descending)
    $sortedRootFiles = @($rootFileEntries | Sort-Object -Property Bytes -Descending)
    $sortedTopFiles = @($topFiles | Sort-Object -Property Bytes -Descending | Select-Object -First $TopFileCount)
    $inventoryData = [pscustomobject]@{
        ElapsedSeconds = [math]::Round($stopwatch.Elapsed.TotalSeconds, 1)
        LargeFileThresholdMB = $LargeFileThresholdMB
        Directories = @($sortedDirs)
        RootFiles = @($sortedRootFiles)
        TopFiles = @($sortedTopFiles)
        AccessErrors = [int]$invErrors
        ReparseSkipped = [int]$invReparse
    }
}

# --- 3. Report-only system opportunities ------------------------------------
$manualFindings = New-Object 'System.Collections.Generic.List[object]'

$sysFileFacts = @(
    @{ Id = 'hiberfil'; Title = '休眠文件'; Name = 'hiberfil.sys'; Hint = '如果不用休眠和快速启动：可在管理员 PowerShell 中用 powercfg /h off 关闭休眠（会删除 hiberfil.sys，也失去休眠/快速启动）。这属于系统设置更改，需单独确认，本技能不会自动执行。' },
    @{ Id = 'pagefile'; Title = '虚拟内存页面文件'; Name = 'pagefile.sys'; Hint = '不要手动删除。若确实需要释放 C 盘，可在「系统属性 → 高级 → 性能 → 虚拟内存」中迁移到其他盘并重启；Windows 也可能因崩溃转储需要保留它。需单独确认。' }
)
foreach ($fact in $sysFileFacts) {
    $p = Join-Path $driveRoot $fact.Name
    try {
        $fi = New-Object System.IO.FileInfo($p)
        if ($fi.Exists) {
            [void]$manualFindings.Add([pscustomobject]@{
                Id = $fact.Id
                Title = $fact.Title
                Bytes = [long]$fi.Length
                Hint = $fact.Hint
            })
        }
    } catch { }
}

$windowsOld = Join-Path $driveRoot 'Windows.old'
if ([IO.Directory]::Exists($windowsOld)) {
    $bytes = $null
    if ($null -ne $inventoryData) {
        $match = @($inventoryData.Directories | Where-Object { $_.Name -ieq 'Windows.old' })
        if ($match.Count -gt 0) { $bytes = [long]$match[0].Bytes }
    }
    [void]$manualFindings.Add([pscustomobject]@{
        Id = 'windows-old'
        Title = '旧版 Windows 备份（Windows.old）'
        Bytes = $bytes
        Hint = '确认不再回滚系统后再删除：用「设置 → 系统 → 存储 → 临时文件」或磁盘清理官方界面。不要直接 Remove-Item，否则可能留下权限和空间异常。'
    })
}

$recycleBin = Join-Path $driveRoot '$Recycle.Bin'
if ([IO.Directory]::Exists($recycleBin)) {
    $bytes = $null
    if ($null -ne $inventoryData) {
        $match = @($inventoryData.Directories | Where-Object { $_.Name -ieq '$Recycle.Bin' })
        if ($match.Count -gt 0) { $bytes = [long]$match[0].Bytes }
    }
    [void]$manualFindings.Add([pscustomobject]@{
        Id = 'recycle-bin'
        Title = '回收站'
        Bytes = $bytes
        Hint = '回收站里是已删除但仍占空间的文件。先在资源管理器确认内容，再由你决定是否清空；清空会永久删除它们，需单独确认。'
    })
}

[void]$manualFindings.Add([pscustomobject]@{
    Id = 'component-store'
    Title = 'WinSxS 组件存储'
    Bytes = $null
    Hint = '禁止手删。只能用 DISM 官方命令：先以管理员运行 Dism /Online /Cleanup-Image /AnalyzeComponentStore 查看，再经单独确认后运行 Dism /Online /Cleanup-Image /StartComponentCleanup。'
})
[void]$manualFindings.Add([pscustomobject]@{
    Id = 'system-restore'
    Title = '系统还原点 / 卷影副本'
    Bytes = $null
    Hint = '在「系统保护」中管理。删除旧还原点会失去相应回滚能力；本技能不自动处理。'
})

$scan = [pscustomobject]@{
    SchemaVersion = 1
    Kind = 'windows-c-drive-cleanup-scan'
    ScanId = $scanId
    CreatedAt = $startedLocal.ToString('o')
    CreatedAtUtc = $startedUtc.ToString('o')
    ComputerName = $env:COMPUTERNAME
    UserName = $env:USERNAME
    IsAdministrator = $isAdmin
    SystemDrive = $env:SystemDrive
    MinimumAgeDays = $MinimumAgeDays
    Volume = $volume
    Candidates = $candidates
    ManualFindings = @($manualFindings.ToArray())
    Inventory = $inventoryData
    ScanWarnings = @($warnings.ToArray())
}

# --- 4. Human-readable report ------------------------------------------------
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# C 盘清理只读扫描报告') | Out-Null
$lines.Add('') | Out-Null
$lines.Add("- **扫描编号**：$scanId") | Out-Null
$lines.Add("- **扫描时间**：$($startedLocal.ToString('yyyy-MM-dd HH:mm:ss zzz'))") | Out-Null
$lines.Add("- **计算机 / 用户**：$env:COMPUTERNAME / $env:USERNAME") | Out-Null
$lines.Add("- **当前权限**：$(if ($isAdmin) { '管理员' } else { '普通用户（未提升）' })") | Out-Null
$lines.Add("- **文件年龄门槛**：只统计最后写入早于 $($startedUtc.AddDays(-$MinimumAgeDays).ToLocalTime().ToString('yyyy-MM-dd HH:mm:ss')) 的文件（阈值 $MinimumAgeDays 天）") | Out-Null
$lines.Add('- **状态**：只读扫描。未删除、未移动、未修改任何用户文件；仅写了本报告和 scan.json。') | Out-Null
$lines.Add('') | Out-Null
$lines.Add('## 一、磁盘概况') | Out-Null
$lines.Add('') | Out-Null
$lines.Add('| 项目 | 数值 |') | Out-Null
$lines.Add('|---|---:|') | Out-Null
$lines.Add("| 文件系统 | $($volume.DriveFormat) |") | Out-Null
$lines.Add("| 总容量 | $(Format-ByteSize $volume.TotalBytes) |") | Out-Null
$lines.Add("| 已用（总容量 − 可用） | $(Format-ByteSize $volume.UsedBytes) |") | Out-Null
$lines.Add("| 当前可用 | $(Format-ByteSize $volume.FreeBytes) |") | Out-Null
$lines.Add('') | Out-Null
if ($cautionCandidates.Count -gt 0 -or $safeCandidates.Count -gt 0) {
    $lines.Add("**摘要**：白名单候选中，安全档预计可清理 $(Format-ByteSize $safeEligibleBytes)（$($safeCandidates.Count) 项），谨慎档预计可清理 $(Format-ByteSize $cautionEligibleBytes)（$($cautionCandidates.Count) 项）。这是按文件逻辑大小估算，不等于清理后可用空间的增量。") | Out-Null
} else {
    $lines.Add('**摘要**：当前没有发现可用的白名单缓存目标。') | Out-Null
}
$lines.Add('') | Out-Null

if ($null -ne $inventoryData) {
    $lines.Add('## 二、空间占用盘点（只读递归统计）') | Out-Null
    $lines.Add('') | Out-Null
    $lines.Add('### 顶层目录（按大小降序）') | Out-Null
    $lines.Add('') | Out-Null
    $lines.Add('| 目录 | 测得大小 | 文件数 | 备注 |') | Out-Null
    $lines.Add('|---|---:|---:|---|') | Out-Null
    $shownDirs = @($inventoryData.Directories | Select-Object -First 18)
    foreach ($d in $shownDirs) {
        $remark = ''
        if ($d.AccessErrors -gt 0) { $remark = "读取错误 $($d.AccessErrors) 次，数值偏低" }
        $lines.Add("| $(ConvertTo-MarkdownText $d.Path) | $(Format-ByteSize $d.Bytes) | $($d.Files) | $remark |") | Out-Null
    }
    $lines.Add('') | Out-Null
    if (@($inventoryData.Directories).Count -gt $shownDirs.Count) {
        $lines.Add("其余 $($inventoryData.Directories.Count - $shownDirs.Count) 个顶层目录见 scan.json。") | Out-Null
        $lines.Add('') | Out-Null
    }
    if (@($inventoryData.RootFiles).Count -gt 0) {
        $lines.Add('### 根目录文件') | Out-Null
        $lines.Add('') | Out-Null
        $lines.Add('| 文件 | 大小 |') | Out-Null
        $lines.Add('|---|---:|') | Out-Null
        foreach ($f in @($inventoryData.RootFiles)) {
            $lines.Add("| $(ConvertTo-MarkdownText $f.Path) | $(Format-ByteSize $f.Bytes) |") | Out-Null
        }
        $lines.Add('') | Out-Null
    }
    if (@($inventoryData.TopFiles).Count -gt 0) {
        $lines.Add("### 大文件 Top $($inventoryData.TopFiles.Count)（阈值 $($inventoryData.LargeFileThresholdMB) MB）") | Out-Null
        $lines.Add('') | Out-Null
        $lines.Add('| 大小 | 路径 |') | Out-Null
        $lines.Add('|---:|---|') | Out-Null
        foreach ($f in @($inventoryData.TopFiles)) {
            $lines.Add("| $(Format-ByteSize $f.Bytes) | $(ConvertTo-MarkdownText $f.Path) |") | Out-Null
        }
        $lines.Add('') | Out-Null
    }
    $lines.Add("盘点耗时 $($inventoryData.ElapsedSeconds) 秒；读取错误累计 $($inventoryData.AccessErrors) 次；跳过的重解析点（junction / 符号链接）$($inventoryData.ReparseSkipped) 个。数值为文件逻辑大小之和，不是 NTFS 实际分配字节；权限受限处可能偏低。") | Out-Null
    $lines.Add('') | Out-Null
} else {
    $lines.Add('## 二、空间占用盘点') | Out-Null
    $lines.Add('') | Out-Null
    $lines.Add('本次是快速扫描（未传 `-Inventory`），未做顶层目录与大文件盘点；白名单缓存候选仍已扫描。要定位“谁占了空间”，可加 `-Inventory` 再扫一次（会遍历更多文件，通常需要数十秒到数分钟）。') | Out-Null
    $lines.Add('') | Out-Null
}

$lines.Add('## 三、白名单清理候选（必须先得到你的明确选择）') | Out-Null
$lines.Add('') | Out-Null
$lines.Add('只有下面带 ID 的项目可以被执行器处理；执行器只认脚本内置的白名单，不接受任意路径。') | Out-Null
$lines.Add('') | Out-Null

function Add-CandidateTable {
    param([string]$Heading, [string]$Intro, [object[]]$Items, [string]$EmptyText)
    $lines.Add("### $Heading") | Out-Null
    $lines.Add('') | Out-Null
    $lines.Add($Intro) | Out-Null
    $lines.Add('') | Out-Null
    if (@($Items).Count -eq 0) {
        $lines.Add($EmptyText) | Out-Null
        $lines.Add('') | Out-Null
        return
    }
    $lines.Add('| ID | 项目 | 本次可清理（估计） | 目录总占用 | 文件数 | 管理员 | 说明 / 代价 |') | Out-Null
    $lines.Add('|---|---|---:|---:|---:|---|---|') | Out-Null
    foreach ($c in $Items) {
        $admin = if ($c.RequiresAdmin) { if ($isAdmin) { '是（已提升）' } else { '是（当前未提升）' } } else { '否' }
        $notes = [string]$c.Description + ' ' + [string]$c.Tradeoff
        if ($c.AccessErrors -gt 0) { $notes += " 读取错误 $($c.AccessErrors) 次，估计偏低。" }
        if (@($c.ProcessesRunning).Count -gt 0) { $notes += " 检测到 $((@($c.ProcessesRunning)) -join ', ') 正在运行；执行时该目标会被跳过，请先关闭。" }
        $lines.Add("| ``$($c.Id)`` | $(ConvertTo-MarkdownText $c.Title) | $(Format-ByteSize $c.EligibleBytes) | $(Format-ByteSize $c.TotalBytes) | $($c.EligibleFiles) | $admin | $(ConvertTo-MarkdownText $notes) |") | Out-Null
    }
    $lines.Add('') | Out-Null
}

Add-CandidateTable -Heading '安全档：临时文件与可重建缓存' -Intro '按当前年龄阈值可清理的估计量如下。安全不代表无需确认；仍然只在用户点名同意后执行。' -Items $safeCandidates -EmptyText '未发现符合条件的安全档候选。'
Add-CandidateTable -Heading '谨慎档：清理后需要重新下载/重建，或必须先关闭应用' -Intro '后果比安全档多，仍然可重建；选择这些项目需要用户明确接受，并在创建计划时标记 `-AcceptCaution`。' -Items $cautionCandidates -EmptyText '未发现符合条件的谨慎档缓存。'

$lines.Add('### 如何选择') | Out-Null
$lines.Add('') | Out-Null
$lines.Add('1. 对助手说出你要清理的 **ID 或项目名**，例如：`user-temp`、`crash-dumps`。一次说清即可；不要用「全都清了」代替逐项确认。') | Out-Null
$lines.Add('2. 如果只想先看报告，不需要做任何操作；本扫描没有改动文件。') | Out-Null
$lines.Add('3. 助手必须在你明确回答后，才创建清理计划；生成计划后执行器默认仍是预览，只有带 `-ConfirmClean` 才会真正删除。') | Out-Null
$lines.Add('') | Out-Null

$lines.Add('## 四、仅报告：不会由本技能自动处理') | Out-Null
$lines.Add('') | Out-Null
$lines.Add('| 项目 | 测得大小 | 说明 |') | Out-Null
$lines.Add('|---|---:|---|') | Out-Null
foreach ($m in @($scan.ManualFindings)) {
    $lines.Add("| $((ConvertTo-MarkdownText $m.Title)) | $(if ($null -eq $m.Bytes) { '—' } else { Format-ByteSize $m.Bytes }) | $(ConvertTo-MarkdownText $m.Hint) |") | Out-Null
}
$lines.Add('') | Out-Null
$lines.Add('更多系统级操作的正确做法和风险见 `references/manual-cleanup.md`。任何管理员操作都必须另行说明并获得明确同意；不要把本报告当作对系统设置的授权。') | Out-Null
$lines.Add('') | Out-Null

$lines.Add('## 五、限制与注意') | Out-Null
$lines.Add('') | Out-Null
$lines.Add('- 数值是按文件逻辑大小做的本地估算，不是对清理后可用空间增量的保证。Windows 更新、缓存重建、后台写入都可能让实际可用空间变化不同。') | Out-Null
$lines.Add('- 未跟随重解析点（junction / symlink）。如果用户目录或缓存被重定向到别的盘，C 盘上的链接不会被当成数据统计或删除。') | Out-Null
$lines.Add('- 非管理员运行时，部分系统目录读取不到；`windows-temp`、`wer-machine`、`windows-update-cache` 等需要管理员的候选会在执行时跳过。') | Out-Null
$lines.Add('- 扫描只覆盖内置白名单与只读盘点，不是全盘「垃圾」判定。未在清单里的大文件/目录默认只报告、不删除。') | Out-Null
$lines.Add('- 报告只写在本地。不要在聊天或工单中公开你不想泄露的完整路径或文件名。') | Out-Null
if (@($warnings.ToArray()).Count -gt 0) {
    $lines.Add('- 跳过的候选根：' + ((@($warnings.ToArray()) | Select-Object -First 10) -join '；')) | Out-Null
}
$lines.Add('') | Out-Null

$reportPath = Join-Path $OutputDirectory 'report.md'
$scanPath = Join-Path $OutputDirectory 'scan.json'
Write-Utf8TextFile -Path $reportPath -Text ($lines -join "`n")
Write-JsonFile -Path $scanPath -Object $scan

Write-Output "ScanId: $scanId"
Write-Output "Report: $reportPath"
Write-Output "Data: $scanPath"
Write-Output ("Volume: " + $volume.Name + " free " + (Format-ByteSize $volume.FreeBytes) + " of " + (Format-ByteSize $volume.TotalBytes))
Write-Output ("Candidates: " + $safeCandidates.Count + " safe (" + (Format-ByteSize $safeEligibleBytes) + "), " + $cautionCandidates.Count + " caution (" + (Format-ByteSize $cautionEligibleBytes) + ")")
Write-Output 'Read-only scan complete. No user files were deleted or moved.'
