# C 盘清理 · 桌面版

`windows-c-drive-cleanup` 的可视化桌面客户端。原生 Windows WPF 界面，深色现代风格；基于已经验证过的只读扫描 / 白名单清理引擎，不引入任何第三方运行库、不联网、无遥测。

![清理建议主界面](assets/screenshot-overview.png)

> 界面为实机截图。金额为“文件逻辑大小估算”，不等于清理后可用空间增量。

加载时的只读扫描状态：

![只读扫描加载态](assets/screenshot-loading.png)

新增的 **AI 工具缓存** 分组（谨慎档）：

![AI 工具缓存分组](assets/screenshot-ai-caches.png)

## 直接使用

1. 双击 **`C盘清理.exe`**。免安装、免管理员权限即可启动。
2. 启动后自动做一次 **快速只读扫描**（通常几秒到十几秒）。扫描加载态会显示已用时；只读扫描 / 深度盘点可以随时点「取消扫描」，取消不会修改任何文件。
3. 在“清理建议”中勾选你确认的项目，点击右下角 **预览清理**。
4. 如果有谨慎档项目，会先弹出代价确认；随后出现 **清理预览**，此时仍未删除任何文件。
5. 在预览中核对项目、文件数和预计大小后，点击橙色的 **确认清理** 才会真正删除。
6. 查看结果：可用空间前后读数、已删文件数 / 逻辑大小、失败与跳过情况。点击“完成”后自动重新扫描。

界面按钮、提示和禁用原因：

- **需管理员 · 将跳过**：当前是普通权限，`windows-temp` 等需要管理员的目标会被跳过。要用它们，请在管理员 PowerShell 中启动本程序（或直接使用 [Skill 的 CLI](../windows-c-drive-cleanup/README.md)）。
- **Edge 正在运行 · 将跳过**：检测到浏览器进程时不允许勾选该缓存；完全退出浏览器后“重新扫描”即可。
- **选择安全档**：只选择当前可执行的安全档项目，不会选择需管理员或运行中的项目；**清空选择** 取消全部勾选。
- **完整报告**：在默认 Markdown 查看器里打开本次扫描的完整报告；**重新扫描**：重新做快速只读扫描。
- **空间盘点**（左侧导航）：额外做一次顶层目录 + 大文件 Top 8 的只读盘点。首次冷缓存可能需要几分钟（本机实测约 5 分钟），之后通常会快很多。该页只展示占用，不提供一键删除大文件。
- **AI 工具缓存**：独立分组，包含 Cursor、Trae、Windsurf、Antigravity、Qoder、Devin、Kiro、WorkBuddy、Claude Code、Codex、DeepSeek Harness 共 11 个谨慎档目标。只清缓存、旧日志、临时数据与安装包缓存等明确目录；对应工具正在运行时该卡片会自动禁用。它不会碰会话、项目、记忆、附件、设置、扩展本体、备份、工作树或登录凭据。

程序不会自动清理任何项目。即使全部是“安全档”，也必须由你勾选、预览并再次点击确认。

## 界面设计

- **顶部仪表**：环形占用条、C 盘可用 / 已用容量、空间健康提示（“空间充足”“需要留意”“空间偏紧”）、安全档 / 谨慎档 / 仅报告大项的预估。
- **候选卡片**：安全档、AI 工具缓存、其他谨慎档清晰分组；每项显示名称、ID、档位徽章、风险说明、代价、符合条件的文件数、预计可清理逻辑大小与总占用；整张卡片可点击切换选中状态。
- **谨慎档确认**：仅当选择中包含谨慎档时出现，逐项复述代价（重新下载、先退出应用等），确认后才进入只读预览。
- **清理预览**：列出每个项目符合年龄条件的文件数与大小；主按钮只有在有可清理文件时才可用。
- **结果页**：明确区分“删除文件逻辑大小”和“可用空间实测变化”，不一致时在备注中解释；失败更多时给出状态及原因提示。
- **加载态 / 空态 / 错误态**：扫描、盘点、预览、清理各有专属文案与动画；只读扫描 / 盘点显示已用时并支持取消（取消也会清掉本次未完成的扫描输出目录），出错可重试，不误导为“没有可清理项”。
- **窗口行为**：单一实例；重复双击会激活已有窗口。扫描完成后在概览显示本次耗时。
- **窗口**：自绘深色标题栏，圆角、渐变图标、细滚动条、悬停状态与平滑动效；应用图标由 `src/make_icon.py` 本地生成。

## 数据与隐私

- 默认数据目录：`%LOCALAPPDATA%\CDriveCleaner\scans\<时间戳>\`。每次扫描写入 `report.md` 和 `scan.json`；预览/清理写入 `cleanup-preview-*.json` / `cleanup-result-*.json` 等结果与日志。
- 可用环境变量 `CDRIVE_CLEANER_DATA` 覆盖数据目录（便携测试/隔离运行）。
- 无网络调用；完整文件路径只留在本机报告里，界面只展示任务所需的项目名称/路径。
- 不写注册表、不装服务、不创建开机启动项；删除软件目录即可卸载。
- 调试：设置 `CDRIVE_CLEANER_DEBUG=1` 会在数据目录写 `ui-debug.log` 记录对话框事件（普通使用无需开启）。

## 清理引擎

`engine/` 是 `windows-c-drive-cleanup` Skill 的引擎脚本副本，和 Skill 目录中的版本保持同一实现：

- `scan-c-drive.ps1`：只读扫描 27 个白名单目标（7 安全 + 20 谨慎）和系统概况；`-Inventory` 才做完整盘点。
- `new-cleanup-plan.ps1`：由已确认的候选 ID 生成计划；谨慎档需 `-AcceptCaution`。
- `invoke-cleanup.ps1`：默认预览，只有 `-ConfirmClean` 才删除；按白名单重新解析根路径，不信任计划/扫描 JSON 中的路径。
- `_lib.ps1`：内建白名单、路径守卫、重解析点防护、年龄筛选、只读遍历及删除记录。

界面不会自己拼 `Remove-Item`，也不会接受任意目录；删除动作全部经上述引擎。界面层负责：①用户勾选 → ②（谨慎档）代价确认 → ③只读预览 → ④最终确认 → ⑤结果与复扫。

安全边界与源 Skill 一致：默认 7 天年龄阈值；不跟随 junction / symlink、不结束用户进程、不自动 UAC、不修改系统设置；休眠文件、页面文件、WinSxS、Windows.old、回收站、还原点只在报告中提示。详见 [安全策略](../windows-c-drive-cleanup/references/safety-policy.md) 与 [系统级手动清理指南](../windows-c-drive-cleanup/references/manual-cleanup.md)。

## 技术实现

- C# 5 / WPF / .NET Framework 4.8（Windows 自带）；`C盘清理.exe` 约 163 KB，XAML 作为嵌入资源。
- 源码：
  - `src/Program.cs`：启动、加载 XAML、崩溃日志。
  - `src/Models.cs`：数据模型、JSON 解析、候选卡片 ViewModel。
  - `src/MainWindowController.cs`：UI 事件、异步子进程调用、状态机、对话框和选择逻辑。
  - `src/MainWindow.xaml`：全部界面与样式。
  - `src/make_icon.py`：生成 `CDriveCleaner.ico` 与 256px PNG。
- 重建：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

`build.ps1` 直接调用系统自带的 .NET Framework `csc.exe`，不需要 Visual Studio、.NET SDK 或 Node。运行程序也不需要 Python；Python 仅用于重新生成图标。

界面通过 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File` 子进程调用 `engine` 脚本，并读取 `scan.json` / `cleanup-*.json` 更新视图。扫描、预览、清理和盘点期间 UI 不会卡死；扫描进行中可用 UI 计时器显示耗时并终止只读 PowerShell 进程；清理进行中会拦截关闭窗口，避免留下半途状态。`Program.cs` 用命名互斥量保证单实例，并激活已有窗口。

## 已验证

本机 Windows 11 / Windows PowerShell 5.1 / 2480×1688 物理像素（WPF 1240×844 DIP）：

- 引擎单元测试 170 项、隔离夹具端到端测试 32 项全部通过（详情在 [Skill 的 tests/](../windows-c-drive-cleanup/tests/)）。
- 通过 Windows UI Automation 对桌面版执行了真实界面流程：
  - 启动自动扫描、候选卡片选用、全选/清空、禁用项目正确标记；
  - 安全档直接预览；安全档 + 谨慎档的谨慎确认 → 预览 → 返回；
  - AI 工具缓存分组显示 11 个谨慎档目标；Cursor 缓存可进入谨慎档代价确认 → 只读预览 → 返回重选（“确认清理”按钮可见但没有点击）；
  - 在隔离的假 `LOCALAPPDATA` 夹具中点击 **确认清理**：成功删除 2 个超过年龄阈值的旧文件（6,024 字节逻辑大小），保留 2 个近期文件；结果页显示“清理完成”，点击完成后自动复扫，已选项清空；
  - 因权限或进程被禁用的候选不会进入计划；
  - “空间盘点”空态、加载态、结果页（真实 325 秒，即 5 分 25 秒首次冷缓存盘点）均正常显示；
  - 取消只读深度盘点：计时递增、取消后回到原页面、没有新增 `scan.json`、未完成输出目录被清理、没有删除任何文件；
  - 重复启动只保留一个窗口；扫描完成后概览显示本次耗时。
- 真实环境做过只读扫描与预览；没有真实用户文件被删除。

> 测试记录：开发期间一次自动化脚本误触发了真实环境的“确认清理”路径；由于测试子进程继承 DSH 沙箱的写限制，287 个符合条件文件的删除全部失败，`TotalDeletedFiles = 0`、`TotalDeletedBytes = 0`，随后复查扫描的候选量未变。此后清理测试只在隔离的假 `LOCALAPPDATA` 环境中进行，正常单个 UI 操作未再复现误触发。

## 文件结构

```text
c-drive-cleaner-desktop/
├── C盘清理.exe
├── CDriveCleaner.ico
├── README.md
├── LICENSE
├── build.ps1
├── assets/
│   ├── app-icon-256.png
│   ├── screenshot-overview.png
│   ├── screenshot-loading.png
│   └── screenshot-ai-caches.png
├── engine/                  # 内置清理引擎（PowerShell 5.1+）
├── src/                     # C# / XAML / 图标生成源码
└── tools/
    └── capture-window.ps1   # 开发截图辅助（运行时不使用）
```

## 许可

MIT。界面与桌面外壳为本项目原创；清理引擎来自同仓库的 [windows-c-drive-cleanup](../windows-c-drive-cleanup/) Skill，早期参考的开源方案见 [sources.md](../windows-c-drive-cleanup/references/sources.md)。

本轮产品体验还参考了 [LightC v2.20.0](https://github.com/Chunyu33/light-c/releases/tag/v2.20.0)。它采用自定义的 **LightC Source Available License v1.0**（source-available，不是 OSI 开源）；本项目没有复制其代码、素材、文案或品牌，只独立实现了产品思路。详见 [docs/lightc-review.md](../docs/lightc-review.md)。
