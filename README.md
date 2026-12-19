# C 盘清理 · C Drive Cleaner

**English description:** Safety-first Windows C: drive cleanup — a native WPF desktop app plus an Agent Skill, with read-only scans, whitelisted cache targets, explicit previews, and final confirmation before any deletion.

安全、透明、可确认的 Windows C 盘清理工具：**一个给 AI Agent 用的 Skill**，加上**一个可直接双击运行的原生桌面客户端**。两者共用同一套零第三方依赖的 PowerShell 清理引擎。

打包下载：[Releases](https://github.com/Arctic2520/c-drive-cleaner/releases/latest)

![C 盘清理桌面版主界面](c-drive-cleaner-desktop/assets/screenshot-overview.png)

![AI 工具缓存分组](c-drive-cleaner-desktop/assets/screenshot-ai-caches.png)

## 为什么做这个

C 盘清理常见的问题是：扫描软件把“能删”说得很轻，真正的风险却由用户承担；或者 AI 一股脑删了大量目录，事后才知道清掉了什么。

这个项目采用更保守的流程：

**只读扫描 → 展示项目和代价 → 用户逐项确认 → 只读预览 → 最终确认 → 结果验收与复扫**

- **默认只读**：扫描不会删除或移动任何文件。
- **内置白名单**：只处理 27 个明确列出的可再生缓存目标；执行器只接受目标 ID，不接受任意路径。
- **两档风险**：7 个安全档 + 20 个谨慎档。谨慎档需额外确认（例如关闭浏览器或 AI 工具、下次重新下载缓存）。
- **默认 7 天年龄阈值**：只清理最后修改时间早于阈值的文件；桌面版可在操作面板切到 14 / 30 天（更保守）。
- **不跟随链接**：junction / symlink 一律跳过；拒绝盘符根、System32、用户根目录等路径。
- **权限最小化**：被占用或权限不足的文件跳过；不自动 UAC、不杀进程、不修改系统设置。
- **系统项只报告**：休眠文件、页面文件、WinSxS、Windows.old、回收站、系统还原点仅给出官方手动建议。
- **纯本地、零第三方运行依赖**：PowerShell 5.1+ / WPF（.NET Framework 4.8，Windows 自带）；无联网、无遥测。

## 两种用法

### 1. 桌面版（双击即用）

运行 [`c-drive-cleaner-desktop/C盘清理.exe`](c-drive-cleaner-desktop/C盘清理.exe)。免安装；保持 `engine/` 与 exe 在同一目录即可。

界面包含：

- 环形 C 盘占用仪表与空间状况提示；
- 带风险徽章、代价说明与可清理量的候选卡片（整卡可点选）；
- **右侧操作面板**：实时已选清单与字节数、关键词搜索、按安全档 / AI 缓存 / 其他谨慎筛选、年龄阈值、开始盘点、打开扫描目录、复制扫描摘要；
- 独立的 **AI 工具缓存**分组：Cursor、Trae、Windsurf、Antigravity、Qoder、Devin、Kiro、WorkBuddy、Claude Code、Codex、DeepSeek Harness；
- 谨慎档代价确认、只读清理预览、橙色确认清理、结果页和自动复扫；
- “空间盘点”页：只读查看顶层目录与最大文件（首次可能需要几分钟，取决于文件数和缓存冷热）；加载时显示已用时，可随时**取消扫描**；
- 扫描完成后显示本次耗时；重复双击 exe 只激活已有窗口；
- 完整 Markdown 报告入口，以及“需管理员 / 应用正在运行”等禁用原因提示。

默认数据目录是 `%LOCALAPPDATA%\CDriveCleaner`；也可用环境变量 `CDRIVE_CLEANER_DATA` 覆盖。更多截图、构建方式、实现与测试记录见 **[桌面版 README](c-drive-cleaner-desktop/README.md)**。

### 2. Agent Skill（对话式使用）

把 [`windows-c-drive-cleanup`](windows-c-drive-cleanup/) 目录复制到 DeepSeek Harness（DSH）的用户技能目录 `%USERPROFILE%\.dsh\skills\`（或 `$env:DSH_HOME\skills\`）。

```powershell
Copy-Item -Recurse .\windows-c-drive-cleanup "$env:USERPROFILE\.dsh\skills\windows-c-drive-cleanup"
```

它的 `SKILL.md` 遵循 Agent Skills 约定，也适用于其它支持 `SKILL.md` 的 Agent；内置脚本只依赖 Windows PowerShell 5.1+。

安装后可以直接说：

```text
用 windows-c-drive-cleanup 看看我的 C 盘
```

Skill 同样要求逐项确认：先扫描并报告，在用户点名目标 ID 后才创建计划；默认仍是预览，最后带 `-ConfirmClean` 才执行。也可以脱离 Agent 手动运行：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows-c-drive-cleanup\scripts\scan-c-drive.ps1 `
  -OutputDirectory .\.c-drive-cleanup\scan1
```

完整说明见 **[Skill README](windows-c-drive-cleanup/README.md)** 与 **[SKILL.md](windows-c-drive-cleanup/SKILL.md)**。

## v0.3.0 更新

- **右侧操作面板**：把「已选项目」做成实时摘要，显示项目数量、预计大小和已选名称；选择、筛选、阈值与快捷工具都集中在这一栏。
- **搜索与筛选**：按名称、ID 或说明即时搜索；按「全部 / 安全档 / AI 缓存 / 其他谨慎」过滤；显示匹配数量，无结果时可一键清除筛选。筛选只影响显示，不改动已选项目。
- **文件年龄阈值**：可选 7 / 14 / 30 天，修改后自动重新扫描（清空上一轮选择），并记住上次选择；阈值越久越保守。
- **快捷操作**：开始空间盘点、打开当前扫描目录、复制只读扫描摘要到剪贴板。
- 修复布局紧凑度：候选卡片、仪表和操作面板在 1240×844 内保持同屏；界面版本号同步为 v0.3.0。

## v0.2.0 更新

- **AI 工具缓存清理**：新增 11 个谨慎档目标。只清缓存、旧日志、临时数据与安装包缓存等明确目录；不碰会话、项目、记忆、附件、设置、扩展本体或凭据。正在运行的相关应用会自动禁用对应卡片。
- **扫描可控**：只读扫描 / 深度盘点期间显示计时与「取消扫描」；取消不会修改或删除任何用户文件，并会清理本次尚未完成的扫描输出目录。
- **更完整的反馈**：扫描完成后记录本次耗时，列表用独立分组区分 AI 工具缓存与其他谨慎档。
- **单实例**：只保留一个主窗口，重复双击时激活已有窗口。

## 已验证

- 引擎单元测试 **170 项**、隔离夹具端到端测试 **32 项**全部通过。
- 桌面版通过 Windows UI Automation 在隔离的假 `LOCALAPPDATA` 中走通完整流程：确认清理成功删除 2 个旧测试文件（6,024 字节），保留近期文件，显示结果并自动复扫。
- 操作面板回归：搜索 `cursor` 显示 1 / 21 项、无结果提示与清除筛选、安全档 / AI 缓存 / 其他谨慎分别显示 4 / 11 / 6 项；筛选期间已选项目保持；切换 14 天阈值自动重扫并显示 2 项安全档，切回 7 天后恢复 4 项；已选清单与取消盘点均正常。
- 真实环境完成只读扫描、AI 缓存项目的谨慎确认 → 只读预览 → 返回重选；没有确认真实清理。
- 实测取消深度盘点：计时正常、取消后返回原页面、未生成新的 scan.json、未删除任何文件；单实例互斥与界面截图也已验证。
- 首次冷缓存深度盘点曾实测 **325 秒**（5 分 25 秒）；现在可随时取消，不必等到结束。
- 安全模型、白名单细节和测试记录见 [Skill 安全策略](windows-c-drive-cleanup/references/safety-policy.md)、[系统级手动清理指南](windows-c-drive-cleanup/references/manual-cleanup.md) 与 [开源方案调研](windows-c-drive-cleanup/references/sources.md)。

> 工具会删除缓存文件，请务必先看预览、只勾选自己确认的项目。项目不承诺“零风险”或可用空间增量与删除逻辑大小相等。

## 仓库结构

```text
.
├── c-drive-cleaner-desktop/     # 原生 WPF 桌面版、C# 源码、界面截图
│   ├── C盘清理.exe
│   ├── engine/                  # 内置清理引擎（与 Skill scripts 同步）
│   ├── assets/
│   └── src/
└── windows-c-drive-cleanup/     # DSH / Agent Skill
    ├── SKILL.md
    ├── scripts/                 # 只读扫描、计划、预览/清理执行器
    ├── references/              # 安全策略、官方手动清理、开源调研
    └── tests/                   # 单元与端到端测试
```

## 设计与来源

项目调研了多个开源的 Windows 磁盘清理 Agent Skill，并吸收了它们的优点：只读优先、白名单分级、PlanFile 确认模型、重解析点防护、迁移优先于删除、官方系统工具提示等。没有照搬特定项目的代码；完整对比与取舍见 [sources.md](windows-c-drive-cleanup/references/sources.md)。

## 许可

[MIT](LICENSE)
