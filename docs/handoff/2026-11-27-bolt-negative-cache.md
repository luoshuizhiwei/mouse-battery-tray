# 2026-11-27 Bolt 接收器「未检测到受支持的鼠标」定格修复

## 症状

用户报「又无法识别鼠标」：M750 L 经 Bolt 接收器（`USB\VID_046D&PID_C548`，在位且鼠标可正常移动）时，设置页显示「鼠标设备未连接 / 暂无电量 / 未检测到受支持的鼠标」。同一时刻用 `MouseBattery.exe --diagnose` 起一个新进程，却能读到 `OK Signature Plus M750 L 85% 未充电 Bolt 接收器`——设备没问题，是常驻进程的状态坏了。

## 根因（两个，都在 `src/Battery.cs`）

1. **Bolt 扫描的否定结果被永久缓存**（主因）。`BatterySource.BoltIndices` 扫 1/2/3 号配对索引，扫完无条件 `boltSweep[receiver.Path]=cached`，扫不到时缓存的是空数组。开机后首次扫描若碰上鼠标休眠或接收器被别的 HID++ 客户端占用（本机常驻 G HUB updater + Logi Options+ agent），空结论就定格；此后每 5–10 s 的轮询都命中空缓存直接 `continue`，永远报「未检测到受支持的鼠标」，直到进程重启或接口路径变化。
2. **半途失败的发现流程会污染后续轮询**（次因）。`Read()` 在 identity 之后就先写 `e.Unit`，若随后 `Feature(0x1004)` 或 capability 查询超时，条目已带 Unit；下一轮 `discover=e.Unit==null` 判为 false，跳过发现直接 `Query(addr, e.Feature==0, …)` 去查 feature 0，永远读不到电量。

## 修复

- miss 不再永久缓存：命中才写 `boltSweep`；miss 记 `boltRetryAt`，5 s 内不重扫（保留有界节奏），之后重扫。
- 接收器从候选集合消失时（重插换路径或拔掉）清空 `boltSweep`/`boltRetryAt`，避免旧 miss 跨重连存活。
- 发现成功后才一次性发布 `e.Name / e.Unit / e.Gaming / e.Feature`，`discover` 改判 `e.Feature==0`。
- 接收器在位但扫不到配对鼠标时给准确文案「接收器在位但未扫到已配对鼠标」，不再复用误导性的「未检测到受支持的鼠标」。

## 验证

- `test.ps1` 修复前：9 项恢复检查里 5 项失败——`feature timeout recovers`、`capabilities timeout recovers`、`partial discovery never queries feature zero`、`Bolt wake retries its negative discovery`、`same-path receiver reconnect invalidates negative cache`。这批用例是 9993e95（Codex 并行轮登记）写下的契约，Bolt 实现（22d03a6）落地后一直没满足，套件处于红态。
- 修复后：56 逻辑 + 18 IPC + 9 恢复 + Raw Input 2 节点 canary 全通过，0 失败。
- 新构建 `--diagnose` 实测 `OK Signature Plus M750 L 85% 未充电 Bolt 接收器 unit=CD-4C-7D-86`；部署后设置页实拍 85%，PID 43772 存活。

## 部署与回滚

- 安装位 `E:\Agent任务\进行中\MouseBattery\app\MouseBattery.exe`，新 EXE SHA256 `943831861F584B3A5E4EFA360A3AA3D255A87F578497101F9B1C31B42E178AC1`（旧版 `414EBF86…`）。
- 旧 EXE 备份：`app\MouseBattery-prev-414EBF86.exe`、`E:\AgentWork\mb-diag\backup\MouseBattery-prev-414EBF86.exe`。
- 部署方式：`--exit` 优雅退出 → 等待进程消失 → 复制 → `--background` 启动；未强杀覆盖。
- 原生组件未变（沿用 `1560353…` 的 `MouseBattery.Native.dll`），未触碰任务栏适配与主题。

## 未验证 / 剩余风险

- 真机「开机时鼠标休眠 → 稍后唤醒」的端到端复现没做（无手段强制首扫超时），恢复契约由脚本化 HID 边界的 9 项检查覆盖；真实唤醒路径属于同一条重扫逻辑。
- `src/Battery.cs` 的改动未提交（工作树另有 11-20 遗留的原生改动）。
- 若接收器被第三方软件长期独占 HID++，现在会每 5 s 重扫一次并报准确文案，但仍读不到电量——属于外部占用，不是本 bug。

## 追加：设置页卡片 4 Hz 空转重绘（闪动）修复

- 用户在同一轮里指出设备卡片「有点闪动」。`Tick` 每 250 ms 调 `RefreshDisplay` → `UpdateManagerDisplay`，其中 `managerReadout.Invalidate()`、`managerTrack.Invalidate()`、`positionPicker.Invalidate()`、`chip.Invalidate()` 都是无条件执行；`managerReadout`/`managerTrack` 是 `BackColor=Transparent` 的普通 `Panel`（无 `OptimizedDoubleBuffer`），于是两张透明表面每秒重画 4 次，哪怕内容一个字都没变。
- 真机实测（窗口置顶、内容稳定 85%）：`data\status.txt` 的 `Repaints=` 计数 10 s 内两张表面各 +42（≈4.2 次/秒）。修复后同样 10 s 为 **+0**，仅窗口重建时各画一次（计数 3/2）。
- 修复：`UpdateManagerDisplay` 用内容指纹（设备 unit、读数文本、读数色、level、重连态、三个文字、伴随行、gaming）门控重绘；chip 只在产品线切换时重绘；`ShowManager` 重建窗口时把 `lastPaintKey` 置空保证首帧。`data\status.txt` 新增 `Repaints=readout/track` 便于以后复查是否又空转。
- 同类缺陷 2026-11-06 修过一次（当时是普通 Panel 未双缓冲 + 250 ms 无条件 Invalidate，6 tick→6 WM_PAINT 改到 0），后来大读数改成自绘 Panel 时门控丢失。改动只在 `src/Program.cs`，未改布局/配色/文案。
- 未验证：真机肉眼观感只能等用户确认；本轮没有做出「内容变化时确实重绘」的强制用例（只在窗口重建路径看到计数 +1）。

