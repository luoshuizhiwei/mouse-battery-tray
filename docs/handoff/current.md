# 鼠标电量工具 — 现态

更新：2026-12-26。本页只写「现在是什么、还缺什么、下一步」。按日期的详细记录在 [journal.md](journal.md)（新的在上），更早的专题交接是同目录的 `2026-MM-DD-*.md`。

## 当前正式交付

- 部署目录：`E:\Agent任务\进行中\MouseBattery\app\`，入口 `MouseBattery.exe`，守护进程 `hidmon.exe`。
- 版本 4.6.0.0，运行时 `Build=4.6.0.0-FCBCBA11`。
- EXE SHA256：`FCBCBA113B1C016E54D37AEE720128BEF66F17582A680086108A972086ABC8C8`（2026-12-26 14:36 部署，4.6.0.0）。
- 内嵌 DLL SHA256：`606AF3D6AD02922D10EE110CA6DD4C6E95778787FD439990490C2FE300CC4D60`（内嵌于 EXE FCBCBA11，2026-12-26 14:36 部署）。运行时组件目录 `components\<hash>\`；只改托管代码不需要重启 Explorer，改原生代码也不需要（新 DLL 随下次注入接管），但旧 DLL 的映像会留在 Explorer 里直到下次登录。
- 守护进程 `hidmon.exe` SHA256：`6DE560F21B92AADA2A23237556A1DEC477B6A0BDCE408A55094C8560225CCE50`（2026-12-26 13:26 替换，源码 `ecd34fc`）。
- 回滚备份 `app\MouseBattery-prev-*.exe`（5 个，由 `tools\Prune-App.ps1` 维护：最近 3 个 + 每个版本号的最后一个）：`4AA5AD66`（12-22 21:26 的版本）、`E099EC58`、`4A86557B`、`97BEFE60`（4.5.2.0，加趋势卡之前的最后一个版本）、`00CCE6DA`（4.5.1.0）。组件目录 6 个。
- 自启项（`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`）：`MouseBatteryTray`（工具本身）、`HidMonitor`（守护进程）。
- 数据（`app\data\`）：`history.tsv` 电量历史、`status.txt` 状态、`events.log` 事件、`watchdog.log`、`native-lifecycle.txt`。

## 代码状态

- 远程：GitHub `luoshuizhiwei/mouse-battery-tray`。2026-12-26 用户授权 push；是否已同步以 `git status -sb` 为准（`## main...origin/main` 后面没有 ahead 即已同步）。
- 2026-12-26 的提交：`e006716` 看门狗、`36d5cbb` 旧读数保留 + 10248 适配、`7cb62b0` 电量历史与趋势卡（这三个是 12-06 以来留在工作区的工作）、`ecd34fc` 看门狗重写、`d6b10d7` 备份保留策略 + WorkerDiag 轮转、`b1fdd03` 文档拆分、`86cd4b9` 工具链迁出，以及其后的交接更新。
- 构建与测试：`pwsh .\test.ps1` = 逻辑 59 + IPC 18 + 恢复 9 + 看门狗 9 + Raw Input canary，2026-12-26 部署后全绿。
- 工具链（已迁出任务区）：编译器在 `E:\AgentWork\MouseBattery\toolchain\taskbar-v2`（`build-tools\Compiler`、`downloads\Windhawk`）；崩溃转储分析用的 DbgEng + symsrv 在 `E:\AgentWork\MouseBattery\toolchain\dump-analysis`（源码 `dump-console.cpp` 在其中，未编译）。
- 部署：`deploy.ps1 -Candidate <exe>`（优雅退出 → 备份 → 复制 → 启动 → 校验 → 回写本页两行哈希 → 清理旧备份）。
- 构建产物特性：同一源码每次构建的 DLL 哈希都不同（lld 并行计算的 build-id），且 DLL 的 `.rdata` 内嵌构建时编译器的工作目录和输出文件名。代码本身是确定的。

## 稳定性证据（截至 2026-12-26）

- 上一版 4.6.0.0-4AA5AD66 自 12-22 21:26 连续运行 4 天；近 6 天系统事件日志没有 MouseBattery.exe 或 Explorer 的崩溃记录。
- 最近 14 次登录都在 `start` 后约 2 秒 `attach-ok`；Explorer 重启后 1–2 秒自动恢复。
- 新看门狗 13:26 替换后空闲 CPU 0.0000s/10s；13:27 真机硬杀宿主，同秒拉起，胶囊 2.7 秒恢复。
- FCBCBA11 14:36 部署：新实例启动后 2.2 秒 `attach-ok`，看门狗 5 秒内重新接管且未误拉起；新原生代码已在 Explorer 里运行（诊断日志被它的轮转逻辑转存）。

## 已知缺口与未验证项

按优先级：

1. **当前卡片的实机验收**：12-22 21:15 的排版只做过编译、离线渲染和部署加载；今天部署的新构建同样没有做过悬停与点击的实机检查。观感与交互只有用户能判断。
2. **看门狗关机/注销时不拉起**：未真机验证，需要一次真实关机。下次关机后看 `watchdog.log` 在系统日志 Winlogon 7002 之前有没有新的 `relaunched`。
3. **组件校验失败会变成崩溃循环**：`src/NativeHost.cs:70-74` 发现磁盘上的组件哈希不符就抛 `IOException`，`Main` 不捕获；WER 对话框之后看门狗每 60 秒再拉起一次。首次解压被硬杀会留下半截文件。应当重写而不是抛。
4. **测试门禁不覆盖产品代码与原生算法**：`test.ps1` 不编译 `Program.cs` / `NativeHost.cs`，没有任何 C++ 测试；`native/OwnedCard.h` 的断档、续航、区间统计逻辑零覆盖。12-22 的离线渲染 harness 在仓库外（`E:\AgentWork\MouseBattery\layout-20261222\harness\`），可以收进 `tools\`。
5. **趋势卡的功能缺口**：续航「数据不足」不说明原因（`OwnedCard.h` 的 `EtaText`）；定案文档坑 #8「跳变二次确认」未实现；「最近充电」是最后一个充电采样点，横轴以当前时刻对齐；充电每 1% 记一点，充电频繁时 30 天档会先被 1500 点上限截断。
6. **未验收环境**：多显示器、跨屏 DPI、全屏应用下的悬停卡、鼠标睡满 15 分钟后的收起、暗色主题设置窗。

## 仍待用户决定

1. **交付目录本身在「进行中」任务区里**：`E:\Agent任务\进行中\MouseBattery\app\`。按清理惯例整个任务区有被当成过期任务的风险。迁出需要同时改两个自启项、看门狗的自注册路径，以及 `deploy.ps1`、`tools\Prune-App.ps1`、`tools\Check-TaskbarSupport.ps1` 的默认值。本次没动。
2. **`E:\MouseBattery\dumps`（约 984 MB）**：11-14/16 的 5 个崩溃转储，从未分析过；它是 WER `LocalDumps\MouseBattery.exe` 的现行 `DumpFolder`。崩溃问题已于 11-16 解决，是否清理由用户决定。
3. **`C:\ProgramData\MouseBattery\native-worker.txt.1`（43 MB）**：今天轮转出来的旧日志，几乎全是已修掉的 `root-ok` 刷屏行。
4. **任务区剩余的小体积已结案目录**：`appearance-v3`、`deep-fixes-20261105`、`deep-review-20261105`、`diagnose-20261116`、`robust`、`soft-colors-20261106`、`track-flicker-20261106`、`ui-refine-20261106`、`design-sheet`（34 MB），合计约 70 MB。不在本次清单里，未动。
5. **公开仓库里有设备序列号**：11 月的提交把两只鼠标的序列号写进了交接文档（GitHub 上已存在）。是否处理由用户决定。

## 下一步

- 不需要用户决定就能做的：把 12-22 的离线渲染 harness 收进 `tools\` 作为原生测试阶段；给 `test.ps1` 加产品编译阶段；`NativeHost.cs` 组件校验失败改为重写；续航原因文案。
- 观察项：下次开机后确认两个自启项仍在约 60 秒后一起启动，`watchdog.log` 没有多余的 `relaunched`。

## 文档索引

- [journal.md](journal.md)：按日期的详细记录（2026-10-29 起）。
- [trend-hover-card.md](../proposals/trend-hover-card.md)：电量历史与趋势卡的开工定案。
- [catppuccin-design.md](../proposals/catppuccin-design.md)：配色与设计约定。
- [heap-corruption-rca.md](../proposals/heap-corruption-rca.md)：11 月堆损坏复盘（其中「4 个原 dump 完整保留」自 2026-12-26 起不再成立，见 journal）。
- 部署记录：`E:\Agent任务\进行中\MouseBattery\deploy-record.txt`。
