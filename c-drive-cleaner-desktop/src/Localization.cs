using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace CDriveCleaner
{
    /// <summary>
    /// Small, dependency-free UI language layer for Simplified Chinese and English.
    /// Code calls T("Chinese source") / F("Chinese {0} template", args); static XAML
    /// strings are translated in place by ApplyStatic when the window is created
    /// and whenever the language setting changes.
    /// </summary>
    internal static class Localization
    {
        public static string Current = "zh-CN";

        public static bool IsEnglish
        {
            get { return Current == "en"; }
        }

        private static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            // Window chrome / sidebar
            { "C 盘清理", "C Drive Cleaner" },
            { "工作台", "Workspace" },
            { "清理建议", "Cleanup" },
            { "空间盘点", "Space Inventory" },
            { "设置", "Settings" },
            { "安全模式", "Safe mode" },
            { "扫描只读，不改文件。清理前先预览，由你最后确认。", "Scans are read-only. Preview first; you make the final call." },
            { "纯本地 · 无联网", "Local only · No network" },
            { "v0.4.0 · 只清理白名单缓存", "v0.4.0 · Whitelisted caches only" },
            { "只清缓存，不碰文档、桌面与下载", "Caches only. Documents, desktop and downloads stay untouched." },
            { "本地安全模式", "Local safe mode" },
            { "最小化", "Minimize" },
            { "关闭", "Close" },

            // Cleanup overview
            { "先看清空间去了哪里，再决定清理什么。", "See where the space went before deciding what to clean." },
            { "管理员权限", "Administrator" },
            { "普通权限", "Standard user" },
            { "完整报告", "Full report" },
            { "重新扫描", "Rescan" },
            { "已使用", "used" },
            { "C 盘可用空间", "Free space on C:" },
            { "正在读取磁盘信息…", "Reading disk information…" },
            { "读取中", "Checking" },
            { "安全档预计可清理", "Safe estimate" },
            { "谨慎档预计可清理", "Caution estimate" },
            { "仅报告大项", "Report-only items" },
            { "选择要清理的项目", "Choose items to clean" },
            { "安全档", "Safe tier" },
            { "可重建的临时文件与缓存", "Rebuildable temp files and caches" },
            { "AI 工具缓存", "AI tool caches" },
            { "退出相关工具后再清理 · 仅缓存、旧日志与安装包缓存", "Close related tools first · caches, old logs and installer caches only" },
            { "其他谨慎档", "Other caution tier" },
            { "浏览器与开发缓存 · 需要重新下载或先退出应用", "Browser and developer caches · close apps or download again" },
            { "目前没有符合条件的缓存项目", "No cache items match the current age threshold" },
            { "白名单中没有超过当前年龄阈值的可清理文件。可以稍后重新扫描，或到「空间盘点」看看什么占用了空间。", "No allowlisted files are older than the current age threshold. Rescan later, or open Space Inventory to see what is using space." },
            { "没有符合当前筛选的项目", "No items match these filters" },
            { "换个关键词，或清除筛选后查看全部候选。筛选只影响显示，不会改变已经勾选的项目。", "Try another keyword, or clear the filters to see all candidates. Filters change what is shown, not what is selected." },
            { "清除筛选", "Clear filters" },

            // Selection bar
            { "已选择 0 项", "Selected: 0" },
            { "预计可清理 0 B · 预览前不会删除任何文件", "Reclaimable: 0 B · nothing is deleted before preview" },
            { "预览清理  →", "Preview cleanup  →" },

            // Right action panel
            { "操作面板", "Action panel" },
            { "选择 · 筛选 · 扫描设置", "Select · Filter · Scan settings" },
            { "实时", "Live" },
            { "已选项目", "Selected items" },
            { "0 项", "0" },
            { "预计可清理 0 B", "Reclaimable: 0 B" },
            { "尚未选择任何项目", "Nothing selected yet" },
            { "选择安全档", "Safe only" },
            { "清空选择", "Clear" },
            { "筛选视图", "Filters" },
            { "按项目名称、ID 或说明搜索；只影响显示", "Search by name, ID or description. Only affects what is shown." },
            { "搜索名称 / ID…", "Search name / ID…" },
            { "全部", "All" },
            { "AI 缓存", "AI caches" },
            { "其他谨慎", "Other caution" },
            { "全部 0 项", "All: 0" },
            { "筛选只影响显示，不会改变已经勾选的项目。", "Filters only change what is shown; your selected items stay selected." },
            { "文件年龄阈值", "File age threshold" },
            { "7 天", "7 days" },
            { "14 天", "14 days" },
            { "30 天", "30 days" },
            { "只清理早于 7 天的文件；修改后自动重新扫描。", "Only files older than 7 days. Changing this starts a new scan." },
            { "快捷操作", "Quick actions" },
            { "开始空间盘点", "Start Space Inventory" },
            { "打开扫描目录", "Open scan folder" },
            { "复制扫描摘要", "Copy scan summary" },
            { "只清理白名单内早于阈值的缓存；不确定的项目先不选。", "Allowlisted caches older than the threshold only. When unsure, skip." },

            // Space Inventory
            { "只读遍历 C 盘，找出真正占空间的大目录和大文件。", "Read-only walk of C: to find the largest folders and files." },
            { "开始盘点", "Start Inventory" },
            { "C 盘占用盘点", "C: Drive Usage Inventory" },
            { "耗时", "Elapsed" },
            { "读取错误", "Read errors" },
            { "跳过的链接", "Links skipped" },
            { "还没有完整的空间盘点", "No full space inventory yet" },
            { "按当前年龄阈值扫描缓存只能看到一部分线索。深度盘点会只读遍历 C 盘的顶层目录和大文件，可能需要几分钟（首次会更久）。", "Scanning caches by the current age threshold only shows part of the picture. A deep inventory walks top-level folders and large files on C: read-only; this can take a few minutes (longer the first time)." },
            { "开始盘点 C 盘", "Start C: inventory" },
            { "只读操作 · 不会修改任何文件", "Read-only · No files are modified" },
            { "顶层目录", "Top-level folders" },
            { "按测得大小排序 · 读取受限的数值可能偏低", "Sorted by measured size · values can be low when access is limited" },
            { "最大文件", "Largest files" },
            { "只显示文件占用，不代表可以删除", "Shows file usage only; not a deletion list" },

            // Busy / dialog static copy
            { "正在只读扫描 C 盘…", "Scanning C: (read-only)…" },
            { "只读取文件大小与元数据，不会修改任何文件。", "Reads file sizes and metadata only. Nothing is modified." },
            { "取消扫描", "Cancel scan" },
            { "只取消本次只读扫描，不删除或修改任何文件", "Cancel this read-only scan. No files are deleted or modified." },
            { "重试", "Retry" },
            { "仅预览", "Preview only" },
            { "清理预览", "Cleanup preview" },
            { "返回修改", "Back to edit" },
            { "确认清理", "Confirm cleanup" },

            // Settings page
            { "界面语言与本地数据", "Language and local data" },
            { "界面语言", "Interface language" },
            { "选择后立即生效，下次启动仍会使用该语言。", "Takes effect immediately and is remembered on the next launch." },
            { "简体中文", "Chinese (Simplified)" },
            { "界面、提示与对话框会切换语言；清理引擎生成的 Markdown 报告仍为简体中文。", "The interface, prompts and dialogs switch language. Markdown reports from the cleanup engine remain in Simplified Chinese." },
            { "本地数据", "Local data" },
            { "扫描报告和界面设置只保存在本机，不会联网或上传。", "Scan reports and interface settings stay on this device. Nothing is uploaded." },
            { "打开数据目录", "Open data folder" },
            { "关于", "About" },
            { "只清理白名单内、早于所选年龄阈值的缓存；不会自动删除任何内容。", "Only allowlisted caches older than the selected age threshold are eligible. Nothing is deleted automatically." },

            // Dynamic dialog and state strings
            { "确定", "OK" },
            { "返回", "Back" },
            { "正在清理已确认的项目，请稍候。完成前请不要关闭窗口。", "Cleaning the confirmed items. Do not close the window until this finishes." },
            { "正在深度盘点 C 盘…", "Inventorying C: (read-only)…" },
            { "首次可能需要几分钟，取决于磁盘与文件数量。可随时点「取消扫描」；取消不会修改任何文件。", "The first inventory may take several minutes, depending on the disk and file count. You can click Cancel scan at any time; cancelling never modifies any files." },
            { "已取消扫描 · 未修改任何文件", "Scan cancelled · No files were modified" },
            { "扫描没有完成", "Scan did not finish" },
            { "扫描脚本退出，但没有生成结果文件。", "The scan script exited without producing a result file." },
            { "扫描时出现异常", "Scan error" },
            { "已用时 0 秒", "Elapsed 0 s" },
            { "已用时 {0}", "Elapsed {0}" },
            { "正在取消只读扫描…", "Cancelling read-only scan…" },
            { "马上停止扫描；不会修改或删除任何文件。", "Stopping the scan now. No files are modified or deleted." },
            { "{0} 分 {1} 秒", "{0} min {1} s" },
            { "{0} 秒", "{0} s" },
            { "{0}（退出码：{1}）", "{0} (exit code {1})" },
            { "{0} 项 · 当前可选 {1} 项", "{0} items · {1} available" },
            { "{0} 项 · 仅报告", "{0} items · report only" },
            { "{0} 项安全档 · {1} 项谨慎档", "{0} safe-tier items · {1} caution-tier items" },
            { "可选 {0} / {1}", "Available {0} / {1}" },
            { "共 {0} · 已用 {1}", "Total {0} · Used {1}" },
            { "空间偏紧", "Running low" },
            { "需要留意", "Keep an eye on it" },
            { "空间充足", "Plenty of space" },
            { "只读扫描 · {0}", "Read-only scan · {0}" },
            { "只读扫描完成", "Read-only scan complete" },
            { " · 耗时 {0}", " · Took {0}" },
            { "已选择 {0} 项", "Selected: {0}" },
            { "预计可清理 {0} · 预览前不会删除任何文件", "Reclaimable: {0} · nothing is deleted before preview" },
            { "{0} 项", "{0}" },
            { "预计可清理 {0}", "Reclaimable: {0}" },
            { "  … +{0} 项", " … +{0} more" },
            { "显示 {0} / {1} 项", "Showing {0} / {1}" },
            { "全部 {0} 项", "All: {0}" },
            { "只清理早于 {0} 天的文件；修改后自动重新扫描。", "Only files older than {0} days. Changing this starts a new scan." },
            { "C 盘清理 · 只读扫描摘要", "C Drive Cleaner · Read-only scan summary" },
            { "C 盘可用：{0} / {1}", "Free on C: {0} / {1}" },
            { "安全档：{0} 项 · {1}", "Safe tier: {0} items · {1}" },
            { "谨慎档：{0} 项 · {1}", "Caution tier: {0} items · {1}" },
            { "年龄阈值：仅清理早于 {0} 天的文件", "Age threshold: only files older than {0} days" },
            { "当前已选择：{0} 项", "Currently selected: {0}" },
            { "尚未删除任何文件。", "No files have been deleted." },
            { "已复制到剪贴板 ✓", "Copied to clipboard ✓" },
            { "复制失败，请重试", "Copy failed. Try again." },
            { "重新盘点", "Re-inventory" },
            { "扫描于 {0} · 文件逻辑大小，并非 NTFS 实际分配字节", "Scanned at {0} · logical file size, not NTFS allocated bytes" },
            { "文件逻辑大小，并非 NTFS 实际分配字节", "Logical file size, not NTFS allocated bytes" },
            { "阈值 ≥ {0} MB · 仅报告，不可一键删除", "Threshold ≥ {0} MB · report only; no one-click delete" },
            { "操作未完成", "Action not completed" },
            { "没有更多错误信息。", "No additional error information." },
            { "知道了", "Got it" },
            { "已清理", "Cleaned" },
            { "部分完成", "Partially complete" },
            { "失败", "Failed" },
            { "等待确认", "Awaiting confirmation" },
            { "跳过：需要管理员", "Skipped: administrator required" },
            { "跳过：相关应用正在运行", "Skipped: related app is running" },
            { "跳过：没有符合条件的文件", "Skipped: no eligible files" },
            { "跳过：目录不可用", "Skipped: folder unavailable" },
            { "谨慎档确认", "Caution-tier confirmation" },
            { "请确认你接受这些项目的代价", "Please confirm you accept these trade-offs" },
            { "谨慎档仍可重建，但可能让你下次重新下载或等待更久。", "These caches can be rebuilt, but you may need to download again or wait longer next time." },
            { "谨慎档预计可清理 · 共 {0} 项", "Caution tier · {0} items · estimated reclaimable" },
            { "点「继续预览」后仍然只是只读预览，还需要下一步明确确认才会删除文件。", "Continue to preview only. You will still need a separate final confirmation before any file is deleted." },
            { "我明白，继续预览", "I understand, continue to preview" },
            { "正在生成清理预览…", "Building cleanup preview…" },
            { "正在只读重算符合条件的文件，不会删除任何内容。", "Recounting eligible files read-only. Nothing will be deleted." },
            { "创建清理计划失败", "Could not create the cleanup plan" },
            { "计划脚本没有生成计划文件。", "The planning script did not produce a plan file." },
            { "生成预览失败", "Could not build the preview" },
            { "预览脚本没有生成结果文件。", "The preview script did not produce a result file." },
            { "预览时出现异常", "Preview error" },
            { " / {0} 个文件", " / {0} files" },
            { "预览 · 尚未删除任何文件", "Preview · Nothing deleted yet" },
            { "请核对下面将处理的文件和数量。现在还没有删除任何文件。", "Check the files and counts below. Nothing has been deleted yet." },
            { "预计清理逻辑大小 · {0} 个文件 / {1} 项", "Estimated logical size · {0} files / {1} items" },
            { "点击「确认清理」才会真正删除符合年龄阈值的文件；未选中的项目不会受影响。", "Files older than the age threshold are deleted only after you click Confirm cleanup. Unselected items are not affected." },
            { " 有 {0} 项会被跳过，详见上方状态。", " {0} items will be skipped; see their status above." },
            { "没有可清理的文件", "No eligible files" },
            { "返回重选", "Back to selection" },
            { "正在清理已确认的项目…", "Cleaning the confirmed items…" },
            { "只处理刚才计划里的白名单项目；完成前请不要关闭窗口。", "Only allowlisted items from the confirmed plan are processed. Do not close the window until this finishes." },
            { "清理脚本没有正常完成", "The cleanup script did not finish normally" },
            { "清理脚本没有生成结果文件。", "The cleanup script did not produce a result file." },
            { "清理时出现异常", "Cleanup error" },
            { "清理完成", "Cleanup complete" },
            { "C 盘清理完成", "C: drive cleanup complete" },
            { "有一些文件没有处理", "Some files were not handled" },
            { "没有完成删除", "Deletion did not complete" },
            { "没有删除任何文件", "No files were deleted" },
            { "已按你确认的清单执行；下面是可核对的结果。", "Ran the list you confirmed. These results are verifiable." },
            { "成功删除的文件逻辑大小 · {0} 个文件", "Logical size of deleted files · {0} files" },
            { "• C 盘可用：{0} → {1}（实测 {2}）\n", "• Free on C: {0} → {1} (measured {2})\n" },
            { "• 成功删除 {0} 个文件；失败 {1} 个", "• Deleted {0} files; failed {1}" },
            { "；跳过 {0} 项", "; skipped {0} items" },
            { " · 已删 {0}", " · deleted {0}" },
            { " · 失败 {0} 个", " · failed {0}" },
            { "「删除文件逻辑大小」是成功删除文件的 Length 之和；「可用空间实测变化」来自磁盘读数，可能受系统后台写入影响，两者不保证相等。", "Deleted file logical size is the sum of Length for successfully deleted files. Measured free-space change comes from disk readings and can be affected by background system activity; the two values are not guaranteed to match." },
            { " 被跳过的项目可以稍后重新扫描、选择并再次确认清理。", " Skipped items can be rescanned, selected and confirmed again later." },
            { "完成", "Done" },
            { "找不到报告文件。", "Report file not found." },
            { "无法打开完整报告", "Could not open the full report" },
            { "需管理员 · 将跳过", "Admin · skip" },
            { "{0} 正在运行 · 将跳过", "{0} running · skip" },
            { "谨慎", "Caution" },
            { "安全", "Safe" },
            { "{0} 个文件 · 共 {1}", "{0} files · {1} total" },
            { "符合条件：{0} · {1} 个文件\n目录总占用：{2} · 共 {3} 个文件", "Eligible: {0} · {1} files\nTotal folder usage: {2} · {3} files" }
        };

        private static readonly Dictionary<string, string> ChineseFromEnglish = BuildReverseMap();

        private static Dictionary<string, string> BuildReverseMap()
        {
            Dictionary<string, string> map = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> pair in English)
            {
                if (!map.ContainsKey(pair.Value)) { map[pair.Value] = pair.Key; }
            }
            return map;
        }

        public static string T(string chinese)
        {
            if (!IsEnglish) { return chinese; }
            string english;
            return English.TryGetValue(chinese, out english) ? english : chinese;
        }

        public static string F(string chineseFormat, params object[] args)
        {
            return String.Format(CultureInfo.InvariantCulture, T(chineseFormat), args);
        }

        private static string TranslateCurrent(string current)
        {
            if (current == null) { return null; }
            if (IsEnglish)
            {
                string english;
                return English.TryGetValue(current, out english) ? english : current;
            }
            string chinese;
            return ChineseFromEnglish.TryGetValue(current, out chinese) ? chinese : current;
        }

        /// <summary>Translate the static XAML strings in place, without touching bound text.</summary>
        public static void ApplyStatic(Window window)
        {
            if (window == null) { return; }
            window.Title = TranslateCurrent(window.Title);
            Walk(window);
        }

        private static void Walk(object node)
        {
            DependencyObject dependencyObject = node as DependencyObject;
            if (dependencyObject == null) { return; }
            TextBlock textBlock = dependencyObject as TextBlock;
            if (textBlock != null && BindingOperations.GetBindingExpression(textBlock, TextBlock.TextProperty) == null)
            {
                textBlock.Text = TranslateCurrent(textBlock.Text);
            }
            ContentControl contentControl = dependencyObject as ContentControl;
            if (contentControl != null && contentControl.Content is string)
            {
                contentControl.Content = TranslateCurrent((string)contentControl.Content);
            }
            FrameworkElement element = dependencyObject as FrameworkElement;
            if (element != null && element.ToolTip is string)
            {
                element.ToolTip = TranslateCurrent((string)element.ToolTip);
            }
            foreach (object child in LogicalTreeHelper.GetChildren(dependencyObject))
            {
                if (child is DependencyObject) { Walk(child); }
            }
        }

        private sealed class TargetText
        {
            public string Title;
            public string Description;
            public string Tradeoff;

            public TargetText(string title, string description, string tradeoff)
            {
                Title = title;
                Description = description;
                Tradeoff = tradeoff;
            }
        }

        private static readonly Dictionary<string, TargetText> EnglishTargets = new Dictionary<string, TargetText>
        {
            { "user-temp", new TargetText(
                "User temporary files",
                "Old files in the current user's Temp folder that are past the age threshold.",
                "Apps recreate temporary files when needed. Files in use or modified recently are skipped.") },
            { "windows-temp", new TargetText(
                "Windows temporary files",
                "Old files in the Windows system Temp folder that are past the age threshold.",
                "Requires administrator rights. Files in use or modified recently are skipped.") },
            { "crash-dumps", new TargetText(
                "Application crash dumps",
                "Application crash dump files belonging to the current user.",
                "Keep these if you are still diagnosing an application crash. Otherwise they can be recreated.") },
            { "wer-user", new TargetText(
                "Windows Error Reporting (current user)",
                "Windows Error Reporting archives and queues for the current user.",
                "Error reports help diagnose past crashes. Old reports cannot be submitted again after cleanup.") },
            { "wer-machine", new TargetText(
                "Windows Error Reporting (system)",
                "Windows Error Reporting archives and queues under ProgramData.",
                "Requires administrator rights. Old reports cannot be submitted again after cleanup.") },
            { "windows-update-cache", new TargetText(
                "Windows Update download cache",
                "Cached installer packages for Windows updates that have already been downloaded.",
                "Requires administrator rights. Windows may download updates again later. Pause while an update is in progress.") },
            { "directx-shader-cache", new TargetText(
                "DirectX shader cache",
                "Per-user graphics shader caches. Games and apps rebuild them the next time they run.",
                "The first launch of some games or graphics applications may be slower after cleanup.") },
            { "chrome-cache", new TargetText(
                "Google Chrome cache",
                "Web, code, GPU and Dawn caches for Chrome profiles. Cookies, history and extension data are not included.",
                "Fully exit Chrome first. The first page load after cleanup may be slower. A running browser makes this target be skipped.") },
            { "edge-cache", new TargetText(
                "Microsoft Edge cache",
                "Web, code, GPU and Dawn caches for Edge profiles. Cookies, history and extension data are not included.",
                "Fully exit Edge first. The first page load after cleanup may be slower. A running browser makes this target be skipped.") },
            { "firefox-cache", new TargetText(
                "Firefox cache",
                "cache2 directories for Firefox profiles. Profiles, passwords, bookmarks and extension data are not included.",
                "Fully exit Firefox first. The first page load after cleanup may be slower. A running browser makes this target be skipped.") },
            { "dev-npm-cache", new TargetText(
                "npm cache",
                "npm package download cache (both the current and legacy default locations, when present).",
                "Installing the same packages again will require a fresh download. Packages already installed in projects are not removed.") },
            { "dev-pip-cache", new TargetText(
                "pip cache",
                "Cache of downloaded packages and wheels for pip.",
                "Installing the same packages again will require a fresh download. Installed Python packages are not removed.") },
            { "dev-uv-cache", new TargetText(
                "uv cache",
                "uv package cache.",
                "uv may need to download dependencies again next time.") },
            { "dev-yarn-cache", new TargetText(
                "Yarn cache",
                "Yarn cache (only included where present).",
                "Installing the same packages again will require a fresh download.") },
            { "dev-pnpm-store", new TargetText(
                "pnpm content-addressable store",
                "The global content-addressable store for pnpm.",
                "Packages that are no longer referenced will need to be downloaded again. Content hard-linked by existing projects is usually unaffected; skip this if unsure.") },
            { "dev-nuget-http-cache", new TargetText(
                "NuGet HTTP cache",
                "HTTP response cache for NuGet.",
                "Restoring packages may need to query over the network again. Local package sources are not removed.") },
            { "ai-cursor-cache", new TargetText(
                "Cursor cache",
                "Electron caches, extension package caches and old logs for Cursor.",
                "Exit Cursor first. The first launch or extension load may be slower; extensions may be downloaded again when needed. Only cache folders are cleared; extension files, settings and workspaces are untouched.") },
            { "ai-trae-cache", new TargetText(
                "Trae caches and old logs",
                "Electron caches, extension package caches and old logs for the Trae family (including CN / SOLO).",
                "Exit Trae first. The first launch or extension load may be slower; old logs cannot be used for troubleshooting after cleanup. Workspaces, extension files and settings are untouched.") },
            { "ai-windsurf-cache", new TargetText(
                "Windsurf caches and old logs",
                "Electron caches, extension package caches, crash dumps and old logs for Windsurf.",
                "Exit Windsurf first. The first launch or extension load may be slower; old logs and crash dumps cannot be used for troubleshooting after cleanup.") },
            { "ai-antigravity-cache", new TargetText(
                "Antigravity cache",
                "Electron caches, GPU / shader caches and old logs for Antigravity.",
                "Exit Antigravity first. The first launch or shader-cache rebuild may be slightly slower.") },
            { "ai-qoder-cache", new TargetText(
                "Qoder caches and old logs",
                "Electron caches, extension package caches and old logs for Qoder.",
                "Exit Qoder first. The first launch or extension load may be slower; extension package caches may be downloaded again when needed.") },
            { "ai-devin-cache", new TargetText(
                "Devin cache",
                "Electron caches, GPU caches and old logs for the Devin desktop app.",
                "Exit Devin first. The first launch may be slightly slower.") },
            { "ai-kiro-cache", new TargetText(
                "Kiro cache",
                "Electron caches, GPU caches and old logs for Kiro.",
                "Exit Kiro first. The first launch may be slightly slower.") },
            { "ai-claude-code-cache", new TargetText(
                "Claude Code cache",
                "Claude Code cache and shell-snapshot cache. Sessions, projects, settings, plugins, skills and backups are not included.",
                "Exit Claude Code first. Caches and shell snapshots rebuild when needed. Session history, project memory, skills and configuration are never deleted.") },
            { "ai-codex-cache", new TargetText(
                "Codex caches and old runtimes",
                "Codex cache, .tmp, tmp and old codex-primary-runtime.previous-* runtimes.",
                "Exit Codex first. Temporary data and caches rebuild. Only old runtimes with the previous- prefix match; the active runtime, sessions, memories and sign-in credentials are untouched.") },
            { "ai-dsh-cache", new TargetText(
                "DeepSeek Harness cache",
                "DeepSeek Harness .dsh\\cache plus desktop Electron caches and old logs.",
                "Skipped while DeepSeek Harness is running. Only caches and old logs are cleared; sessions, attachments, skills, profiles, storages and sign-in credentials are not included.") },
            { "ai-workbuddy-cache", new TargetText(
                "WorkBuddy logs and temporary cache",
                "Old logs, shell snapshots, execution traces and desktop logs for WorkBuddy.",
                "Exit WorkBuddy first. Old logs and diagnostic traces cannot be used for troubleshooting after cleanup; sessions, projects and settings are not affected.") }
        };

        private static string TargetField(string id, string chineseFallback, int field)
        {
            if (IsEnglish)
            {
                TargetText text;
                if (EnglishTargets.TryGetValue(id, out text))
                {
                    if (field == 0) { return text.Title; }
                    if (field == 1) { return text.Description; }
                    return text.Tradeoff;
                }
            }
            return chineseFallback;
        }

        public static string TargetTitle(CandidateInfo info)
        {
            return TargetField(info.Id, info.Title, 0);
        }

        public static string TargetDescription(CandidateInfo info)
        {
            return TargetField(info.Id, info.Description, 1);
        }

        public static string TargetTradeoff(CandidateInfo info)
        {
            return TargetField(info.Id, info.Tradeoff, 2);
        }

        public static string TargetTitleById(string id, string chineseFallback)
        {
            return TargetField(id, chineseFallback, 0);
        }
    }
}
