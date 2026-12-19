# 开源方案调研与设计来源

调研日期：**2026-12-17（Asia/Shanghai）**。星标、fork、更新时间为当日通过 GitHub API/仓库页面读到的近似值，随时会变；星标只代表关注度，不代表代码已经过安全审计。下表是设计参考，不是“官方推荐”或排名保证。

## 第一梯队：直接影响了本技能的设计

| 项目 | 关注度（当日） | 亮点 | 局限 / 未直接照搬的原因 | 本技能借鉴 |
|---|---:|---|---|---|
| [hello-qingshan/skill-c-cleaner](https://github.com/hello-qingshan/skill-c-cleaner) | 426★ · 71 forks · MIT | 覆盖 12 大类 + 扩展诊断；有扫描/清理/迁移/安全/测试目录；v7.3；中文 AI 决策报告与风险分级完整 | 体量大（SKILL.md 约 24 KB，脚本/报告体系复杂）；公开的开放 PR [#4](https://github.com/hello-qingshan/skill-c-cleaner/pull/4) 列出实机发现（报告渲染缺段、虚拟内存段落空值、产物落技能目录、编辑丢 BOM 等）；issue [#2](https://github.com/hello-qingshan/skill-c-cleaner/issues/2) 提到 junction 识别问题 | 风险分级/代价透明、解释型报告、junction 意识（本技能直接跳过所有 reparse point 并在测试中断言） |
| [crrristang726/windows-c-drive-cleanup-skill](https://github.com/crrristang726/windows-c-drive-cleanup-skill) | 109★ · 4 forks · MIT | 隐私优先：无遥测、无网络、无用户数据；先只读清单，按风险分类，删除/移动/改 ACL/卸载必须明示批准；高危 Windows Installer 走隔离并需额外参数 | 偏向“保守分析 + 特定 Installer 隔离”，没有完整白名单缓存清理器 | 只读优先；不联网；未批准不动；高风险项隔离/官方工具而非直接删除 |
| [iziqing/-disk-cleaner](https://github.com/iziqing/-disk-cleaner) | 47★ · 9 forks · MIT | WizTree MFT 秒级扫描 + AI 分析；按高/中/低优先级列清理；有回滚思路；讲解大文件定位 | README 明确声明由 AI 撰写、作者未做人工审查；依赖 WizTree、Python、Claude Code；一些分类（如 IndexedDB、浏览器缓存）需更多判断；旧版为 Claude Code 命令 | 大文件盘点的重要性、分级建议、保留备份/先确认的思想；本技能不自带 WizTree 依赖，改用纯 PowerShell 只读盘点 |
| [zl2237/system-cleanup](https://github.com/zl2237/system-cleanup) | 26★ · 3 forks · MIT | 零依赖 PowerShell 5.1；只读扫描与执行分离；执行器必须拿到 PlanFile；UAC、注册表导出备份、日志、Windows 更新/还原点/休眠/迁移等一套完整流程；有 CI 自检 | 范围很广（环境变量、卸载残留、迁移等），部分功能需要管理员且风险面更大；不是只做 C 盘缓存 | **PlanFile 授权模型**、扫描/执行彻底分离、日志留痕、白名单、不自动提权 |
| [hello-jun/localdiskc-cleaner-skill](https://github.com/hello-jun/localdiskc-cleaner-skill) | 8★ · 1 fork · MIT | 大文件夹 junction 迁移；三级分级、10 项迁移前检查、复制完整性验证、rename 备份、云同步/重定向/BitLocker/文件占用检测 | 自动迁移的边界条件极多（云同步、ACL、加密），本技能不自动执行；其 README 的营销式效果示例不可当作实测承诺 | “迁移优先于删除”的思路，转成手动官方入口建议；清单里不自动搬用户目录 |
| [1181652815-hub/clean-windows-c-drive-skill](https://github.com/1181652815-hub/clean-windows-c-drive-skill) | 6★ · MIT | 只读健康闸门；固定深度安全档；大文件、SHA‑256 精确重复检测、搬运前校验；同时发独立 WPF EXE（未签名，需核对 SHA256） | 功能/可执行文件较重；重复文件删除超出本技能范围、误判代价高；桌面 App 非本技能所需 | 只读检查先行的概念、固定允许档、清单外不删；未引入重复检测与独立 EXE |

## 其他调研对象

| 项目 / 来源 | 关注度（当日） | 一句话评价 |
|---|---:|---|
| [ChenAI-TGF/windows-c-drive-cleaner](https://github.com/ChenAI-TGF/windows-c-drive-cleaner) | 5★ · MIT | PowerShell 白名单缓存清理器，`config/targets.json` 可编辑、safe/caution/dangerous 三级、可选 UAC、逐文件夹前后对比 JSON。借鉴“白名单 + 分级”；本技能把白名单内置到执行器，避免计划文件改路径。 |
| [orzcls/win-disk-cleaner](https://github.com/orzcls/win-disk-cleaner) | 5★ · 2 forks · MIT | 10 模块 PowerShell 脚本 + DryRun，覆盖休眠、WinSxS、还原点等。功能多但把高风险系统操作混进“cleanup”；本技能只把这类操作放只读参考。 |
| [imcjdbt/windows-disk-cleanup](https://github.com/imcjdbt/windows-disk-cleanup) | 1★ · MIT | 纯 SKILL.md 的谨慎向导：先报备、一批一报、迁移优先、每步验证；pagefile 用 WMI、hiberfil 用 powercfg、WinSxS 只走官方 DISM，并列出已知坑。借鉴其谨慎语言和官方路线；未自动执行这些命令。 |
| [weiformal-w/c-drive-clean](https://github.com/weiformal-w/c-drive-clean) | 7★ · 1 fork · 未见许可证元数据 | Python analyzer/cleaner，`--dry-run` 预览；可参考其简单分层。缺许可证元数据，不利直接复用代码，本技能未使用其代码。 |
| [guge0/win-disk-cleaner](https://skillhub.360.com/skills/guge0/win-disk-cleaner)（360 安全技能中心/ClawHub 条目） | 360 站内热度约 0.65 | 任意磁盘清理、HTML 交互报告、调用 npm/pip/docker 自带清理；要生成带清理命令的 HTML 并让用户复制，操作面较宽。仅作广度参考。 |
| [jjflydudu/c-cleaner](https://skillhub.360.com/skills/c-cleaner)（360 安全技能中心） | 360 站内热度约 34.53 | safe/standard/aggressive 分级、`--dry-run`、备份/日志；但该页同时显示“参考文档中的安全须知文件缺失”，AI 审计给出 `suspicious / CONTEXTUAL_POLICY_VIOLATION (HIGH)`（静态与 VirusTotal 又为 clean）。没有把它作为主要基础。 |
| [az9713/claude-skill-disk-cleanup](https://github.com/az9713/claude-skill-disk-cleanup) | 0★ · MIT | WizTree + 三个 PowerShell 脚本 + dry-run/execute 安全模型，小而直白；外部依赖多，采用价值有限。 |

在广泛搜索中还见到 `sklearn`/`macOS` 等其他平台的磁盘清理技能（如 `morehao/agent-skills` 的 disk-cleanup 含 `/Library`、TCC 等 macOS 路径），不符合本技能仅 Windows 的边界，未采用。还有若干 marketplace 条目没有可核验的公开仓库/许可证，未用作主要设计来源。

> 说明：这些项目的 README 有各自的宣传语（如“绝不误删”“首次释放 20–30GB”“一行命令搞定”）。本技能不引用这些效果承诺；可验证的只有本仓库脚本和测试。

## 本技能最终整合出的取舍

### 保留的强项

1. **先只读、后确认**：来自 crrristang 的 privacy-first、zl2237 的扫描/执行分离，以及多数项目的普遍共识。扫描器绝不删除。
2. **白名单 + 风险分级**：来自 ChenAI-TGF、hello-qingshan、zl2237。简化成有明确路径的目标 + 安全/谨慎两档 + 只报告系统项（2026-12-19 增至 27 个，含 11 个 AI 工具缓存谨慎档目标）。
3. **PlanFile 授权记录**：来自 zl2237。计划只记录 ID 和年龄阈值；执行器重新由内置目录解析路径，比“把扫描输出当配置”更不容易被篡改。
4. **重解析点/路径防护**：针对 hello-qingshan issue #2 的类型问题，本技能从第一版就跳过所有 reparse point，路径守卫拒绝盘符根、敏感目录及 Windows 内非白名单子树，测试中有 junction 夹具。
5. **不自动提权**：借鉴多个项目的 UAC 思路，但更保守：非提升时跳过管理员目标，不弹 UAC、不杀进程。
6. **迁移优先于删除，但不自动迁移**：参考 hello-jun、imcjdbt、1181652815-hub，把迁移写进只读建议，避免把高风险 junction 迁移直接交给自动流程。
7. **零外部依赖的 PowerShell 5.1 实现**：参考 zl2237；不依赖 WizTree/Python/Node，也不运行其它项目的脚本。
8. **实测口碑分离**：不引用“20–30GB”“零风险”等营销数字；只报告本机扫描和删除日志能证明的数据。

### 有意不做的事（以及原因）

- 不做注册表清理、启动项优化、重复文件自动删除：收益不确定、误伤风险高，也不是“C 盘缓存清理”的核心。
- 不做全自动一键清理：与用户逐项确认的安全模型冲突。
- 不内置管理员系统操作：休眠、页面文件、WinSxS、还原点、Windows.old、回收站全部只读报告 + 官方手动指引。
- 不引入 GUI/HTML 报告：DSH 是对话式环境，Markdown 更适合直接阅读；减少攻击面和维护量。
- 不复制上述项目的代码：本技能是原创实现，只借鉴公开的安全模型与产品思路。上述项目多数为 MIT；若有直接复用会保留相应许可与版权声明，但当前没有。

## 参考链接

- [hello-qingshan/skill-c-cleaner](https://github.com/hello-qingshan/skill-c-cleaner)
- [crrristang726/windows-c-drive-cleanup-skill](https://github.com/crrristang726/windows-c-drive-cleanup-skill)
- [iziqing/-disk-cleaner](https://github.com/iziqing/-disk-cleaner)
- [zl2237/system-cleanup](https://github.com/zl2237/system-cleanup)
- [hello-jun/localdiskc-cleaner-skill](https://github.com/hello-jun/localdiskc-cleaner-skill)
- [1181652815-hub/clean-windows-c-drive-skill](https://github.com/1181652815-hub/clean-windows-c-drive-skill)
- [ChenAI-TGF/windows-c-drive-cleaner](https://github.com/ChenAI-TGF/windows-c-drive-cleaner)
- [orzcls/win-disk-cleaner](https://github.com/orzcls/win-disk-cleaner)
- [imcjdbt/windows-disk-cleanup](https://github.com/imcjdbt/windows-disk-cleanup)
- [weiformal-w/c-drive-clean](https://github.com/weiformal-w/c-drive-clean)
- [az9713/claude-skill-disk-cleanup](https://github.com/az9713/claude-skill-disk-cleanup)
- [360 安全技能中心：c-cleaner](https://skillhub.360.com/skills/c-cleaner)
- [360 安全技能中心：Win Disk Cleaner](https://skillhub.360.com/skills/guge0/win-disk-cleaner)
- [Skills.sh 安全审计页：pengggxp/skills/windows-c-drive-cleanup](https://www.skills.sh/pengggxp/skills/windows-c-drive-cleanup/security/agent-trust-hub)（另一条同类 skill 的第三方审计，仅供参考）

## 补充：非开源产品参考（2026-12-19）

[Chunyu33/light-c v2.20.0](https://github.com/Chunyu33/light-c/releases/tag/v2.20.0) 是桌面版 v0.2.0 的产品体验参考（例如 AI 工具缓存、扫描取消/计时、单实例）。它采用自定义的 **LightC Source Available License v1.0**，**不是 OSI 认可的开源许可证**；GitHub 将其许可证标为 `Other` / `NOASSERTION`。按该许可证，未经书面许可不得再分发修改版或编译产物，也不得商业化或使用其品牌为修改版背书。

因此本技能只借鉴不受版权保护的产品思路：没有复制 LightC 的源代码、素材、文案或品牌，也没有分发其修改版。新增的 AI 工具缓存目标、路径守卫、测试与文档均为本仓库独立实现和应用；评审摘要见仓库 `docs/lightc-review.md`。本技能自身仍以 MIT 发布。
