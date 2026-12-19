# Changelog

## v0.2.0 — 2026-12-19

### Added

- 11 个 AI 工具缓存谨慎档目标：Claude Code、Codex、DeepSeek Harness、Cursor、Trae、Windsurf、Antigravity、Qoder、Devin、Kiro、WorkBuddy；只允许明确列出的缓存、旧日志、临时数据与安装包缓存子目录。
- 桌面版独立的「AI 工具缓存」分组、进程运行禁用提示、对应代价确认与只读预览。
- 只读扫描 / 深度盘点的「取消扫描」按钮与已用时显示；扫描完成后记录本次耗时；取消后清理本次未完成的扫描输出目录。
- 桌面版单实例：重复启动时激活已有窗口。
- 新增 LightC v2.20.0 产品参考与许可评审（未复制其代码、素材或品牌）。

### Verification

- 引擎单元断言 170 项 + 端到端断言 32 项通过；新增 AI 缓存目录安全断言。
- UI Automation：AI 缓存谨慎确认 → 只读预览 → 返回重选；取消深度盘点；单实例；安全档选择与清空。

### License

- 本项目继续采用 MIT。LightC 是 source-available，不是开源；仅作产品思路参考。

## v0.1.0 — 2026-12-19

- 首个公开版本：`windows-c-drive-cleanup` Agent Skill + 原生 WPF 桌面版（16 个白名单目标）。
