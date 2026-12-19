# C Drive Cleaner

A safety-first Windows C: drive cleanup toolkit: **a native WPF desktop app** plus **an Agent Skill**. Both use the same zero-dependency PowerShell cleanup engine.

[Download the latest release](https://github.com/Arctic2520/c-drive-cleaner/releases/latest)

![C Drive Cleaner desktop app](c-drive-cleaner-desktop/assets/screenshot-overview.png)

![AI tool cache group](c-drive-cleaner-desktop/assets/screenshot-ai-caches.png)

![Interface language setting](c-drive-cleaner-desktop/assets/screenshot-language.png)

## Why this exists

Disk cleanup tools often make “safe to delete” sound easier than it is. Or an AI agent removes a pile of folders and only afterwards does the user find out what was cleared.

This project takes a more deliberate path:

**Read-only scan → show each item and its trade-offs → user selects items → read-only preview → final confirmation → verify results and rescan**

- **Read-only by default.** Scanning never deletes or moves any files.
- **Built-in allowlist.** 27 explicitly defined, regenerable cache targets. The executor accepts target IDs only, never arbitrary paths.
- **Two risk tiers.** 7 safe and 20 caution targets. Caution targets require an extra acknowledgement, for example closing a browser or AI tool and accepting that caches may be downloaded again later.
- **Age threshold, 7 days by default.** Only files last written before the threshold are eligible. The desktop app offers 7 / 14 / 30 days; larger thresholds are more conservative.
- **No link following.** Junctions and symlinks are skipped. Drive roots, System32, the user profile root and similar locations are rejected.
- **Least privilege.** Files that are in use or inaccessible are skipped. No automatic elevation, process killing or system-setting changes.
- **System items are report-only.** Hibernation, page files, WinSxS, Windows.old, the Recycle Bin and restore points receive official manual guidance only.
- **Local-only, zero third-party runtime.** Windows PowerShell 5.1+ and WPF on .NET Framework 4.8, both included with Windows. No network calls, no telemetry.

## Two ways to use it

### 1. Desktop app — double-click to run

Open [`c-drive-cleaner-desktop/`](c-drive-cleaner-desktop/) and double-click the portable `.exe`. No installation is required; keep `engine/` beside the executable.

The desktop app includes:

- a circular C: drive usage gauge and storage-health message;
- candidate cards with risk badges, cost explanations, eligible totals and clickable cards;
- a **right-side action panel** with a live selected-item summary, keyword search, risk/category filters, age threshold and quick actions;
- a separate **AI tool cache** group: Cursor, Trae, Windsurf, Antigravity, Qoder, Devin, Kiro, WorkBuddy, Claude Code, Codex and DeepSeek Harness;
- caution-tier confirmation, a read-only cleanup preview, orange confirmation, a results page and automatic rescan;
- a **Space Inventory** page showing top-level directories and largest files (the first cached run can take a few minutes); elapsed time and a **Cancel scan** action are shown while it runs;
- four interface views: All / Safe / AI cache / Other caution — filtering never changes the current selection;
- a **Settings** page with interface language (English / Simplified Chinese), local data path and an “Open data folder” action;
- complete Markdown report access and clear disabled reasons such as “needs administrator” or “application is running”.

The default data directory is `%LOCALAPPDATA%\CDriveCleaner`; set `CDRIVE_CLEANER_DATA` to override it. See the **[desktop README](c-drive-cleaner-desktop/README.md)** for more screenshots, build instructions and implementation notes.

### 2. Agent Skill — conversational use

Copy the [`windows-c-drive-cleanup`](windows-c-drive-cleanup/) folder into your DeepSeek Harness (DSH) user skills directory, `%USERPROFILE%\.dsh\skills\` (or `$env:DSH_HOME\skills\`).

```powershell
Copy-Item -Recurse .\windows-c-drive-cleanup "$env:USERPROFILE\.dsh\skills\windows-c-drive-cleanup"
```

Its `SKILL.md` follows the Agent Skills convention and also works with other agents that support `SKILL.md`. The included scripts require Windows PowerShell 5.1+ only.

After installation, try:

```text
Use windows-c-drive-cleanup to check my C: drive.
```

The Skill also requires explicit confirmation: scan and report first, create a plan only after the user names target IDs, preview by default, and require the final `-ConfirmClean` flag to execute. It can also be run manually outside the agent:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows-c-drive-cleanup\scripts\scan-c-drive.ps1 `
  -OutputDirectory .\.c-drive-cleanup\scan1
```

See the **[Skill README](windows-c-drive-cleanup/README.md)** and **[SKILL.md](windows-c-drive-cleanup/SKILL.md)** for full details.

## What's new in v0.4.0

- **English + Simplified Chinese interface.** Open **Settings** in the left sidebar, then **Interface language**. The switch is applied immediately without restarting the app and is remembered in `ui-language.txt` inside the data directory.
- **Automatic first-run language.** On a fresh profile the app follows the Windows display language (Chinese → Simplified Chinese, otherwise English). You can override it at any time under Settings.
- **Fully localised desktop shell.** Navigation, hero stats, candidate cards and trade-offs, tooltips, filters, scan states, confirmation dialogs, previews, results and the inventory page all follow the selected language. Cleanup-engine Markdown reports remain Simplified Chinese for now.
- **Settings page.** Also shows the local data path, opens the data folder, and displays the app version.

## What's new in v0.3.0

- **Right-side action panel.** A live selected-item summary shows the item count, estimated size and item names. Selection shortcuts, filters, age settings and quick tools all live in this panel.
- **Search and filters.** Search by name, ID or description. Filter by All / Safe / AI cache / Other caution. A match counter is shown, and an empty result offers one-click filter reset. Filtering only affects what is displayed; it never changes selected items.
- **File age threshold.** Choose 7, 14 or 30 days. Changing it automatically rescans (clearing the previous selection) and remembers the choice; older thresholds are more conservative.
- **Quick actions.** Start the read-only space inventory, open the current scan folder, and copy a plain-text scan summary to the clipboard.

## v0.2.0 highlights

- **AI tool cache cleanup.** 11 caution-tier targets that clear only explicit cache, old log, temporary data and installer caches; sessions, projects, memories, attachments, settings, extensions, backups, worktrees and credentials are never included. Cards are disabled when the related tool is running.
- **Better scan controls.** Elapsed time and Cancel scan during read-only scans and deep inventory; cancelling never modifies or deletes user files and removes the unfinished scan output directory.
- **More feedback.** Scan duration is shown after completion, and AI tool caches are grouped separately from other caution targets.
- **Single instance.** Only one main window exists; launching again activates the existing window.

## Verification

- 170 engine unit assertions and 32 isolated end-to-end assertions pass.
- Desktop UI Automation in an isolated fake `LOCALAPPDATA` covered the full flow: confirming a cleanup removed 2 old test files (6,024 bytes), kept recent files, showed results and automatically rescanned.
- Action-panel regression: search `cursor` showed 1 / 21 items; empty results and filter reset worked; Safe / AI cache / Other caution showed 4 / 11 / 6 of 21 items; selected items survived filtering; changing to a 14-day threshold rescanned and reduced the safe items from 4 to 2, then switching back to 7 days restored 4; the selection summary and scan cancellation worked.
- Real-machine read-only scans and previews were tested, including the caution-tier confirmation → read-only preview → return path for an AI cache item. No real cleanup was confirmed.
- Cancelling a deep inventory was tested: the timer advanced, the previous page returned, no new `scan.json` was produced and no file was deleted.
- A first cold-cache deep inventory once took **325 seconds (5 min 25 s)**; it can now be cancelled at any time.
- Language regression: switching from English to Simplified Chinese and back preserved the current selection and translated the full visible UI (no Chinese characters left in English mode); the choice survived an app restart. English preview, caution and inventory dialogs were also checked.

See the [Skill safety policy](windows-c-drive-cleanup/references/safety-policy.md), [system-level manual cleanup guide](windows-c-drive-cleanup/references/manual-cleanup.md) and [open-source research notes](windows-c-drive-cleanup/references/sources.md) for details.

> Cleanup deletes cache files. Always review the preview and select only items you understand. The project does not promise “zero risk”, and freed disk space is not guaranteed to equal the total logical size of deleted files.

## Repository layout

```text
.
├── c-drive-cleaner-desktop/    # native WPF app, C# source and screenshots
│   ├── engine/                 # bundled cleanup engine (same as Skill scripts)
│   ├── assets/
│   └── src/
└── windows-c-drive-cleanup/    # DSH / Agent Skill
    ├── SKILL.md
    ├── scripts/                # read-only scan, plan, preview/cleanup executor
    ├── references/             # safety policy, manual cleanup, research
    └── tests/                  # unit and end-to-end tests
```

## License

[MIT](LICENSE)
