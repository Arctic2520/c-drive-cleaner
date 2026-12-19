# Changelog

## 0.2.0 — 2026-12-19

- 新增 11 个谨慎档 AI 工具缓存目标：Claude Code、Codex、DeepSeek Harness、Cursor、Trae、Windsurf、Antigravity、Qoder、Devin、Kiro、WorkBuddy。只清明确列出的缓存/旧日志/安装包缓存子目录，不碰会话、项目、记忆、设置、扩展本体或凭据。
- 新增针对 AI 缓存目录的安全断言（禁止 sessions / projects / memories / extensions / worktrees / 凭据等路径；Codex 只匹配 previous 运行时）；单元断言增至 170 项。
- 补充 LightC 产品参考与许可边界文档（仅借鉴产品思路，不复制代码、素材或品牌）。

## 0.1.0 — 2026-12-17

首个版本，整合自 2026-12-17 的开源磁盘清理 Agent Skill 调研。

### 新增

- `scan-c-drive.ps1`：只读扫描 16 个内置白名单目标，默认快速扫描；加 `-Inventory` 可盘点 C 盘顶层目录、根目录大文件和 Top N 大文件；生成 `report.md` 与 `scan.json`。
- 读取文件的只读遍历针对 PowerShell 做了原生 C# 加速（Add-Type）；若环境不允许 Add-Type 会自动回退到等价的纯 PowerShell 遍历。
- `new-cleanup-plan.ps1`：仅在用户同意后，用 `-UserConfirmed` 将已选 ID 固化为计划；谨慎档另需 `-AcceptCaution`。
- `invoke-cleanup.ps1`：默认只读预览；`-ConfirmClean` 才按白名单删除符合年龄阈值的普通文件；输出分项结果、逻辑字节与可用空间变化。
- 路径守卫：拒绝盘符根、受保护目录及 Windows 内非白名单子树；整条路径和遍历中的重解析点（junction/symlink）都不跟随。
- 参考文档：安全策略、系统级官方清理指引、开源方案调研与取舍。
- 测试：自包含夹具测试，覆盖路径守卫、junction、年龄过滤、占用文件、只读文件、计划闸门；Windows PowerShell 5.1 下 122 项单元断言 + 32 项端到端断言通过。

### 已知限制

- 仅 Windows 10/11，仅系统盘 C:（按当前系统盘解析）。
- 需要管理员的目标在未提升时跳过；不自动提权。
- 不自动处理休眠、页面文件、WinSxS、Windows.old、回收站、系统还原点；只在报告中提示。
- 只清理白名单内符合年龄阈值的缓存文件，不保证清理后可用空间的精确增量。
