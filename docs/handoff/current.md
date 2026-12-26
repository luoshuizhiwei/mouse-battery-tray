# 鼠标电量工具 — 现态

更新：2026-12-26。本页只写「现在是什么、还缺什么、下一步」。按日期的详细记录在 [journal.md](journal.md)（新的在上），更早的专题交接是同目录的 `2026-MM-DD-*.md`。

## 当前正式交付

- 部署目录：`E:\Agent任务\进行中\MouseBattery\app\`，入口 `MouseBattery.exe`，守护进程 `hidmon.exe`。
- 版本 4.6.0.0，运行时 `Build=4.6.0.0-4AA5AD66`。
- EXE SHA256：`4AA5AD6654370D50C5D389BC91697341C74B91B5FF62CB47EEC94856B1B76F57`（2026-12-22 21:26 部署，4.6.0.0）。
- 内嵌 DLL SHA256：`9132CC95DA2656B24B2D55B6075A3879D854DDB14D724B693E1BA62142D5AA9C`（内嵌于 EXE 4AA5AD66，2026-12-22 21:26 部署）。运行时组件目录 `components\<hash>\`；注入每次重新加载，只改托管代码不需要重启 Explorer，改原生代码需要。
- 守护进程 `hidmon.exe` SHA256：`6DE560F21B92AADA2A23237556A1DEC477B6A0BDCE408A55094C8560225CCE50`（2026-12-26 13:26 替换，源码 `ecd34fc`）。
- 回滚备份：`app\MouseBattery-prev-*.exe`，现在有 28 个。按 `tools\Prune-App.ps1` 的策略将保留五个：`E099EC58`（12-22 18:28，趋势卡入口版）、`C242BCB5`、`4A86557B`、`97BEFE60`（4.5.2.0，加趋势卡之前的最后一个版本）、`00CCE6DA`（4.5.1.0）；清理清单待用户确认。
- 自启项（`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`）：`MouseBatteryTray`（工具本身）、`HidMonitor`（守护进程）。
- 数据（`app\data\`）：`history.tsv` 电量历史、`status.txt` 状态、`events.log` 事件、`watchdog.log`、`native-lifecycle.txt`。

## 代码状态

- 本地 `main` 领先 `origin/main`（GitHub `luoshuizhiwei/mouse-battery-tray`，停在 11-17 的 `222dd7a`）9 个提交，未 push；push 需要用户授权。
- 2026-12-26 的提交：`e006716` 看门狗、`36d5cbb` 旧读数保留 + 10248 适配、`7cb62b0` 电量历史与趋势卡（这三个是 12-06 以来留在工作区的工作）、`ecd34fc` 看门狗重写、`d6b10d7` 备份保留策略 + WorkerDiag 轮转，以及其后的文档提交。
- 构建与测试：`pwsh .\test.ps1` = 逻辑 59 + IPC 18 + 恢复 9 + 看门狗 9 + Raw Input canary，2026-12-26 全绿。原生构建工具链在 `E:\Agent任务\进行中\MouseBattery\taskbar-v2\build-tools\Compiler`。
- 部署：`deploy.ps1 -Candidate <exe>`（优雅退出 → 备份 → 复制 → 启动 → 校验 → 回写本页两行哈希 → 清理旧备份）。

## 稳定性证据（截至 2026-12-26）

- 4.6.0.0-4AA5AD66 自 12-22 21:26 连续运行 4 天；近 6 天系统事件日志没有 MouseBattery.exe 或 Explorer 的崩溃记录。
- 最近 14 次登录都在 `start` 后约 2 秒 `attach-ok`；Explorer 重启后 1–2 秒自动恢复。
- 新看门狗 13:26 替换后空闲 CPU 0.0000s/10s；13:27 真机硬杀宿主，同秒拉起，胶囊 2.7 秒恢复。

## 已知缺口与未验证项

按优先级：

1. **候选 EXE `72DC8F23`（原生 `3C69318F`）未部署**：含 `WorkerDiag` 1 MB 轮转、超长日志行保护、互斥量常量。原生改动要重启 Explorer 才生效。候选在 `E:\AgentWork\MouseBattery\review-20261226\candidate\`，`deploy.ps1 -WhatIf` 已通过。
2. **当前正式版（12-22 21:15 的卡片排版）没有实机验收**：当时只做了编译、离线渲染和部署加载。`status.txt` 显示卡片弹出过，观感与点击只有用户能判断。
3. **看门狗关机/注销时不拉起**：未真机验证，需要一次真实关机。下次关机后看 `watchdog.log` 在系统日志 Winlogon 7002 之前有没有新的 `relaunched`。
4. **组件校验失败会变成崩溃循环**：`src/NativeHost.cs:70-74` 发现磁盘上的组件哈希不符就抛 `IOException`，`Main` 不捕获；WER 对话框之后看门狗每 60 秒再拉起一次。首次解压被硬杀会留下半截文件。应当重写而不是抛。
5. **测试门禁不覆盖产品代码与原生算法**：`test.ps1` 不编译 `Program.cs` / `NativeHost.cs`，没有任何 C++ 测试；`native/OwnedCard.h` 的断档、续航、区间统计逻辑零覆盖。12-22 的离线渲染 harness 在仓库外（`E:\AgentWork\MouseBattery\layout-20261222\harness\`），可以收进 `tools\`。
6. **趋势卡的功能缺口**：续航「数据不足」不说明原因（`OwnedCard.h` 的 `EtaText`）；定案文档坑 #8「跳变二次确认」未实现；「最近充电」是最后一个充电采样点，横轴以当前时刻对齐；充电每 1% 记一点，充电频繁时 30 天档会先被 1500 点上限截断。
7. **未验收环境**：多显示器、跨屏 DPI、全屏应用下的悬停卡、鼠标睡满 15 分钟后的收起、暗色主题设置窗。

## 待用户决定

1. **正式目录清理**：`tools\Prune-App.ps1` 预览为删除 23 个备份 + 89 个组件目录，共 109.9 MB。清单在 `E:\AgentWork\MouseBattery\review-20261226\prune-preview.txt`。
2. **部署候选 `72DC8F23`**：需要重启 Explorer。
3. **`C:\ProgramData\MouseBattery\native-worker.txt`（43 MB）**：部署候选后第一次写入会自动轮转成 `.1`；也可以直接清空。
4. **任务区 `E:\Agent任务\进行中\MouseBattery`（3.0 GB）**：`dumps` 772 MB、`heap-rca-20261105` 223 MB、`robust-v3.2` 126 MB、`patch-20261116` 90 MB 属于已结案轮次；`taskbar-v2` 1.5 GB 是仍在用的编译工具链，但放在「进行中」目录里，建议搬到稳定位置。只列了候选，未动。
5. **push 到 GitHub**。

## 下一步

- 不需要用户决定就能做的：把 12-22 的离线渲染 harness 收进 `tools\` 作为原生测试阶段；给 `test.ps1` 加产品编译阶段；`NativeHost.cs` 组件校验失败改为重写；续航原因文案。
- 观察项：下次开机后确认两个自启项仍在约 60 秒后一起启动，`watchdog.log` 没有多余的 `relaunched`。

## 文档索引

- [journal.md](journal.md)：按日期的详细记录（2026-10-29 起）。
- [trend-hover-card.md](../proposals/trend-hover-card.md)：电量历史与趋势卡的开工定案。
- [catppuccin-design.md](../proposals/catppuccin-design.md)：配色与设计约定。
- [heap-corruption-rca.md](../proposals/heap-corruption-rca.md)：11 月堆损坏复盘。
- 部署记录：`E:\Agent任务\进行中\MouseBattery\deploy-record.txt`。
