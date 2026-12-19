# Changelog

## v0.4.0 — 2026-12-19

### Added

- Simplified Chinese and English UI language support, selectable in **Settings → Interface language**. The choice applies immediately, is remembered in `ui-language.txt`, and defaults from the Windows display language on first run.
- Localised desktop navigation, hero metrics, candidate cards, descriptions and trade-offs, tooltips, filters, scan states, confirmation dialogs, previews, result dialogs and inventory screens.
- New Settings page with language options, local data location, an Open data folder action and version information.

### Notes

- Cleanup-engine Markdown reports remain Simplified Chinese in this release.
- Verified the English preview / caution / loading flows, restart persistence, full Chinese ↔ English switching, and selection preservation across language changes.

## v0.3.0 — 2026-12-19

### Added

- 右侧操作面板：实时已选清单、预计可清理量、搜索框、四类视图筛选、年龄阈值（7 / 14 / 30 天）与快捷操作。
- 筛选与搜索支持即时匹配数、空结果提示和一键清除；筛选只影响显示，不改变已选项。
- 年龄阈值修改后自动重新扫描并持久化；扫描开始时显式传入 `-MinimumAgeDays`。
- 快捷操作：开始空间盘点、打开当前扫描目录、复制只读扫描摘要。

### Changed

- 桌面版版本号更新为 v0.3.0，更新主界面、加载态与 AI 工具缓存分组截图。
- 将选择 / 清空入口移入右侧操作面板，给候选列表留出更多空间。

## v0.2.0 — 2026-12-19

### Added

- 11 个 AI 工具缓存谨慎档目标：Claude Code、Codex、DeepSeek Harness、Cursor、Trae、Windsurf、Antigravity、Qoder、Devin、Kiro、WorkBuddy；只允许明确列出的缓存、旧日志、临时数据与安装包缓存子目录。
- 桌面版独立的「AI 工具缓存」分组、进程运行禁用提示、对应代价确认与只读预览。
- 只读扫描 / 深度盘点的「取消扫描」按钮与已用时显示；扫描完成后记录本次耗时；取消后清理本次未完成的扫描输出目录。
- 桌面版单实例：重复启动时激活已有窗口。

### Verification

- 引擎单元断言 170 项 + 端到端断言 32 项通过；新增 AI 缓存目录安全断言。
- UI Automation：AI 缓存谨慎确认 → 只读预览 → 返回重选；取消深度盘点；单实例；安全档选择与清空。

## v0.1.0 — 2026-12-19

- 首个公开版本：`windows-c-drive-cleanup` Agent Skill + 原生 WPF 桌面版（16 个白名单目标）。
