# Shared helpers for windows-c-drive-cleanup.
# Pure Windows PowerShell 5.1+. No network access. No third-party modules.
Set-StrictMode -Version 2.0

$script:CleanupSchemaVersion = 1
$script:CleanupPlanKind = 'windows-c-drive-cleanup-plan'

function Get-CleanupCatalog {
    # The built-in allowlist. Paths supplied by a scan or plan are NEVER treated as
    # deletion roots: the executor re-resolves every root from this catalog.
    $catalog = @(
        [pscustomobject]@{
            Id = 'user-temp'
            Title = '用户临时文件'
            Tier = 'safe'
            Category = '临时文件'
            RequiresAdmin = $false
            RootPatterns = @('%LOCALAPPDATA%\Temp')
            ProcessNames = @()
            Description = '当前用户 Temp 目录中超过年龄阈值的旧文件。'
            Tradeoff = '应用下次需要时会重新生成临时文件；正在使用或近期修改的文件会跳过。'
        }
        [pscustomobject]@{
            Id = 'windows-temp'
            Title = 'Windows 临时文件'
            Tier = 'safe'
            Category = '临时文件'
            RequiresAdmin = $true
            RootPatterns = @('%SystemRoot%\Temp')
            ProcessNames = @()
            Description = 'Windows 系统 Temp 目录中超过年龄阈值的旧文件。'
            Tradeoff = '需要管理员权限；正在使用或近期修改的文件会跳过。'
        }
        [pscustomobject]@{
            Id = 'crash-dumps'
            Title = '应用崩溃转储'
            Tier = 'safe'
            Category = '错误报告'
            RequiresAdmin = $false
            RootPatterns = @('%LOCALAPPDATA%\CrashDumps')
            ProcessNames = @()
            Description = '当前用户的应用崩溃转储文件。'
            Tradeoff = '如果还在排查某个应用的崩溃，保留这些文件会有帮助；否则可重建。'
        }
        [pscustomobject]@{
            Id = 'wer-user'
            Title = 'Windows 错误报告（当前用户）'
            Tier = 'safe'
            Category = '错误报告'
            RequiresAdmin = $false
            RootPatterns = @(
                '%LOCALAPPDATA%\Microsoft\Windows\WER\ReportArchive',
                '%LOCALAPPDATA%\Microsoft\Windows\WER\ReportQueue'
            )
            ProcessNames = @()
            Description = '当前用户的 Windows 错误报告归档与队列。'
            Tradeoff = '错误报告用于诊断历史崩溃；清理后无法再提交这些旧报告。'
        }
        [pscustomobject]@{
            Id = 'wer-machine'
            Title = 'Windows 错误报告（系统）'
            Tier = 'safe'
            Category = '错误报告'
            RequiresAdmin = $true
            RootPatterns = @(
                '%ProgramData%\Microsoft\Windows\WER\ReportArchive',
                '%ProgramData%\Microsoft\Windows\WER\ReportQueue'
            )
            ProcessNames = @()
            Description = 'ProgramData 下的 Windows 错误报告归档与队列。'
            Tradeoff = '需要管理员权限；清理后无法再提交这些旧报告。'
        }
        [pscustomobject]@{
            Id = 'windows-update-cache'
            Title = 'Windows 更新下载缓存'
            Tier = 'safe'
            Category = '系统缓存'
            RequiresAdmin = $true
            RootPatterns = @('%SystemRoot%\SoftwareDistribution\Download')
            ProcessNames = @()
            Description = '已下载的 Windows 更新安装包缓存。'
            Tradeoff = '需要管理员权限；Windows 之后需要时可能重新下载更新。更新进行中请先暂停操作。'
        }
        [pscustomobject]@{
            Id = 'directx-shader-cache'
            Title = 'DirectX 着色器缓存'
            Tier = 'safe'
            Category = '系统缓存'
            RequiresAdmin = $false
            RootPatterns = @(
                '%LOCALAPPDATA%\D3DSCache',
                '%LOCALAPPDATA%\NVIDIA\DXCache',
                '%LOCALAPPDATA%\NVIDIA\GLCache',
                '%LOCALAPPDATA%\AMD\DxCache'
            )
            ProcessNames = @()
            Description = '用户级图形着色器缓存；游戏/应用首次运行时会重建。'
            Tradeoff = '清理后部分游戏或图形应用的首次加载可能变慢。'
        }
        [pscustomobject]@{
            Id = 'chrome-cache'
            Title = 'Chrome 浏览器缓存'
            Tier = 'caution'
            Category = '浏览器缓存'
            RequiresAdmin = $false
            RootPatterns = @(
                '%LOCALAPPDATA%\Google\Chrome\User Data\*\Cache',
                '%LOCALAPPDATA%\Google\Chrome\User Data\*\Code Cache',
                '%LOCALAPPDATA%\Google\Chrome\User Data\*\GPUCache',
                '%LOCALAPPDATA%\Google\Chrome\User Data\*\DawnCache',
                '%LOCALAPPDATA%\Google\Chrome\User Data\*\DawnGraphiteCache',
                '%LOCALAPPDATA%\Google\Chrome\User Data\*\DawnWebGPUCache'
            )
            ProcessNames = @('chrome')
            Description = 'Chrome 各配置文件的网页、代码、GPU 与 Dawn 缓存；不包含 Cookie、历史记录或扩展数据。'
            Tradeoff = '需先完全退出 Chrome；清理后首次打开网页会稍慢。运行中的浏览器会导致该目标被跳过。'
        }
        [pscustomobject]@{
            Id = 'edge-cache'
            Title = 'Edge 浏览器缓存'
            Tier = 'caution'
            Category = '浏览器缓存'
            RequiresAdmin = $false
            RootPatterns = @(
                '%LOCALAPPDATA%\Microsoft\Edge\User Data\*\Cache',
                '%LOCALAPPDATA%\Microsoft\Edge\User Data\*\Code Cache',
                '%LOCALAPPDATA%\Microsoft\Edge\User Data\*\GPUCache',
                '%LOCALAPPDATA%\Microsoft\Edge\User Data\*\DawnCache',
                '%LOCALAPPDATA%\Microsoft\Edge\User Data\*\DawnGraphiteCache',
                '%LOCALAPPDATA%\Microsoft\Edge\User Data\*\DawnWebGPUCache'
            )
            ProcessNames = @('msedge')
            Description = 'Edge 各配置文件的网页、代码、GPU 与 Dawn 缓存；不包含 Cookie、历史记录或扩展数据。'
            Tradeoff = '需先完全退出 Edge；清理后首次打开网页会稍慢。运行中的浏览器会导致该目标被跳过。'
        }
        [pscustomobject]@{
            Id = 'firefox-cache'
            Title = 'Firefox 浏览器缓存'
            Tier = 'caution'
            Category = '浏览器缓存'
            RequiresAdmin = $false
            RootPatterns = @('%LOCALAPPDATA%\Mozilla\Firefox\Profiles\*\cache2')
            ProcessNames = @('firefox')
            Description = 'Firefox 各配置文件的 cache2 缓存目录；不包含配置文件、密码、书签或扩展数据。'
            Tradeoff = '需先完全退出 Firefox；清理后首次打开网页会稍慢。运行中的浏览器会导致该目标被跳过。'
        }
        [pscustomobject]@{
            Id = 'dev-npm-cache'
            Title = 'npm 缓存'
            Tier = 'caution'
            Category = '开发缓存'
            RequiresAdmin = $false
            RootPatterns = @('%LOCALAPPDATA%\npm-cache', '%APPDATA%\npm-cache')
            ProcessNames = @()
            Description = 'npm 下载包缓存（新旧两种默认位置，存在才纳入）。'
            Tradeoff = '清理后再次安装同一批包需要重新下载；不删除已安装在项目里的包。'
        }
        [pscustomobject]@{
            Id = 'dev-pip-cache'
            Title = 'pip 缓存'
            Tier = 'caution'
            Category = '开发缓存'
            RequiresAdmin = $false
            RootPatterns = @('%LOCALAPPDATA%\pip\Cache')
            ProcessNames = @()
            Description = 'pip 下载包和 wheel 的缓存。'
            Tradeoff = '清理后再次安装同一批包需要重新下载；不删除已安装的 Python 包。'
        }
        [pscustomobject]@{
            Id = 'dev-uv-cache'
            Title = 'uv 缓存'
            Tier = 'caution'
            Category = '开发缓存'
            RequiresAdmin = $false
            RootPatterns = @('%LOCALAPPDATA%\uv\cache')
            ProcessNames = @()
            Description = 'uv 包缓存。'
            Tradeoff = '清理后 uv 下次可能需要重新下载依赖。'
        }
        [pscustomobject]@{
            Id = 'dev-yarn-cache'
            Title = 'Yarn 缓存'
            Tier = 'caution'
            Category = '开发缓存'
            RequiresAdmin = $false
            RootPatterns = @('%LOCALAPPDATA%\Yarn\Cache', '%LOCALAPPDATA%\Yarn\Berry\cache')
            ProcessNames = @()
            Description = 'Yarn 缓存（存在才纳入）。'
            Tradeoff = '清理后再次安装同一批包需要重新下载。'
        }
        [pscustomobject]@{
            Id = 'dev-pnpm-store'
            Title = 'pnpm 内容寻址存储'
            Tier = 'caution'
            Category = '开发缓存'
            RequiresAdmin = $false
            RootPatterns = @('%LOCALAPPDATA%\pnpm\store')
            ProcessNames = @()
            Description = 'pnpm 的全局内容寻址存储。'
            Tradeoff = '未再被引用的包需要重新下载。已有项目通过硬链接引用的内容通常不受影响；拿不准时可先不选。'
        }
        [pscustomobject]@{
            Id = 'dev-nuget-http-cache'
            Title = 'NuGet HTTP 缓存'
            Tier = 'caution'
            Category = '开发缓存'
            RequiresAdmin = $false
            RootPatterns = @('%LOCALAPPDATA%\NuGet\v3-cache')
            ProcessNames = @()
            Description = 'NuGet 的 HTTP 响应缓存。'
            Tradeoff = '清理后还原包可能需重新联网查询；不删除依次安装的本地包源。'
        }
    )

    # --- AI developer tool caches (caution) ---------------------------------
    # Prompted by LightC's AI-tool cleanup idea, independently implemented for
    # this project's built-in allowlist. Only clearly named cache/log folders
    # are used as roots. Settings, credentials, sessions, histories, backups,
    # extensions and worktrees are never included.
    $electronCacheDirs = @(
        'Cache', 'CachedData', 'CachedExtensionVSIXs', 'CachedProfilesData',
        'CachedExtensions', 'Code Cache', 'Crashpad', 'DawnGraphiteCache',
        'DawnWebGPUCache', 'GPUCache', 'GPUPersistentCache', 'GrShaderCache',
        'ShaderCache', 'ScriptCache', 'logs'
    )
    $aiElectronApps = @(
        @{
            Id = 'ai-cursor-cache'; Title = 'Cursor 缓存'; Bases = @('%APPDATA%\Cursor'); Processes = @('Cursor')
            Description = 'Cursor 的 Electron 缓存、扩展安装包缓存与旧日志。'
            Tradeoff = '需先退出 Cursor；首次启动或加载扩展会略慢，扩展可能在需要时重新下载。只清缓存目录，不碰扩展本体、设置与工作区。'
        }
        @{
            Id = 'ai-trae-cache'; Title = 'Trae 缓存与旧日志'; Bases = @('%APPDATA%\Trae', '%APPDATA%\Trae CN', '%APPDATA%\TRAE SOLO CN'); Processes = @('Trae', 'Trae CN', 'TRAE SOLO CN')
            Description = 'Trae 系列（含 CN / SOLO）的 Electron 缓存、扩展安装包缓存与旧日志。'
            Tradeoff = '需先退出 Trae；首次启动或加载扩展会略慢，旧日志删除后无法用于排障。不碰工作区、扩展本体或设置。'
        }
        @{
            Id = 'ai-windsurf-cache'; Title = 'Windsurf 缓存与旧日志'; Bases = @('%APPDATA%\Windsurf'); Processes = @('Windsurf')
            Description = 'Windsurf 的 Electron 缓存、扩展包缓存、崩溃转储与旧日志。'
            Tradeoff = '需先退出 Windsurf；首次启动或加载扩展会略慢，旧日志与崩溃转储删除后无法用于排障。'
        }
        @{
            Id = 'ai-antigravity-cache'; Title = 'Antigravity 缓存'; Bases = @('%APPDATA%\Antigravity'); Processes = @('Antigravity')
            Description = 'Antigravity 的 Electron 缓存、GPU / 着色器缓存与旧日志。'
            Tradeoff = '需先退出 Antigravity；首次启动或重建着色器缓存可能略慢。'
        }
        @{
            Id = 'ai-qoder-cache'; Title = 'Qoder 缓存与旧日志'; Bases = @('%APPDATA%\Qoder'); Processes = @('Qoder')
            Description = 'Qoder 的 Electron 缓存、扩展安装包缓存与旧日志。'
            Tradeoff = '需先退出 Qoder；首次启动或加载扩展会略慢，扩展包缓存需要时会重新下载。'
        }
        @{
            Id = 'ai-devin-cache'; Title = 'Devin 缓存'; Bases = @('%APPDATA%\devin'); Processes = @('devin')
            Description = 'Devin 桌面端的 Electron 缓存、GPU 缓存与旧日志。'
            Tradeoff = '需先退出 Devin；首次启动可能略慢。'
        }
        @{
            Id = 'ai-kiro-cache'; Title = 'Kiro 缓存'; Bases = @('%APPDATA%\Kiro'); Processes = @('Kiro')
            Description = 'Kiro 的 Electron 缓存、GPU 缓存与旧日志。'
            Tradeoff = '需先退出 Kiro；首次启动可能略慢。'
        }
    )
    foreach ($app in $aiElectronApps) {
        $patterns = New-Object 'System.Collections.Generic.List[string]'
        foreach ($base in @($app.Bases)) {
            foreach ($sub in $electronCacheDirs) { [void]$patterns.Add($base + '\' + $sub) }
        }
        $catalog += [pscustomobject]@{
            Id = [string]$app.Id
            Title = [string]$app.Title
            Tier = 'caution'
            Category = 'AI 工具缓存'
            RequiresAdmin = $false
            RootPatterns = @($patterns.ToArray())
            ProcessNames = @($app.Processes)
            Description = [string]$app.Description
            Tradeoff = [string]$app.Tradeoff
        }
    }

    $catalog += [pscustomobject]@{
        Id = 'ai-claude-code-cache'
        Title = 'Claude Code 缓存'
        Tier = 'caution'
        Category = 'AI 工具缓存'
        RequiresAdmin = $false
        RootPatterns = @(
            '%USERPROFILE%\.claude\cache',
            '%USERPROFILE%\.claude\shell-snapshots'
        )
        ProcessNames = @('claude')
        Description = 'Claude Code 的 cache 与 shell-snapshots 缓存；不包含会话、项目、设置、插件、技能或备份。'
        Tradeoff = '建议先退出 Claude Code；缓存与 shell 快照会在需要时重建，不会删除会话记录、项目记忆、技能或配置。'
    }
    $catalog += [pscustomobject]@{
        Id = 'ai-codex-cache'
        Title = 'Codex 缓存与旧运行时'
        Tier = 'caution'
        Category = 'AI 工具缓存'
        RequiresAdmin = $false
        RootPatterns = @(
            '%USERPROFILE%\.codex\cache',
            '%USERPROFILE%\.codex\.tmp',
            '%USERPROFILE%\.codex\tmp',
            '%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime.previous-*'
        )
        ProcessNames = @('codex')
        Description = 'Codex 的 cache、.tmp、tmp，以及 codex-primary-runtime.previous-* 旧运行时。'
        Tradeoff = '建议先退出 Codex；临时数据与缓存会重建。只匹配带 previous- 前缀的旧运行时，不碰正在使用的当前运行时、sessions、memories 或登录凭据。'
    }

    $dshDesktopCachePatterns = @('%USERPROFILE%\.dsh\cache')
    foreach ($sub in $electronCacheDirs) {
        $dshDesktopCachePatterns += '%APPDATA%\@deepseek-ai\dsh-desktop\' + $sub
    }
    $catalog += [pscustomobject]@{
        Id = 'ai-dsh-cache'
        Title = 'DeepSeek Harness 缓存'
        Tier = 'caution'
        Category = 'AI 工具缓存'
        RequiresAdmin = $false
        RootPatterns = @($dshDesktopCachePatterns)
        ProcessNames = @('DeepSeek Harness')
        Description = 'DeepSeek Harness 的 .dsh\cache 与桌面端 Electron 缓存、旧日志。'
        Tradeoff = 'DeepSeek Harness 正在运行时会被跳过。只清缓存与旧日志，不包含 sessions、attachments、skills、profiles、storages 或登录凭据。'
    }
    $catalog += [pscustomobject]@{
        Id = 'ai-workbuddy-cache'
        Title = 'WorkBuddy 日志与临时缓存'
        Tier = 'caution'
        Category = 'AI 工具缓存'
        RequiresAdmin = $false
        RootPatterns = @(
            '%USERPROFILE%\.workbuddy\logs',
            '%USERPROFILE%\.workbuddy\shell-snapshots',
            '%USERPROFILE%\.workbuddy\traces',
            '%LOCALAPPDATA%\WorkBuddy\logs'
        )
        ProcessNames = @('WorkBuddy')
        Description = 'WorkBuddy 的旧日志、shell 快照、执行 traces 与桌面端 logs。'
        Tradeoff = '需先退出 WorkBuddy；日志与诊断 traces 删除后无法用于排障，其余不影响会话、项目或设置。'
    }

    return $catalog
}

function Test-IsAdministrator {
    try {
        $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
        $principal = New-Object Security.Principal.WindowsPrincipal($identity)
        return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    } catch {
        return $false
    }
}

function Format-ByteSize {
    param([AllowNull()]$Bytes)
    if ($null -eq $Bytes) { return '—' }
    $value = [double]$Bytes
    if ($value -lt 0) { return '-' + (Format-ByteSize ([math]::Abs($value))) }
    $invariant = [Globalization.CultureInfo]::InvariantCulture
    if ($value -ge 1TB) { return [string]::Format($invariant, '{0:N2} TB', ($value / 1TB)) }
    if ($value -ge 1GB) { return [string]::Format($invariant, '{0:N2} GB', ($value / 1GB)) }
    if ($value -ge 1MB) { return [string]::Format($invariant, '{0:N1} MB', ($value / 1MB)) }
    if ($value -ge 1KB) { return [string]::Format($invariant, '{0:N0} KB', ($value / 1KB)) }
    return [string]::Format($invariant, '{0:N0} B', $value)
}

function Get-TierLabel {
    param([string]$Tier)
    switch ($Tier) {
        'safe' { return '安全档' }
        'caution' { return '谨慎档' }
        default { return $Tier }
    }
}

function Get-CleanupStatusLabel {
    param([string]$Status)
    switch ($Status) {
        'cleaned' { return '已清理' }
        'partial' { return '部分完成' }
        'failed' { return '失败' }
        'preview' { return '仅预览，未删除' }
        'skipped-needs-admin' { return '跳过：需要管理员' }
        'skipped-process-running' { return '跳过：应用仍在运行' }
        'skipped-no-eligible' { return '跳过：无符合条件的文件' }
        'skipped-no-roots' { return '跳过：目录不存在或不可用' }
        default { return $Status }
    }
}

function ConvertTo-MarkdownText {
    param([AllowNull()][string]$Text)
    if ($null -eq $Text) { return '' }
    return ($Text -replace '\|', '\|' -replace '\r?\n', ' ')
}

function Get-SystemDriveRoot {
    return [IO.Path]::GetPathRoot([IO.Path]::GetFullPath($env:SystemDrive + '\'))
}

function Get-SystemVolumeInfo {
    try {
        $di = New-Object System.IO.DriveInfo($env:SystemDrive)
        return [pscustomobject]@{
            Name = $di.Name
            VolumeLabel = $di.VolumeLabel
            DriveFormat = $di.DriveFormat
            TotalBytes = [long]$di.TotalSize
            FreeBytes = [long]$di.AvailableFreeSpace
            UsedBytes = [long]($di.TotalSize - $di.AvailableFreeSpace)
        }
    } catch {
        return $null
    }
}

function Get-CleanupRootProblem {
    # Returns $null for a usable root, otherwise a short reason code.
    param([AllowNull()][AllowEmptyString()][string]$Path)
    if ([string]::IsNullOrWhiteSpace($Path)) { return 'empty' }
    try { $full = [IO.Path]::GetFullPath($Path) } catch { return 'invalid-path' }
    if ($full.Length -gt 3) { $full = $full.TrimEnd('\') }
    $driveRoot = Get-SystemDriveRoot
    $pathRoot = [IO.Path]::GetPathRoot($full)
    if (-not $pathRoot.Equals($driveRoot, [StringComparison]::OrdinalIgnoreCase)) { return 'not-system-drive' }
    if (-not [IO.Directory]::Exists($full)) { return 'missing' }
    $relative = $full.Substring($driveRoot.Length).TrimEnd('\')
    if ([string]::IsNullOrWhiteSpace($relative)) { return 'drive-root' }

    # A target root may be inside one of these protected trees, but never equal to
    # or an ancestor of a protected tree.
    $protected = @($env:SystemRoot, $env:ProgramFiles, $env:ProgramData, $env:USERPROFILE,
        $env:LOCALAPPDATA, $env:APPDATA)
    if (${env:ProgramFiles(x86)}) { $protected += ${env:ProgramFiles(x86)} }
    $userParent = Split-Path -Parent $env:USERPROFILE
    if ($userParent) { $protected += $userParent }
    $prefix = $full + '\'
    foreach ($p in $protected) {
        if ([string]::IsNullOrWhiteSpace($p)) { continue }
        $q = [IO.Path]::GetFullPath($p).TrimEnd('\')
        if ($q.Equals($full, [StringComparison]::OrdinalIgnoreCase)) { return 'protected-root' }
        if ($q.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { return 'protected-ancestor' }
    }

    # Inside the Windows directory only the catalog's two well-known cache
    # locations are usable as roots. Everything else there (System32, WinSxS,
    # Installer, servicing, ...) is refused outright.
    $windowsDir = [IO.Path]::GetFullPath($env:SystemRoot).TrimEnd('\')
    if ($full.StartsWith($windowsDir + '\', [StringComparison]::OrdinalIgnoreCase)) {
        $allowedWindowsRoots = @(
            [IO.Path]::GetFullPath((Join-Path $windowsDir 'Temp')).TrimEnd('\'),
            [IO.Path]::GetFullPath((Join-Path $windowsDir 'SoftwareDistribution\Download')).TrimEnd('\')
        )
        $allowed = $false
        foreach ($allowedRoot in $allowedWindowsRoots) {
            if ($full.Equals($allowedRoot, [StringComparison]::OrdinalIgnoreCase) -or
                $full.StartsWith($allowedRoot + '\', [StringComparison]::OrdinalIgnoreCase)) {
                $allowed = $true
                break
            }
        }
        if (-not $allowed) { return 'protected-system-location' }
    }

    $cursor = $full
    while ($cursor) {
        try { $attr = [IO.File]::GetAttributes($cursor) } catch { return 'cannot-read-attributes' }
        if (($attr -band [IO.FileAttributes]::ReparsePoint) -ne 0) { return 'reparse-point' }
        $parent = [IO.Path]::GetDirectoryName($cursor)
        if ([string]::IsNullOrEmpty($parent) -or $parent -eq $cursor) { break }
        $cursor = $parent
    }
    return $null
}

function Resolve-TargetRoots {
    # Expands the catalog roots. Wildcards are only used for a single browser
    # profile level, and every result is validated before use.
    param([Parameter(Mandatory)]$Target)
    $roots = New-Object 'System.Collections.Generic.List[string]'
    $warnings = New-Object 'System.Collections.Generic.List[string]'
    $seen = @{}
    foreach ($pattern in @($Target.RootPatterns)) {
        $expanded = [Environment]::ExpandEnvironmentVariables([string]$pattern)
        $isWildcard = [System.Management.Automation.WildcardPattern]::ContainsWildcardCharacters($expanded)
        if ($isWildcard) {
            $matches = @()
            try {
                $matches = @(Get-ChildItem -Path $expanded -Directory -Force -ErrorAction SilentlyContinue)
            } catch {
                $warnings.Add("$($Target.Id): wildcard lookup failed for '$pattern'") | Out-Null
                continue
            }
            foreach ($match in $matches) {
                $full = $match.FullName
                $problem = Get-CleanupRootProblem -Path $full
                if ($null -ne $problem) {
                    if ($problem -ne 'missing') {
                        $warnings.Add("$($Target.Id): skipped '$full' ($problem)") | Out-Null
                    }
                    continue
                }
                if (-not $seen.ContainsKey($full)) {
                    $seen[$full] = $true
                    $roots.Add($full) | Out-Null
                }
            }
        } else {
            if (-not [IO.Directory]::Exists($expanded)) { continue }
            $full = (New-Object System.IO.DirectoryInfo($expanded)).FullName
            $problem = Get-CleanupRootProblem -Path $full
            if ($null -ne $problem) {
                $warnings.Add("$($Target.Id): skipped '$full' ($problem)") | Out-Null
                continue
            }
            if (-not $seen.ContainsKey($full)) {
                $seen[$full] = $true
                $roots.Add($full) | Out-Null
            }
        }
    }
    return [pscustomobject]@{
        Roots = @($roots.ToArray())
        Warnings = @($warnings.ToArray())
    }
}

$script:CleanupNativeState = 'unknown'
$script:CleanupNativeSource = @'
using System;
using System.IO;
using System.Collections.Generic;

public static class CDriveCleanupNative
{
    public sealed class TopFile
    {
        public string Path;
        public long Bytes;
    }

    public sealed class MeasureResult
    {
        public long TotalBytes;
        public long TotalFiles;
        public long EligibleBytes;
        public long EligibleFiles;
        public int Errors;
        public int ReparseSkipped;
        public List<TopFile> LargeFiles = new List<TopFile>();
    }

    // Same read-only contract as Measure-DirectoryTree in _lib.ps1:
    // logical bytes, LastWriteTimeUtc cutoff, never follow reparse points.
    // C# is used only as a faster metadata walker; the PowerShell fallback
    // remains available if Add-Type is unavailable.
    public static MeasureResult MeasureTree(string path, DateTime cutoffUtc, bool countEligible, long largeFileThreshold)
    {
        MeasureResult result = new MeasureResult();
        DirectoryInfo start = null;
        try
        {
            start = new DirectoryInfo(path);
            if (!start.Exists) { return result; }
            if ((start.Attributes & FileAttributes.ReparsePoint) != 0) { result.ReparseSkipped++; return result; }
        }
        catch { result.Errors++; return result; }

        Stack<DirectoryInfo> stack = new Stack<DirectoryInfo>();
        stack.Push(start);
        while (stack.Count > 0)
        {
            DirectoryInfo current = stack.Pop();
            try
            {
                foreach (FileSystemInfo entry in current.EnumerateFileSystemInfos())
                {
                    try
                    {
                        if ((entry.Attributes & FileAttributes.ReparsePoint) != 0) { result.ReparseSkipped++; continue; }
                        DirectoryInfo d = entry as DirectoryInfo;
                        if (d != null) { stack.Push(d); continue; }
                        FileInfo f = entry as FileInfo;
                        if (f == null) { continue; }
                        long length = f.Length;
                        result.TotalBytes += length;
                        result.TotalFiles++;
                        if (countEligible && f.LastWriteTimeUtc < cutoffUtc)
                        {
                            result.EligibleBytes += length;
                            result.EligibleFiles++;
                        }
                        if (largeFileThreshold > 0 && length >= largeFileThreshold)
                        {
                            TopFile tf = new TopFile();
                            tf.Path = f.FullName;
                            tf.Bytes = length;
                            result.LargeFiles.Add(tf);
                        }
                    }
                    catch { result.Errors++; }
                }
            }
            catch { result.Errors++; }
        }
        return result;
    }
}
'@

function Initialize-CleanupNative {
    if ($script:CleanupNativeState -eq 'ready') { return $true }
    if ($script:CleanupNativeState -eq 'fallback') { return $false }
    try {
        if (-not ('CDriveCleanupNative' -as [type])) {
            Add-Type -TypeDefinition $script:CleanupNativeSource -ErrorAction Stop
        }
        $script:CleanupNativeState = 'ready'
        return $true
    } catch {
        $script:CleanupNativeState = 'fallback'
        return $false
    }
}

function Measure-DirectoryTree {
    # Read-only logical-size walk. Never follows reparse points (junctions or
    # symlinks). Access-denied entries increment Errors and lower completeness.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Path,
        [switch]$CountEligible,
        [DateTime]$CutoffUtc = [DateTime]::MaxValue,
        [long]$LargeFileThresholdBytes = 0,
        [System.Collections.Generic.List[object]]$LargeFileList = $null
    )
    if (Initialize-CleanupNative) {
        try {
            $nativeResult = [CDriveCleanupNative]::MeasureTree($Path, $CutoffUtc, [bool]$CountEligible, [long]$LargeFileThresholdBytes)
            $result = [pscustomobject]@{
                TotalBytes = [long]$nativeResult.TotalBytes
                TotalFiles = [long]$nativeResult.TotalFiles
                EligibleBytes = [long]$nativeResult.EligibleBytes
                EligibleFiles = [long]$nativeResult.EligibleFiles
                Errors = [int]$nativeResult.Errors
                ReparseSkipped = [int]$nativeResult.ReparseSkipped
            }
            if ($null -ne $LargeFileList -and $LargeFileThresholdBytes -gt 0) {
                foreach ($large in $nativeResult.LargeFiles) {
                    [void]$LargeFileList.Add([pscustomobject]@{ Path = [string]$large.Path; Bytes = [long]$large.Bytes })
                }
            }
            return $result
        } catch {
            $script:CleanupNativeState = 'fallback'
        }
    }
    $result = [pscustomobject]@{
        TotalBytes = [long]0
        TotalFiles = [long]0
        EligibleBytes = [long]0
        EligibleFiles = [long]0
        Errors = [int]0
        ReparseSkipped = [int]0
    }
    $dir = $null
    try { $dir = New-Object System.IO.DirectoryInfo($Path) } catch { $result.Errors++; return $result }
    try {
        if (-not $dir.Exists) { return $result }
        if (($dir.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { $result.ReparseSkipped++; return $result }
    } catch { $result.Errors++; return $result }

    $stack = New-Object 'System.Collections.Generic.Stack[System.IO.DirectoryInfo]'
    $stack.Push($dir)
    while ($stack.Count -gt 0) {
        $current = $stack.Pop()
        try {
            foreach ($entry in $current.EnumerateFileSystemInfos()) {
                if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                    $result.ReparseSkipped++
                    continue
                }
                if ($entry -is [System.IO.DirectoryInfo]) {
                    $stack.Push($entry)
                    continue
                }
                if ($entry -is [System.IO.FileInfo]) {
                    try {
                        $length = [long]$entry.Length
                        $result.TotalBytes += $length
                        $result.TotalFiles++
                        if ($CountEligible -and ($entry.LastWriteTimeUtc -lt $CutoffUtc)) {
                            $result.EligibleBytes += $length
                            $result.EligibleFiles++
                        }
                        if ($LargeFileThresholdBytes -gt 0 -and $null -ne $LargeFileList -and $length -ge $LargeFileThresholdBytes) {
                            $LargeFileList.Add([pscustomobject]@{ Path = $entry.FullName; Bytes = $length }) | Out-Null
                        }
                    } catch {
                        $result.Errors++
                    }
                }
            }
        } catch {
            $result.Errors++
        }
    }
    return $result
}

function Get-RunningProcessNames {
    param([string[]]$Names)
    $found = @()
    foreach ($name in @($Names)) {
        if ([string]::IsNullOrWhiteSpace($name)) { continue }
        try {
            if ([System.Diagnostics.Process]::GetProcessesByName($name).Length -gt 0) { $found += $name }
        } catch { }
    }
    return @($found)
}

function Measure-CleanupTarget {
    param(
        [Parameter(Mandatory)]$Target,
        [string[]]$Roots,
        [DateTime]$NowUtc,
        [int]$MinimumAgeDays,
        [bool]$IsAdmin
    )
    $cutoff = $NowUtc.AddDays(-$MinimumAgeDays)
    $totalBytes = [long]0
    $totalFiles = [long]0
    $eligibleBytes = [long]0
    $eligibleFiles = [long]0
    $errors = [int]0
    $reparseSkipped = [int]0
    foreach ($root in @($Roots)) {
        $m = Measure-DirectoryTree -Path $root -CountEligible -CutoffUtc $cutoff
        $totalBytes += $m.TotalBytes
        $totalFiles += $m.TotalFiles
        $eligibleBytes += $m.EligibleBytes
        $eligibleFiles += $m.EligibleFiles
        $errors += $m.Errors
        $reparseSkipped += $m.ReparseSkipped
    }
    $running = @()
    if (@($Target.ProcessNames).Count -gt 0) { $running = @(Get-RunningProcessNames -Names $Target.ProcessNames) }
    return [pscustomobject]@{
        Id = $Target.Id
        Title = $Target.Title
        Tier = $Target.Tier
        Category = $Target.Category
        Description = $Target.Description
        Tradeoff = $Target.Tradeoff
        RequiresAdmin = [bool]$Target.RequiresAdmin
        IsAdministrator = $IsAdmin
        EligibleBytes = [long]$eligibleBytes
        EligibleFiles = [long]$eligibleFiles
        TotalBytes = [long]$totalBytes
        TotalFiles = [long]$totalFiles
        AccessErrors = [int]$errors
        ReparseSkipped = [int]$reparseSkipped
        ReadComplete = ($errors -eq 0)
        Roots = @($Roots)
        ProcessesRunning = @($running)
    }
}

function Remove-EligibleFiles {
    # Deletes only regular files under one caller-validated root whose
    # LastWriteTimeUtc is older than CutoffUtc. Used by Invoke-Cleanup.ps1 and
    # exercised against fixture directories by tests. Directories are never
    # removed, reparse points are never followed, and failures are recorded.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Root,
        [Parameter(Mandatory)][DateTime]$CutoffUtc,
        [int]$MaxErrorSamples = 20
    )
    $errorsList = New-Object 'System.Collections.Generic.List[object]'
    $result = [pscustomobject]@{
        EligibleFiles = [long]0
        EligibleBytes = [long]0
        DeletedFiles = [long]0
        DeletedBytes = [long]0
        FailedFiles = [long]0
        FailedBytes = [long]0
        EnumerationErrors = [int]0
        ReparseSkipped = [int]0
        ErrorSamples = @()
    }
    $dir = $null
    try { $dir = New-Object System.IO.DirectoryInfo($Root) } catch { $result.EnumerationErrors++; return $result }
    try {
        if (-not $dir.Exists) { return $result }
        if (($dir.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { $result.ReparseSkipped++; return $result }
    } catch { $result.EnumerationErrors++; return $result }

    $stack = New-Object 'System.Collections.Generic.Stack[System.IO.DirectoryInfo]'
    $stack.Push($dir)
    while ($stack.Count -gt 0) {
        $current = $stack.Pop()
        try {
            foreach ($entry in $current.EnumerateFileSystemInfos()) {
                if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                    $result.ReparseSkipped++
                    continue
                }
                if ($entry -is [System.IO.DirectoryInfo]) {
                    $stack.Push($entry)
                    continue
                }
                if ($entry -isnot [System.IO.FileInfo]) { continue }
                try {
                    $length = [long]$entry.Length
                    if ($entry.LastWriteTimeUtc -ge $CutoffUtc) { continue }
                    $result.EligibleFiles++
                    $result.EligibleBytes += $length
                    try {
                        $attrs = [IO.File]::GetAttributes($entry.FullName)
                        $intAttrs = [int]$attrs
                        if (($intAttrs -band [int][IO.FileAttributes]::ReadOnly) -ne 0) {
                            [IO.File]::SetAttributes($entry.FullName, [IO.FileAttributes]($intAttrs -band (-bnot [int][IO.FileAttributes]::ReadOnly)))
                        }
                        [IO.File]::Delete($entry.FullName)
                        $result.DeletedFiles++
                        $result.DeletedBytes += $length
                    } catch {
                        $result.FailedFiles++
                        $result.FailedBytes += $length
                        if ($errorsList.Count -lt $MaxErrorSamples) {
                            $errorsList.Add([pscustomobject]@{ Path = $entry.FullName; Error = $_.Exception.Message }) | Out-Null
                        }
                    }
                } catch {
                    $result.EnumerationErrors++
                }
            }
        } catch {
            $result.EnumerationErrors++
        }
    }
    $result.ErrorSamples = @($errorsList.ToArray())
    return $result
}

function Resolve-OutputPath {
    # Resolve a relative output path against PowerShell's current location.
    param([Parameter(Mandatory)][string]$Path)
    return $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path)
}

function Resolve-ExistingPath {
    param([Parameter(Mandatory)][string]$Path)
    return (Resolve-Path -LiteralPath $Path -ErrorAction Stop).ProviderPath
}

function Read-JsonFile {
    param([Parameter(Mandatory)][string]$Path)
    $raw = Get-Content -LiteralPath $Path -Raw -Encoding UTF8 -ErrorAction Stop
    return ($raw | ConvertFrom-Json)
}

function Write-Utf8TextFile {
    param([Parameter(Mandatory)][string]$Path, [AllowEmptyString()][string]$Text)
    $dir = Split-Path -Parent $Path
    if ($dir -and -not [IO.Directory]::Exists($dir)) { [void][IO.Directory]::CreateDirectory($dir) }
    $encoding = New-Object System.Text.UTF8Encoding($false)
    [IO.File]::WriteAllText($Path, $Text, $encoding)
}

function Write-JsonFile {
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)]$Object)
    $json = ConvertTo-Json -InputObject $Object -Depth 16
    Write-Utf8TextFile -Path $Path -Text $json
}

function Get-UniqueOutputPath {
    param([Parameter(Mandatory)][string]$Directory, [Parameter(Mandatory)][string]$BaseName, [Parameter(Mandatory)][string]$Extension)
    $candidate = Join-Path $Directory ($BaseName + $Extension)
    if (-not [IO.File]::Exists($candidate)) { return $candidate }
    for ($i = 2; $i -lt 1000; $i++) {
        $candidate = Join-Path $Directory ($BaseName + '-' + $i + $Extension)
        if (-not [IO.File]::Exists($candidate)) { return $candidate }
    }
    throw "Could not find an unused output file name in '$Directory'."
}
