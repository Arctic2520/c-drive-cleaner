# windows-c-drive-cleanup

一个为 **Windows 10/11** 打造的保守、可审计的 C 盘清理 Agent Skill。为 DeepSeek Harness 设计，遵循 `SKILL.md` 约定；核心只依赖 Windows PowerShell 5.1+，零第三方模块、零联网。

它的目标不是“一键删得最多”，而是：**先看清楚，再让你决定，只清理确认过的可再生缓存，最后用数据验收。**

## 它解决什么

- **不知道 C 盘被谁占了**：默认快速只读扫描白名单缓存（本机通常几秒到十几秒）；需要时加 `-Inventory` 盘点 C 盘顶层目录、根目录大文件、最大文件；同时报告页面文件、休眠文件等只读线索。
- **敢看不敢删**：扫描本身不删除、不移动任何文件；初始请求不会被当成删除授权。
- **担心 AI 乱删**：执行器只认脚本内置的 27 个白名单目标 ID，不接受任意路径；计划文件只记录选择，路径每次由内置白名单重新解析。
- **删完不知道为什么**：每个目标有风险档、代价、年龄阈值、预计可回收、目录总占用、读取错误与进程状态；执行后记录成功/失败文件数和逻辑字节、可用空间前后变化。

## 核心特性

| 特性 | 做法 |
|---|---|
| 只读优先 | `scan-c-drive.ps1` 只写报告；`invoke-cleanup.ps1` 默认仅预览 |
| 逐项同意 | 只有用户点名确认后，才用 `-UserConfirmed` 创建计划；实际删除还要 `-ConfirmClean` |
| 内置白名单 | 27 个目标：7 个安全档 + 20 个谨慎档（见下表）；计划不接受自定义路径 |
| 年龄门槛 | 默认只清理最后写入早于 7 天的文件；更激进阈值要用户明确要求 |
| 不跟链接 | 任何重解析点（junction / symlink）都不进入；被重定向到其他盘的数据不会被统计或删除 |
| 不碰系统核心 | 拒绝 C 盘根、Windows、用户根目录等；Windows 目录内只允许 `Temp` 与 `SoftwareDistribution\Download` 两个缓存根 |
| 不强行删占用 | 被占用、权限不够或读取失败的文件记录后跳过；不杀进程、不自动 UAC |
| 可审计 | 扫描写入 `scan.json` + `report.md`；执行写入 `cleanup-result-*.json` + `.md` |
| 不混淆口径 | 把“删除文件逻辑大小合计”和“C 盘可用空间实测变化”分开汇报 |
| 本地且轻量 | 无网络请求、无第三方依赖、无遥测；PowerShell 5.1 可用 |

### 内置白名单目标

| 档位 | ID | 项目 |
|---|---|---|
| 安全 | `user-temp` | 当前用户 Temp 旧文件 |
| 安全 | `windows-temp` | Windows Temp 旧文件（需管理员） |
| 安全 | `crash-dumps` | 应用崩溃转储 |
| 安全 | `wer-user` | 当前用户错误报告归档/队列 |
| 安全 | `wer-machine` | 程序数据中的错误报告（需管理员） |
| 安全 | `windows-update-cache` | Windows 更新下载缓存（需管理员） |
| 安全 | `directx-shader-cache` | DirectX / NVIDIA / AMD 用户级着色器缓存 |
| 谨慎 | `chrome-cache` | Chrome 缓存；需先完全退出 Chrome |
| 谨慎 | `edge-cache` | Edge 缓存；需先完全退出 Edge |
| 谨慎 | `firefox-cache` | Firefox `cache2`；需先完全退出 Firefox |
| 谨慎 | `dev-npm-cache` | npm 缓存 |
| 谨慎 | `dev-pip-cache` | pip 缓存 |
| 谨慎 | `dev-uv-cache` | uv 缓存 |
| 谨慎 | `dev-yarn-cache` | Yarn 缓存 |
| 谨慎 | `dev-pnpm-store` | pnpm 内容寻址存储 |
| 谨慎 | `dev-nuget-http-cache` | NuGet HTTP 缓存 |

AI 工具缓存目标（新增 11 项，全部为谨慎档）：

| ID | 工具 | 允许清理的范围（仍受 7 天年龄阈值限制） |
|---|---|---|
| `ai-claude-code-cache` | Claude Code | `.claude\cache`、`.claude\shell-snapshots` |
| `ai-codex-cache` | Codex | `.codex\cache`、`.codex\.tmp`、`.codex\tmp`、`codex-primary-runtime.previous-*` 旧运行时 |
| `ai-dsh-cache` | DeepSeek Harness | `.dsh\cache`、桌面端 Electron 缓存与旧日志 |
| `ai-cursor-cache` | Cursor | Electron 缓存、扩展安装包缓存与旧日志 |
| `ai-trae-cache` | Trae / Trae CN / TRAE SOLO CN | Electron 缓存、扩展安装包缓存与旧日志 |
| `ai-windsurf-cache` | Windsurf | Electron 缓存、扩展包缓存、崩溃转储与旧日志 |
| `ai-antigravity-cache` | Antigravity | Electron 缓存、GPU / 着色器缓存与旧日志 |
| `ai-qoder-cache` | Qoder | Electron 缓存、扩展安装包缓存与旧日志 |
| `ai-devin-cache` | Devin | Electron 缓存、GPU 缓存与旧日志 |
| `ai-kiro-cache` | Kiro | Electron 缓存、GPU 缓存与旧日志 |
| `ai-workbuddy-cache` | WorkBuddy | logs、shell-snapshots、traces 与桌面端 logs |

这些目标只把明确列出的缓存子目录作为根，不会把工具的数据根整目录当作清理根；会话、项目、记忆、附件、设置、登录凭据、扩展本体、备份与工作树不在名单内。对应工具正在运行时会被禁用并在界面显示原因。

“安全档”表示可再生、代价低；“谨慎档”表示需关闭应用或下次要重新下载/重建。**两个档位都必须由用户明确选择，脚本不会自动执行任何一项。** 某台机器上不存在或未安装的目标自动不会出现在候选里。

### 只报告、不自动执行的系统项

休眠文件、虚拟内存页面文件、`Windows.old`、回收站、WinSxS 组件存储、系统还原点。报告会给出大小（能测到的话）与简短提示；正确做法和代价写在 [manual-cleanup.md](references/manual-cleanup.md)，需单独确认后用对应 Windows 官方入口处理。本技能不自动修改这些系统设置。

## 安装到 DeepSeek Harness

把整个 `windows-c-drive-cleanup` 目录放到 DSH 的用户级 skills 目录：

```powershell
$dest = Join-Path $env:DSH_HOME 'skills'   # 未设置 DSH_HOME 时可用 "$env:USERPROFILE\.dsh\skills"
Copy-Item -LiteralPath .\windows-c-drive-cleanup -Destination (Join-Path $dest 'windows-c-drive-cleanup') -Recurse
```

DSH 会把 `<dshHome>/skills` 作为用户技能来源；检测到新技能后，在后续对话或新会话的技能列表中可见。也可以用对话方式让助手把本目录复制过去。

> 安装后如果技能列表尚未刷新，新开一个会话即可。之后可以直接说“用 windows-c-drive-cleanup 看看我的 C 盘”。

## 使用示例

直接对助手说人话即可触发：

```text
C 盘红了，只剩不到 30GB，帮我看看能安全清理什么
```

助手会先只读扫描，再用类似下面的表向你确认（数字仅为示意）：

| ID | 项目 | 预计可清理 | 档位 | 代价 / 条件 |
|---|---|---:|---|---|
| `user-temp` | 用户临时文件 | 1.69 GB | 安全 | 仅 7 天前文件；占用中的跳过 |
| `crash-dumps` | 应用崩溃转储 | 6.7 MB | 安全 | 排查崩溃时可能想保留 |
| `dev-npm-cache` | npm 缓存 | 3.39 GB | 谨慎 | 再装包需重新下载 |

你回复：**“清理 `user-temp` 和 `crash-dumps`。”**

助手才会创建计划、先做预览，再执行并汇报：清理前后可用空间、成功删除的文件数/逻辑大小、失败或跳过项。没有你的明确确认，不会删任何东西。

更多对话：

- “C 盘到底被什么占了？只分析，别删。” → 看磁盘概况、顶层目录、大文件 Top N、只读系统项。
- “只先清安全档的那些项目。” → 必须是在已看到具体候选表后；谨慎档仍需另外点名并接受代价。
- “为什么 `edge-cache` 被跳过了？” → 多半是 Edge 还在运行；关闭后可以重试同一计划。
- “休眠文件 12 GB 能清吗？” → 助手会解释代价与官方做法，另行确认，不会自动运行 `powercfg`。

## 脚本与文件

```text
windows-c-drive-cleanup/
├── SKILL.md                     # Agent 工作流与硬规则
├── README.md
├── CHANGELOG.md
├── LICENSE
├── scripts/
│   ├── _lib.ps1                 # 白名单、路径校验、只读遍历、单根删除、格式化
│   ├── scan-c-drive.ps1         # 只读扫描 → scan.json + report.md
│   ├── new-cleanup-plan.ps1     # 用户确认后 → cleanup-plan.json
│   └── invoke-cleanup.ps1       # 默认预览；-ConfirmClean 才删除；写结果日志
├── references/
│   ├── safety-policy.md         # 安全边界与为什么
│   ├── manual-cleanup.md        # 仅报告的官方系统清理方法
│   └── sources.md               # 开源方案调研与取舍
└── tests/
    └── run-tests.ps1            # 无 Pester 依赖的 PowerShell 测试
```

### 手动运行（不使用助手也可以）

```powershell
$skill = "C:\path\to\windows-c-drive-cleanup"

# 1) 只读扫描
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$skill\scripts\scan-c-drive.ps1" `
  -OutputDirectory "$PWD\.c-drive-cleanup\scan1"

# 2) 阅读报告后，仅对你确认的 ID 创建计划
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$skill\scripts\new-cleanup-plan.ps1" `
  -ScanJson "$PWD\.c-drive-cleanup\scan1\scan.json" -ItemIds "user-temp" `
  -OutputPath "$PWD\.c-drive-cleanup\scan1\plan.json" -UserConfirmed

# 3) 预览（不会删除）
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$skill\scripts\invoke-cleanup.ps1" `
  -PlanPath "$PWD\.c-drive-cleanup\scan1\plan.json"

# 4) 确认无误且用户已明确同意后，实际清理
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$skill\scripts\invoke-cleanup.ps1" `
  -PlanPath "$PWD\.c-drive-cleanup\scan1\plan.json" -ConfirmClean
```

`-AcceptCaution` 只在用户明确接受某个谨慎档项目的代价时与 `new-cleanup-plan.ps1` 一起使用。`-UserConfirmed` 就是“用户已确认”的显式闸门；不要为了省事提前加。需要顶层目录与大文件盘点时，在 `scan-c-drive.ps1` 的调用上加 `-Inventory`；默认快速扫描不会做完整目录遍历。

## 测试

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows-c-drive-cleanup\tests\run-tests.ps1
```

测试不触碰真实缓存：在系统临时目录下创建并自动清理临时夹具，覆盖

- 27 个白名单 ID/档位/路径唯一性与脚本语法、PS 5.1 的 UTF-8 BOM；
- AI 工具缓存全部为谨慎档、路径不含 sessions / projects / memories / extensions / worktrees / 凭据等用户数据目录；Codex 只匹配 previous 运行时；
- 只读遍历的年龄过滤、junction 不跟随、访问错误计数；
- 只删符合条件的普通文件，保留新文件与占用文件；只读属性旧文件可删、目录不删除；
- 计划闸门：无 `-UserConfirmed`、空候选、未确认谨慎档、未知 ID 都被拒绝；
- 创建安全档/谨慎档计划的成功路径与 JSON 字段；
- 盘符根、Windows/System32、用户根、LocalAppData 根等路径被拒绝。

在本机 Windows 11 / Windows PowerShell 5.1 上已通过 170 项单元测试断言和 32 项端到端断言（后者用隔离的假 `LOCALAPPDATA` 跑完整 scan → plan → preview → clean → preview 流程，不触碰真实缓存），并完成真实只读扫描（含新增 AI 工具缓存与 `-Inventory`）与真实默认预览；未删除任何真实用户缓存。

## 设计与限制

- **只做清晰的部分**：不包含注册表清理、重复文件自动删除、卸载/启动项优化、磁盘迁移、休眠/虚拟内存自动调整。
- **不自动迁移**：Junction 迁移很容易因云同步、OneDrive 占位、加密、权限、硬链接和文件被占用而复杂化。本技能只在 `references/manual-cleanup.md` 给应用自带迁移入口的建议，不自动执行链接迁移。
- **不自动提权**：未提升时管理员目标会被跳过；可在管理员终端重试同一计划。不绕过 UAC。
- **不保存文件备份**：白名单里都是可再生的缓存/临时文件，所以直接删除是合理的；它们不是用户资料。需要保留的文档/聊天记录/存档永远不该被指向这些目标。谨慎档清理前可先关闭相关应用。
- **只针对系统盘 C:**：不处理其他盘。脚本读取 `.NET DriveInfo` 与文件系统元数据；不使用 WMI/CIM（在受限环境下也可用）。
- **实际报告以你的机器为准**：不同机器候选项、可释放量、权限结果会不同。

## 开源参考

设计时调研了 2026-12-17 时点的多个开源 Agent Skill，重点参考了它们的安全模型与工程取舍（不是照搬代码）。详见 [references/sources.md](references/sources.md)。

2026-12-19 的桌面版 v0.2.0 优化另参考了 [LightC v2.20.0](https://github.com/Chunyu33/light-c/releases/tag/v2.20.0) 的产品思路。它使用自定义 **LightC Source Available License v1.0**（source-available，不是 OSI 开源），所以本项目没有复制其代码、素材、文案或品牌，只独立实现了兼容的安全缓存思路；评审摘要见 [docs/lightc-review.md](https://github.com/Arctic2520/c-drive-cleaner/blob/main/docs/lightc-review.md)。

本技能自身原创代码采用 MIT License；第三方项目名称与思路仅作来源说明，不包含其代码或商标授权。
