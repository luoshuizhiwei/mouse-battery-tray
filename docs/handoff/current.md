# 鼠标电量工具 — 现态

更新：2026-12-26 22:25。本页只写「现在是什么、还缺什么、下一步」。按日期的详细记录在 [journal.md](journal.md)（新的在上），更早的专题交接是同目录的 `2026-MM-DD-*.md`。

## 当前正式交付

- 部署目录：`D:\Application\MouseBattery\`，入口 `MouseBattery.exe`，守护进程 `hidmon.exe`。2026-12-26 15:23 从旧任务目录迁入；新目录正常启动并附着。
- 版本 4.6.0.0，运行时 `Build=4.6.0.0-4F310822`（2026-12-26 22:25 更新）。
- EXE SHA256：`4F310822E8F2CCFC03F966399BB8CDC5D4FDD16E2298EEBE6038F195F792E090`（2026-12-26 22:25 部署，4.6.0.0）。
- 内嵌 DLL SHA256：`D17C76B718A051124EA7DFD2AE77B3D5911E82F67A52840DD2DA23C0340B787B`（内嵌于 EXE 4F310822，2026-12-26 22:25 部署）。
- 守护进程 `hidmon.exe` SHA256：`6DE560F21B92AADA2A23237556A1DEC477B6A0BDCE408A55094C8560225CCE50`（2026-12-26 13:26 替换，源码 `ecd34fc`）。
- 回滚备份 `D:\Application\MouseBattery\MouseBattery-prev-*.exe`（9 个）：`693AB65F`（22:13 版）、`14031304`（21:38 版）、`9A706B6A`（21:27 版）、`FCBCBA11`（14:36 版）、`4AA5AD66`（12-22 21:26 版）、`E099EC58`、`4A86557B`、`97BEFE60`（4.5.2.0）、`00CCE6DA`（4.5.1.0）。组件目录 10 个；本轮四次部署均使用 `-NoPrune`，未清理备份或组件。
- 自启项（`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`）：`MouseBatteryTray`（工具本身）、`HidMonitor`（守护进程）。
- 数据（`data\`）：`history.tsv` 电量历史、`status.txt` 状态、`events.log` 事件、`watchdog.log`、`native-lifecycle.txt`。迁移前后 `history.tsv` 均为 120 行。
- 旧目录 `E:\Agent任务\进行中\MouseBattery\app\` 只剩两份仍映射在 Explorer 中的 `MouseBattery.Native.dll`（`606AF3D6…`、`9132CC95…`）；其余交付文件已迁出。未重启 Explorer，待下次登录映像释放后再清掉这两份残留。

## 代码状态

- 远程：GitHub `luoshuizhiwei/mouse-battery-tray`。2026-12-26 用户授权 push；是否已同步以 `git status -sb` 为准（`## main...origin/main` 后面没有 ahead 即已同步）。
- 2026-12-26 的提交：`e006716` 看门狗、`36d5cbb` 旧读数保留 + 10248 适配、`7cb62b0` 电量历史与趋势卡（这三个是 12-06 以来留在工作区的工作）、`ecd34fc` 看门狗重写、`d6b10d7` 备份保留策略 + WorkerDiag 轮转、`b1fdd03` 文档拆分、`86cd4b9` 工具链迁出，以及其后的交接更新。
- 构建与测试：`test.ps1 -ArtifactRoot <任务输出目录>` 现在覆盖逻辑 65 + IPC 18 + 恢复 9 + 看门狗 9 + NativeHost 文件恢复 7 + 原生趋势/解析/断段 36 + 渲染 15 场景 + 原生 DLL 编译 + 完整应用编译 + Raw Input canary。2026-12-26 22:25 全绿；canary 3 只鼠标、0 失败。对应 EXE SHA256 `4F310822E8F2CCFC03F966399BB8CDC5D4FDD16E2298EEBE6038F195F792E090` 和内嵌 DLL SHA256 `D17C76B718A051124EA7DFD2AE77B3D5911E82F67A52840DD2DA23C0340B787B` 已于 22:25 部署；进程 PID 30968，`Build=4.6.0.0-4F310822`、`Native=initialized`。完整日志在 `E:\AgentWork\MouseBattery\review-20261226\card-layout-final-20261226\`，预览在 `E:\AgentWork\MouseBattery\review-20261226\card-layout-final-preview2-20261226\scenes\15-trend24-flat-dark.png`。
- 离线渲染实现位于 `tools\NativeCardRender.cpp` / `tools\Test-NativeCardRender.ps1`，使用合成数据，不接触 Explorer 或正式共享映射。
- 工具链（已迁出任务区）：编译器在 `E:\AgentWork\MouseBattery\toolchain\taskbar-v2`（`build-tools\Compiler`、`downloads\Windhawk`）；崩溃转储分析用的 DbgEng + symsrv 在 `E:\AgentWork\MouseBattery\toolchain\dump-analysis`（源码 `dump-console.cpp` 在其中，未编译）。
- taskbar 符号缓存：`E:\AgentWork\MouseBattery\toolchain\symbols`，5 个文件、19,318,646 bytes；旧 `evidence\pdb` 源目录已消失。
- 部署：`deploy.ps1 -Candidate <exe>` 默认部署到 `D:\Application\MouseBattery`（优雅退出 → 备份 → 复制 → 启动 → 校验 → 回写本页两行哈希 → 清理旧备份）。
- `src\NativeHost.cs` 现在先写并核验 `.partial` 文件再提升到组件路径；原组件哈希不符时改用经校验的 `MouseBattery.Native.recovered.dll`，不再因残缺文件直接抛错触发看门狗循环。
- 本轮未提交改动包含路径迁移、测试门禁、NativeHost 恢复逻辑、续航原因文案、趋势页排版和交接文档；候选版已部署，源码尚未提交或推送。
- 构建产物特性：同一源码每次构建的 DLL 哈希都不同（lld 并行计算的 build-id），且 DLL 的 `.rdata` 内嵌构建时编译器的工作目录和输出文件名。代码本身是确定的。

## 稳定性证据（截至 2026-12-26）

- 上一版 4.6.0.0-4AA5AD66 自 12-22 21:26 连续运行 4 天；近 6 天系统事件日志没有 MouseBattery.exe 或 Explorer 的崩溃记录。
- 最近 14 次登录都在 `start` 后约 2 秒 `attach-ok`；Explorer 重启后 1–2 秒自动恢复。
- 新看门狗 13:26 替换后空闲 CPU 0.0000s/10s；13:27 真机硬杀宿主，同秒拉起，胶囊 2.7 秒恢复。
- FCBCBA11 14:36 部署：新实例启动后 2.2 秒 `attach-ok`，看门狗 5 秒内重新接管且未误拉起；新原生代码已在 Explorer 里运行（诊断日志被它的轮转逻辑转存）。
- 15:23 迁移后由 `D:\Application\MouseBattery\MouseBattery.exe` 启动，`Startup=True`；15:23:54.576 `start`，15:23:57.156 `attach-ok`（约 2.6 秒），看门狗从新目录接管。

## 已知缺口与未验证项

按优先级：

1. **当前卡片的实机验收**：2026-12-26 22:25 新构建已启动、`attach-ok` 与 Build 校验通过；桌面自动化未暴露任务栏悬停卡片窗口，实际悬停、点击和切换页签的视觉效果仍未截屏核验。离线预览在本轮 E 盘证据目录中。
2. **看门狗关机/注销时不拉起**：未真机验证，需要一次真实关机。下次关机后看 `watchdog.log` 在系统日志 Winlogon 7002 之前有没有新的 `relaunched`。
3. **测试门禁的边界**：现在有 NativeHost 文件恢复测试、趋势/共享历史解码/绘图断段断言，以及 15 个合成渲染场景；渲染门禁只核对 PNG 写出，不做像素基线比较。命名映射的真实读写时序与 Explorer 内交互仍未由这些离线测试覆盖。
4. **趋势卡的数据策略**：≥10 个百分点跳变现在要连续两次读到同一值才写入历史，实时电量显示不延迟。30 天按 30 分钟心跳约需 1440 点，1500 上限只给约 60 个变化点余量，超出后会从最旧处裁掉，实际覆盖期会短于 30 天；上限处理待定。「最近充电」仍取最后一个充电采样点，横轴以当前时刻对齐。
5. **未验收环境**：多显示器、跨屏 DPI、全屏应用下的悬停卡、鼠标睡满 15 分钟后的收起、暗色主题设置窗。

## 仍待用户决定

1. **`E:\MouseBattery\dumps`（约 984 MB）**：11-14/16 的 5 个崩溃转储，从未分析过；它是 WER `LocalDumps\MouseBattery.exe` 的现行 `DumpFolder`。崩溃问题已于 11-16 解决，是否清理由用户决定。
2. **`C:\ProgramData\MouseBattery\native-worker.txt.1`（43 MB）**：今天轮转出来的旧日志，几乎全是已修掉的 `root-ok` 刷屏行。
3. **任务区剩余的小体积已结案目录**：`appearance-v3`、`deep-fixes-20261105`、`deep-review-20261105`、`diagnose-20261116`、`robust`、`soft-colors-20261106`、`track-flicker-20261106`、`ui-refine-20261106`、`design-sheet`（34 MB），合计约 70 MB。不在本次清单里，未动。
4. **公开仓库里有设备序列号**：11 月的提交把两只鼠标的序列号写进了交接文档（GitHub 上已存在）。是否处理由用户决定。

## 下一步

- 后续可做：决定 1500 点上限的处理（提高预算或按时间压缩，保留 30 天的取舍不同）。跳变确认、共享历史解析和绘图断段已有直接测试；当前没有部署。
- 观察项：下次开机后确认两个自启项仍在约 60 秒后一起启动，`watchdog.log` 没有多余的 `relaunched`。
- 旧任务目录两份 DLL：下次登录后核对 Explorer 已释放旧映像，再删除残留文件和空目录。

## 文档索引

- [journal.md](journal.md)：按日期的详细记录（2026-10-29 起）。
- [trend-hover-card.md](../proposals/trend-hover-card.md)：电量历史与趋势卡的开工定案。
- [catppuccin-design.md](../proposals/catppuccin-design.md)：配色与设计约定。
- [heap-corruption-rca.md](../proposals/heap-corruption-rca.md)：11 月堆损坏复盘（其中「4 个原 dump 完整保留」自 2026-12-26 起不再成立，见 journal）。
- 部署记录：`D:\Application\MouseBattery\deploy-record.txt`。
