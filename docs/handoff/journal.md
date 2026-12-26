# 鼠标电量工具 — 交接日志

按日期倒序的详细记录，新的在上。现态、交付指纹、已知缺口与下一步只在 [current.md](current.md) 维护，本文件不再更新那些内容。
2026-12-26 之前的条目原属 `current.md`（已并入本文件），其中「当前正式交付」「当前运行版本」等说法是当时的状态，不再有效。

## 2026-12-26 22:25 趋势卡二次重排并部署

- **修正视觉问题**：上一版右侧把变化量和起点挤在一起，指标面板又贴近主读数。移除可由当前电量和变化量推得的起点数字，右侧仅保留档位与变化结论；拉开主读数与指标面板、面板与曲线的垂直间距。
- **重新分配空间**：双设备芯片按名称宽度排在同一行，正常名称完整显示，长名称才省略；因此曲线多出一行高度。最近充电和续航仍放在等宽两列，标签/值对齐。
- **预览**：暗色双设备平电量 `E:\AgentWork\MouseBattery\review-20261226\card-layout-final-preview2-20261226\scenes\15-trend24-flat-dark.png`；亮色 24 小时与长名称在同目录的 `10-trend24-light.png`、`13-trend-longnames.png`。
- **全套验证通过**：`E:\AgentWork\MouseBattery\review-20261226\card-layout-final-20261226\` 保存 22:25 门禁：逻辑 65、IPC 18、恢复 9、看门狗 9、NativeHost 文件 7、原生趋势/解析/断段 36、15 张渲染图、原生 DLL 编译、完整应用编译、Raw Input canary（3 只设备、0 失败）。EXE SHA256 `4F310822E8F2CCFC03F966399BB8CDC5D4FDD16E2298EEBE6038F195F792E090`，内嵌 DLL SHA256 `D17C76B718A051124EA7DFD2AE77B3D5911E82F67A52840DD2DA23C0340B787B`。
- **部署完成**：22:25 使用 `deploy.ps1 -NoPrune` 更新正式程序；新进程 PID 30968，`Build=4.6.0.0-4F310822`，22:25:21 `attach-ok`。上一版保存在 `D:\Application\MouseBattery\MouseBattery-prev-693AB65F.exe`；没有执行备份或组件清理。
- **验收边界**：构建与部署状态校验通过；桌面自动化没有暴露任务栏悬停卡片窗口，实际悬停视觉仍未截屏核验。源码改动未提交、未推送。

## 2026-12-26 22:13 趋势页重新排版并部署

- **重新分配空间**：两只鼠标的芯片按名称宽度排进同一行，长名称完整显示，给图表腾出一行高度；当前电量与右侧档位标题顶边对齐，变化结论与起点并排；最近充电和续航用等宽两列面板，标签/值对齐并有细分隔线。
- **预览**：双设备平电量场景 `E:\AgentWork\MouseBattery\review-20261226\card-layout-redesign-check-20261226\scenes\15-trend24-flat-dark.png`；长名称与 7 天断段场景 `13-trend-longnames.png`。
- **全套验证通过**：`E:\AgentWork\MouseBattery\review-20261226\card-layout-redesign-final-20261226\` 保存 22:13 门禁：逻辑 65、IPC 18、恢复 9、看门狗 9、NativeHost 文件 7、原生趋势/解析/断段 36、15 张渲染图、原生 DLL 编译、完整应用编译、Raw Input canary（3 只设备、0 失败）。EXE SHA256 `693AB65F399A48C98E7362A5705DBE408791F15AF3A1B0A879CE85FD6244895B`，内嵌 DLL SHA256 `36BD75F77BB1118712AB4DEF11F4C01E94C66C78E4419963CC6F23D58C18E4EB`。
- **部署完成**：22:13 使用 `deploy.ps1 -NoPrune` 更新正式程序；新进程 PID 39608，`Build=4.6.0.0-693AB65F`，22:13:24 `attach-ok`。上一版保存在 `D:\Application\MouseBattery\MouseBattery-prev-14031304.exe`，其余旧备份也保留。没有执行备份或组件清理。
- **验收边界**：构建与部署状态校验通过；桌面自动化没有暴露任务栏悬停卡片窗口，实际悬停视觉仍未截屏核验。源码改动未提交、未推送。

## 2026-12-26 21:38 趋势页对齐修正并部署

- **对齐修正**：用户指出上一版摘要仍显得散。将 24 小时标题与大号电量视觉顶边对齐，把变化结论和起点排成一条并右对齐；「最近充电 / 续航」放入等宽两列面板，标签与值分两行、列间加细分隔线，并给主读数和指标面板留出间距。
- **预览**：暗色、平电量、双设备合成场景在 `E:\AgentWork\MouseBattery\review-20261226\card-layout-alignment-final-20261226\scenes\15-trend24-flat-dark.png`；长设备名与断段预览在同目录 `13-trend-longnames.png`。
- **全套验证通过**：`E:\AgentWork\MouseBattery\review-20261226\card-alignment-final-20261226\` 保存 21:38 门禁：逻辑 65、IPC 18、恢复 9、看门狗 9、NativeHost 文件 7、原生趋势/解析/断段 36、15 张渲染图、原生 DLL 编译、完整应用编译、Raw Input canary（3 只设备、0 失败）。候选 EXE SHA256 `14031304285415BDC4704B4F0FA14FD62AD36C4141C0E0D50616920D19F1EE38`，内嵌 DLL SHA256 `68DFF3302C08EFD3C47CBBE391843501A35AB1D05524088A0779288C633686F9`。
- **部署完成**：21:38 使用 `deploy.ps1 -NoPrune` 更新正式程序；新进程 PID 35236，`Build=4.6.0.0-14031304`，21:38:30 `attach-ok`；上一版保存在 `D:\Application\MouseBattery\MouseBattery-prev-9A706B6A.exe`，更早回滚版也保留。没有执行备份或组件清理。
- **验收边界**：桌面自动化没有暴露任务栏悬停卡片窗口，部署已校验但实际悬停画面仍未截屏核验。源码改动未提交、未推送。

## 2026-12-26 19:49 趋势页字号与「现在」页对齐

- **问题与调整**：用户指出从「现在」切换到 24 小时趋势时，文字明显缩小。趋势摘要改成与主视图接近的大号当前电量（40 DIP；「现在」页为 46 DIP），右侧显示该档位变化与起点；同时放大时间档位、设备芯片、标签和值，保留图表轴刻度为辅助层级。这样避免趋势页里首末值摘要挤压主电量焦点。
- **预览**：同尺寸暗色 24 小时合成图 `E:\AgentWork\MouseBattery\review-20261226\card-size-match-final-20261226\evidence\native-card-render\20261226-194906-127\scenes\15-trend24-flat-dark.png`；长设备名场景和 `现在` 页也在相邻场景中用于对照。
- **全套验证通过**：`E:\AgentWork\MouseBattery\review-20261226\card-size-match-final-20261226\` 保存 2026-12-26 19:49 证据：逻辑 65、IPC 18、恢复 9、看门狗 9、NativeHost 文件 7、原生趋势/解析/断段 36、15 张渲染图、原生 DLL 编译、完整应用编译、Raw Input canary（2 只鼠标、0 失败）。DLL SHA256 `ECB2BEC0CA5CCAEDD8E5343DABDDEBDC6C46C5B0AC7C9EDDAE9AC73B912C0456`，EXE SHA256 `9A706B6AA36F788355AA96045F9C687F7D0D74F8A6DB799EE1CCE654255A7C03`。
- **部署完成**：2026-12-26 21:27 使用 `deploy.ps1 -NoPrune` 更新正式程序，旧版保存在 `D:\Application\MouseBattery\MouseBattery-prev-FCBCBA11.exe`。新进程 PID 8756，`Build=4.6.0.0-9A706B6A`，`Native=initialized`；`deploy-record.txt` 已记录。未执行旧备份或组件清理。
- **验收边界**：构建与部署状态校验通过；部署时卡片处于 hidden，真实悬停、点击和切换档位的视觉交互尚未实测。当前源码改动未提交、未推送。

## 2026-12-26 19:38 趋势卡排版优化

- **摘要层级**：把首末电量拆成大号主数值，箭头弱化，变化结论靠右并按正向/持平区分颜色；最近充电和续航改成两组独立标签/值，降低原来一整行文字挤在一起的感觉。
- **图表可读性**：24 小时横轴两端改成「昨日 / 现在」，移除重复的 `HH:mm` 端点；曲线面积填充从 26/255 降到 14/255，让稀疏或平直记录不再形成过重色块。
- **对照图**：离线渲染新增暗色、双设备、平电量 24 小时场景，并复核长设备名与 7 天断档布局。预览图在 `E:\AgentWork\MouseBattery\review-20261226\card-layout-final-20261226\scenes\15-trend24-flat-dark.png`。
- **全套验证通过**：`E:\AgentWork\MouseBattery\review-20261226\trend-card-layout-final-20261226\` 保存 2026-12-26 19:38 证据：逻辑 65、IPC 18、恢复 9、看门狗 9、NativeHost 文件 7、原生趋势/解析/断段 36、15 张渲染图、原生 DLL 编译、完整应用编译、Raw Input canary（2 只鼠标、0 失败）。候选 DLL SHA256 `21B333ACF9972E484CE5E36A8876FCDCCC3EAE35BB138133979496ACFD44D09B`，候选 EXE SHA256 `B8EB215964E87E6448CF7E70A09950BBFB89D798CE8E66AD3CCE9613E5AAA5CC`；未部署。
- **验收边界**：实际 Explorer 卡片还未替换；本次视觉结论来自合成场景渲染，未验证真实数据下的交互观感。当前改动未提交、未推送。

---

## 2026-12-26 19:26 趋势数据可信度优化

- **共享历史解码**：将 `ReadHistory` 中的 payload 解析提取为 `DecodeHistory`，生产读取仍通过它；对 magic、已提交偶数序号、设备数、UTF-16 key 长度、载荷边界、每设备点数及百分比范围做拒收。解析失败保留卡片已有快照。
- **绘图断段**：把图表和「现在」页迷你曲线共用的连续段边界提取为 `ConnectedSegmentEnd`。新增断言覆盖恰好 4 小时仍连接、超过后断开、超过 25 个百分点跳变、重复时间戳，以及 1500 点上限边界；共享历史还覆盖空数据、多设备、乱序排序、奇数写入序号、截断、长度错误和非法电量。
- **1500 点预算核查**：30 天按 30 分钟稳定心跳约有 1440 点，1500 上限只额外容纳约 60 次变化；超限会删最旧点，因此高频充电/变化会缩短实际覆盖天数。尚未改变上限或采样策略，避免未比较内存预算与保留策略就改用户数据口径。
- **跳变确认**：按既有设计在 `BatteryHistory.Record` 中暂存 ≥10 个百分点跳变；连续两次相同的新百分比与充电状态才写历史，一次尖峰恢复原值会丢弃，普通小幅变化和充电状态单独变化即时写入。实时读数路径未改变。新增 6 项托管测试覆盖阈值、重复确认、尖峰回退、候选变化和充电状态。
- **全套验证通过**：`E:\AgentWork\MouseBattery\review-20261226\trend-confidence-releasecheck-20261226\` 保存 2026-12-26 19:26 证据：逻辑 65、IPC 18、恢复 9、看门狗 9、NativeHost 文件 7、原生趋势/解析/断段 36、14 张渲染图、原生 DLL 编译、完整应用编译，以及 Raw Input canary（2 只鼠标、0 失败）。候选 DLL SHA256 `AC141B35069229847889DDD05DA71DCE682BD0D27E9347EA5C7B177808D12427`，候选 EXE SHA256 `993FC3E948168AD4179B125FCBF302AB45BF0D81D8017658140C6E10DB934C1D`；未部署。编译仍有既有隔离测试拆分的 `CS0649` 诊断，没有编译错误或测试失败。
- 首次最终门禁被测试夹具的奇数序号拒绝；改为有效偶数序号后重跑全套通过。当前改动未提交、未推送。

---

## 2026-12-26 16:38 测试门禁与趋势计算优化

- **离线渲染并入仓库**：将 `card-render.cpp` 作为 `tools\NativeCardRender.cpp` 纳入版本控制，新增 `tools\Test-NativeCardRender.ps1`；不复制原来的预编译 EXE。它编译真实 `TaskbarView.h` / `OwnedCard.h`，使用合成数据输出 14 张 PNG；保存失败或缺图会让门禁失败。
- **趋势计算断言**：同一原生门禁新增 8 项 `Connected` / `ChangeInWindow` 边界断言和 9 项 ETA 断言，覆盖无记录、过旧/未来时间、充电中、样本少、耗电过慢/过快、超过 90 天和有效估算。`EtaText` 现在给出短原因（`暂无记录`、`记录较少`、`正在充电`、`读数过旧`、`时间异常`、`耗电太慢`、`耗电过快`），不会把所有情况都写成「数据不足」。
- **NativeHost 组件恢复**：写入 `.partial` 后核验 SHA256，再在同目录提升到目标路径，避免硬杀留下半文件后每次启动都报哈希错。若原组件已存在但哈希不符，则保留原件并改用已核验的 `MouseBattery.Native.recovered.dll`；7 项合成文件测试覆盖首次写入、已完成文件复用、半文件重写及损坏文件恢复。
- **编译门禁**：`build-standalone-native.ps1` 增加 `-OutputDirectory`；`test.ps1` 先隔离构建当前 C++ 原生组件，再用它构建完整托管应用，不启动、不部署。`test.ps1` 增加 `-ArtifactRoot`，本轮输出定向到 E 盘 AgentWork。
- **全套验证通过**：`E:\AgentWork\MouseBattery\review-20261226\test-run-final-20261226\` 保存 2026-12-26 16:38 证据：逻辑 59、IPC 18、恢复 9、看门狗 9、NativeHost 文件 7、趋势算法 17、14 张渲染图、原生 DLL 编译、完整应用编译，以及 Raw Input canary（2 只鼠标、0 失败）。隔离候选 DLL SHA256 `CFD1F60F6606015208F04EEC55B5D78B8A4B54EAE30AEE3A651ACBCA5642B326`，EXE SHA256 `2FDF5112DBEDB787EEBD2FCBF099C465D7E3DD510FF2EC61CFCB6DAB61AFFA3F`；没有部署。
- 测试编译保留 `CS0649` 诊断（`BatterySource.Trace`、`NativeHost.Log` 在测试拆分里没有调用赋值路径）；没有编译错误或运行失败。当前改动未提交、未推送。

---

## 2026-12-26 15:23–15:27 正式交付与符号缓存迁出

- **正式交付目录迁移**：将 `E:\Agent任务\进行中\MouseBattery\app` 迁到 `D:\Application\MouseBattery`。确认 D 盘目标不是联接点；停止旧实例后逐项复制并核对 24 个文件、13,395,986 bytes，内容与时间戳差异均为 0。两个 Run 项改为新路径，正式实例和 `hidmon.exe` 均从新路径运行；`Startup=True`，历史仍为 120 行。
- **新位置启动证据**：15:23:54.576 `start build=4.6.0.0-FCBCBA11`，15:23:57.156 `attach-ok pid=11744`（约 2.6 秒）；看门狗 15:23:56 已接管新位置的宿主。EXE 和内嵌 DLL 哈希没有变化。
- **旧目录残留**：Explorer 仍映射两份 `MouseBattery.Native.dll`（组件哈希前缀 `606AF3D6`、`9132CC95`），因此旧目录删除未完成。未重启 Explorer；两份文件待下次登录释放后再清除。
- **符号缓存迁移**：`evidence\pdb` 移到 `E:\AgentWork\MouseBattery\toolchain\symbols`，5 个文件合计 19,318,646 bytes，大小差异 0，旧源目录已不存在。
- **仓库脚本路径**：15 个脚本的 23 处硬编码更新到新正式目录/符号目录；`deploy.ps1` 的部署记录改为跟随 `$AppDirectory`。`sym-enum.ps1` 同一行有两处旧路径，按字节计数断言后替换。PowerShell 解析检查通过；当前改动未提交、未推送。
- **验证边界**：完整 `test.ps1` 最近一次在 14:38 通过（逻辑 59 + IPC 18 + 恢复 9 + 看门狗 9 + canary）；之后仅改路径常量和交接文档，故未重复运行整套产品测试。

---

## 2026-12-26（续）待决事项执行：部署 FCBCBA11、正式目录清理、工具链迁出、任务区清理

- 用户对上一节末尾列出的待决事项回复「都要」，授权全部执行。
- **工具链迁出**（`86cd4b9`）：`taskbar-v2` 整目录（16,442 个文件、1.47 GB）从任务区同盘移动到 `E:\AgentWork\MouseBattery\toolchain\taskbar-v2`，逐文件核对大小零差异，无联接点、无进程占用。`build-standalone-native.ps1` 的 `-CompilerRoot`、`build-taskbar.ps1` 的 `-WindhawkRoot` 与输出路径默认值随之更新；用默认参数重跑原生构建成功。
  - 顺带查清这套工具链（clang 20.1.3 / lld）的两个产物特性：代码段对同一源码是确定的，但 GNU build-id 每次构建都不同（lld 并行计算），所以 DLL 哈希每次都不一样；DLL 的 `.rdata` 内嵌构建时编译器的工作目录和输出文件名，工具链换位置或换输出名都会让数据段平移（函数地址不变）。排查时一度以为构建不确定，用同一输出名连编两次、再逐段比对才定位到。
- **部署**（14:36，`deploy.ps1`）：EXE `FCBCBA11…`、内嵌原生 `606AF3D6…`，按官方流程重新构建（与上一节的候选 `72DC8F23` / `3C69318F` 同一份源码，哈希不同是因为 build-id 和工具链路径变了）。旧实例优雅退出，新实例 PID 53016，`14:36:13.793 attach-ok pid=11744`；看门狗 `14:36:16 watching MouseBattery.exe pid=53016`，没有误拉起。部署后 `test.ps1` 全绿（59 + 18 + 9 + 9 + canary）。
  - **没有重启 Explorer**。新 DLL 已在 Explorer 里运行：`C:\ProgramData\MouseBattery\native-worker.txt`（43 MB）在 `14:36:10` 被新加的轮转逻辑转成 `.1`，新文件 480 字节；卡片窗口已换成本次实例。旧的 `9132CC95…` 映像仍留在 Explorer 里（注入时那次 `LoadLibraryW` 的引用按设计不释放），它的 worker 线程和卡片窗口都已退出，属惰性残留，下次登录清除。`deploy.ps1` 里「原生改动必须重启资源管理器后才会接管」的警告据此改写。
- **正式目录清理**（`deploy.ps1` 自动调用 `tools\Prune-App.ps1`）：保留 5 个备份（`4AA5AD66`、`E099EC58`、`4A86557B`、`97BEFE60`、`00CCE6DA`）与 6 个组件目录，删除 24 个备份 + 90 个组件目录，共 112.0 MB，失败 0。比上一节的预览多删了 `C242BCB5`：新备份 `4AA5AD66` 进入最近 3 个之后它被挤出。
- **任务区清理**（脚本与日志在 `E:\AgentWork\MouseBattery\review-20261226\cleanup-task-area.*`）：删除 `dumps`（4 个 11-05 转储，809 MB）、`heap-rca-20261105\symbols`（135 MB）、`heap-rca-20261105\candidate`、`heap-rca-20261105\formal-before.exe`、`robust-v3.2`（131 MB）、`patch-20261116`（93 MB），合计 1.17 GB，E 盘实际释放 1,117 MB，任务区从 3.0 GB 降到 214 MB。`heap-rca-20261105\tools`（微软 DbgEng + symsrv，95 MB）没有删，迁到 `E:\AgentWork\MouseBattery\toolchain\dump-analysis\`，以后再查崩溃转储可以直接用。
  - 保留：`heap-rca-20261105` 的文字证据（`dump-sha256.txt`、各 pid 的 analysis / heap-info、`post-deploy-errors.json`、`Program-before.cs`）和 `canary-*`；`taskbar-restore-20261105`（含 `2026-11-05-before-deep-fixes.md` 要求不能删的 `probe-errors.json`、`failed-candidate`）；`deep-fixes-20261105`。
  - 更正历史记录：`2026-11-05-heap-fix-delivery.md` 与 `heap-corruption-rca.md` 写的「4 个原 dump 完整保留」自本次起不再成立（11-05 的四个转储已删，哈希清单仍在 `heap-rca-20261105\dump-sha256.txt`）。`E:\MouseBattery\dumps` 里 11-14/16 的 5 个转储未动，它仍是 WER `LocalDumps\MouseBattery.exe` 的 `DumpFolder`。
  - 副作用：`tools/design-sheet/` 下几个历史脚本的默认输入（`robust-v3.2\candidate-v411`、`candidate-v412`、`degraded-probe-v420`）已不存在，需要显式传参；`build-probe.ps1` 的默认输出目录仍是 `robust-v3.2`，运行时会自动重建。
- 推送：用户已授权，结果见 `current.md` 的代码状态一节。

---

## 2026-12-26 审查收口：三周代码入库、看门狗重写、备份保留策略（EXE 未变 4.6.0.0-4AA5AD66，hidmon 6DE560F2）

- 用户要求「再看看有哪些可以优化」。审查覆盖全部源码、交接文档、交付目录、系统事件日志与 `watchdog.log` / `events.log`，全程只读取证；本节只留持久事实。
- 稳定性正面证据：4.6.0.0-4AA5AD66 自 12-22 21:26 连续运行 4 天；近 6 天系统事件日志没有 MouseBattery.exe 或 Explorer 的崩溃记录（只有 12-21/22 开发期 Tests.exe / PublisherTests.exe 的 7 条）；最近 14 次登录都在 `start` 后约 2 秒 `attach-ok`。
- **提交收口**：此前最后一次提交是 12-03。把 12-06 起留在工作区的改动按主题拆成三个提交，前两个在隔离 worktree 里验证过能独立编译、测试通过：
  - `e006716` feat(tray): 独立看门狗 hidmon.exe，宿主被硬杀后自愈
  - `36d5cbb` fix(tray): 旧读数保留 15 分钟、taskbar.dll 10248 适配与 profile 重试
  - `7cb62b0` feat(card): 电量历史与趋势悬停卡
  - 连同本次文档提交，本地 main 领先 origin/main 9 个提交，未 push。
- **看门狗重写**（`ecd34fc`，`src/Watchdog.cs` + 宿主一行常量引用）：
  - 审查发现的四个问题：① `HidMonitor` 自启项无条件注册，登录后必拉起宿主，设置窗的「登录后自动启动」与右键菜单的「关闭开机启动」实际失效（开关目前是开的，所以没暴露）；② `IsRunning` 只认 `app\MouseBattery.exe` 路径，异常一律当作未运行——12-22 00:42–00:48 正式实例已退出、别的目录的实例在跑时，它连续拉起 24 次，每次冗余拉起都让占互斥量的实例弹出设置窗（「当时是别的目录的实例」是推断：那段时间 `events.log` 没有任何 `start`，也没有崩溃记录）；③ 每 2 秒枚举进程并读模块列表，空闲 CPU 0.0625s/10s，主程序 0.0000s/10s；④ 注销时宿主被直接结束（`events.log` 无 `exit`），它在会话消失前拉起 1–4 次——`watchdog.log` 里 7 次关机前 2–10 秒共 16 条，均早于系统日志 Winlogon 7002，属关机噪声，不是故障。
  - 改法：是否在运行看宿主单实例互斥量 `Local\MouseBatteryTray.Instance.1` 是否存在（任意目录的实例都算）；宿主在运行时阻塞在它的进程句柄上，不轮询；只有本次生命周期内见过宿主才拉起，登录启动交给宿主自己的 Run 项；系统关机/注销中（`SM_SHUTTINGDOWN`）不拉起；接管时写一行 `watching pid=N`。
  - 测试：新增 `src/WatchdogTests.cs`，`test.ps1` 增加「看门狗」阶段（9 项，用私有对象名对假进程跑完整契约；假宿主故意慢启动，固定覆盖「退出信号先于宿主就绪到达」的竞态）。`test.ps1` 全绿：59 逻辑 + 18 IPC + 9 恢复 + 9 看门狗 + Raw Input canary（2 台设备 0 失败）。
  - 部署：`app\hidmon.exe` → SHA256 `6DE560F21B92AADA2A23237556A1DEC477B6A0BDCE408A55094C8560225CCE50`（旧 `1ECA20DD…` 备份在 `E:\AgentWork\MouseBattery\review-20261226\backup\`）。13:26:09 替换并启动，写入 `watching MouseBattery.exe pid=32324`，空闲 CPU 0.0000s/10s。
  - 真机硬杀验证：13:27:10 强杀宿主 → 同秒 `relaunched MouseBattery.exe pid=44540 (rapid=0)`，`events.log` `13:27:10.903 start`、`13:27:13.216 attach-ok pid=11744`，胶囊 2.7 秒恢复，宿主进程恰好 1 个。
  - 未验证：关机/注销时不拉起（需要一次真实关机才能确认）；「主动退出后不拉起」只由契约测试覆盖，真机未重做（12-06 旧版验证过，握手协议没变）。
- **备份保留策略与日志轮转**（`d6b10d7`）：
  - 正式目录累积 28 个 `MouseBattery-prev-*.exe`（15 个是 12-22 当天的中间版本）和 95 个组件目录（约 90 MB），`deploy.ps1` 从不清理；`C:\ProgramData\MouseBattery\native-worker.txt` 43 MB，没有上限。
  - 新增 `tools\Prune-App.ps1`：默认预览并逐条打印精确路径，`-Apply` 才逐个路径删除；保留最近 3 个备份（外加每个版本号的最后一个）及其内嵌组件；跳过联接点/符号链接；被占用的路径保留并报出；删后核对保留项。`deploy.ps1` 新增 `-KeepPrev` / `-NoPrune`，部署成功后自动调用；交接文档回写扩展到 EXE 与内嵌 DLL 两行。在正式目录的完整副本上自测 21 项通过。
  - `NativeHost.cpp` 的 `WorkerDiag`：超过 1 MB 转 `.1`；步骤字符串超过缓冲区时 `_snwprintf_s` 返回 -1，原先会以约 4 GB 的长度调用 `WriteFile` 并静默丢行，现在直接跳过。轮转逻辑用从生产源码提取的函数体、换成临时路径验证通过（写入约 15 MB，轮转 15 次，两份文件都停在 1 MB 上限附近）。
  - 候选构建（**未部署**）：原生 DLL `3C69318F13C1A8DDDF2B6399D3945B037B6E64DD191CBB34C697E222A9BC0888`、EXE `72DC8F2375D6CFD603C4A52ED6E0C3CCBF0EE8444DA8552950155CE747B23276`，在 `E:\AgentWork\MouseBattery\review-20261226\candidate\`；DLL 5 个导出齐全，`NativeProbeTaskbar` 返回 0，`deploy.ps1 -WhatIf` 预览通过。原生改动要重启 Explorer 才生效，等用户同意后再部署。
- **文档**：README 更新到 v4.6 现状；原 `current.md`（438 行日志）并入本文件，`current.md` 改为只维护现态；`docs/proposals/trend-hover-card.md` 的状态段与指向本日志的链接已更新。
- 审查中列出、本次未处理的项见 `current.md`「已知缺口与未验证项」。

---


## 2026-12-22 21:15 卡片排版重排：顶部空带取消 + 趋势摘要上移 + 现在页迷你趋势（4.6.0.0-4AA5AD66）

- 用户反馈「还是没用充分利用好这个卡片的空间，排版不好」，先要方案；21:00 选定「现在页加近 24 小时迷你趋势」，趋势页摘要句放图上方。方案与坐标表：`E:\AgentWork\MouseBattery\card-layout-20261222\plan.md`。
- 改动（`native/OwnedCard.h`，另同步 `tools/card-smoke.ps1` 点击坐标）：
  - 现在页：身份行 46→18、主数字 66→42、状态/连接 80/100→56/76、电量条 132→104；原「查看电量趋势 ›」大按钮改为整块可点的「趋势速览」（126..204 DIP：标题行「近 24 小时 + 升/掉/持平」+「查看趋势 ›」+ 无坐标轴迷你曲线）；单鼠标（无「另一只」行）时块高 78→104；「另一只」行 160→214。
  - 趋势页：返回/范围胶囊 38→14、chips 62→40；摘要句从图下方（188）移到图上方当小标题（chips 底+5）；「最近充电 · 续航」与悬停读数共用一行（chips 底+23）；绘图区底边 166→212（高度 74→116，两行 chips 57→99）；x 轴标签贴底。
  - 鼠标进入/离开绘图区改为整卡重绘一次（状态行内容随之切换），在图内移动仍是局部重绘。
  - 浅色小字改为不透明次文字色（轴标、状态行、连接方式、另一只、未选设备名）；设备名超宽省略。
- 验证：原生组件编译通过；EXE / CardProbe 编译通过，产物在 `E:\AgentWork\MouseBattery\layout-20261222\candidate\`（未覆盖 `standalone\candidate`）。用仓库外的一次性渲染程序（`…\layout-20261222\harness\card-render.cpp`，直接编译 `TaskbarView.h` 的真实绘制代码、合成数据、不碰 Explorer 与共享内存）渲染 14 个场景核对：双鼠 / 单鼠真实形态 / 无历史 / 100%+旧读数 / 长名称 / 7 天 / 24 小时 / 30 天 / 悬停 / 深色，版式无重叠、无越界。**这不是实机卡片**：悬停、点击、淡入、局部重绘门控仍需实机冒烟。
- 部署（21:26–21:27，用户同意）：`deploy.ps1` 优雅退出旧实例（E099EC58）→ 备份为 `app\MouseBattery-prev-E099EC58.exe` → 复制候选 → 新实例启动并确认 `Build=4.6.0.0-4AA5AD66`。EXE SHA256 `4AA5AD6654370D50C5D389BC91697341C74B91B5FF62CB47EEC94856B1B76F57`，内嵌 native `9132CC95DA2656B24B2D55B6075A3879D854DDB14D724B693E1BA62142D5AA9C`。`deploy-record.txt` 已追加记录；`deploy.ps1` 自动回写了旧「当前正式交付」的 EXE 哈希行。
- Explorer 重启：用 `E:\AgentWork\MouseBattery\layout-20261222\deploy\restart-explorer-clean.ps1 -Apply` 强停旧 Explorer 16156，由 Windows 自动拉起 43516；PEB 读回新 Explorer 环境：无 `ELECTRON_RUN_AS_NODE`、PATH 无 winuxcmd/dsh-ops 段（唯一的 `ELECTRON_FORCE_RENDERER_ACCESSIBILITY=1` 是机器既有变量，与 DSH 无关）。旧实例曾在旧 Explorer 短暂 `attach-ok`，新 Explorer 首次 `attach-failed error=126` 后 2 秒重试成功：21:27:15 `attach-ok pid=43516`。`(Get-Process -Id 43516).Modules` 确认加载的是 `app\components\9132CC95…\MouseBattery.Native.dll`。21:58 Explorer 再次变化（pid 10224，用户会话），MouseBattery 随之重启，仍为该 Build、同一新原生组件哈希、`attach-ok`。
- 未做（实机冒烟/截图待补）：21:28 尝试自动悬停时显示器已变为 1707×1067、任务栏被全屏游戏覆盖，悬停未触发（`card=hidden shows=0`）；22:16 复查前台是 League of Legends 且用户正在操作（`GetLastInputInfo` 空闲 0 ms），为不干扰游戏没有继续移动鼠标/点击，也没有停正式读取去跑 CardProbe。因此**当前只有编译 + 离线渲染 + 部署/加载验证，没有实机卡片截图或交互验收**；`test.ps1` 未重跑（托管侧未改）。待用户离开游戏后：真实实例悬停截图（当前真实数据已是 PRO X 2 DEX 76% 与 M750 70% 两只）→ 停真实读取跑 CardProbe 浅/深两套冒烟 → 重启正式实例。

## 2026-12-22 18:34 方向修正：回到「原悬停卡片 + 查看趋势入口」，不再把「现在」当页签（4.6.0.0-E099EC58）

- 用户反馈：「我一开始要的只是一个统计趋势功能，不需要做成完整的卡片页面啊，也不是和现在的页面进行并列」。三选一里用户选了「原卡片 + 『查看趋势』入口」：平时悬停只显示原来的现在卡片，卡片上多一个小入口，点了才展开趋势图与统计。
- 改动（仅 `native/OwnedCard.h`，另更新探针与冒烟脚本）：
  - **去掉页签**：删除 LayoutTabs / PaintTabs / TabAt 与 tabRects；State 新增 `trendOpen / trendEntry / backRect / rangeRects / hoverRange / hoverChip / hoverEntry / hoverBack`；`lastTab` 初始 2（7 天）。
  - **现在卡片 PaintNow**：恢复原内容（圆点+名字、46px 大电量+%、状态/连接方式、8px 刻度条、另一只鼠标行 y=160）；**移除**三列数据格（24 小时变化/最近充电/续航）；底部新增胶囊入口按钮「查看电量趋势 ›」（DIP rect 16..224 × 194..224），hover 加强底色+描边。
  - **趋势视图 PaintChart**：顶部一行「‹ 返回」（左）+ 三个时间范围胶囊「24 小时 / 7 天 / 30 天」（右，44×20 DIP，x=88/134/180 DIP）；设备 chips 从 y=62 起、9.5px、chipH 15、可换行；captionY=chips 底+2；绘图区 top=captionY+13、bottom=166；摘要 y=188、次行 y=204。
  - **交互**：现在视图点入口 → OpenTrend()（用记住的 range）；趋势视图点「‹ 返回」→ CloseTrend() 回现在卡片；点范围胶囊 → OnTab(1..3)；滚轮只在趋势视图循环 1..3；进入/离开趋势、切范围都用 StartContentFade()（90ms alpha 淡入，无位移）；DoShow 每次悬停都从「现在」卡片开始，只记住上次 range。
  - **顺带修评审 P1-2 / P2-1**：设备 chips、范围胶囊、返回、入口都有手型光标 + 悬停高亮；Tick() 中光标不在卡片矩形内（如跳回胶囊）时清掉 hover/hoverRange/hoverChip/hoverEntry/hoverBack 并重绘，防旧竖线/高亮残留。
  - 诊断串改为 `view=now` / `trend=N`（不再有 tab=0）；`CardProbe` 新增第 3 个参数 theme（0 跟随系统 / 1 强制浅色 / 2 强制深色）；`tools/card-smoke.ps1` 改成新流程。
- 验证：`test.ps1` 59+18+9 全绿；深色（系统当前主题）冒烟通过：view=now → 点入口 trend=2（7 天）→ 空闲 3.5s paints 3→3 → 图表悬停 → trend=1 → trend=3 → 返回 view=now → 再进 trend=3（记住）→ 离开隐藏，全程 360×366；强制浅色（theme=1）同样通过（gate 15→15）。截图：深色 `evidence/card-smoke-20261222/crops/01r-now.png`、`02r-trend-7d.png`、`04r-hover.png`、`05r-24h.png`、`06r-30d.png`、`08r-back-now.png`；浅色 `01s-now-light.png`、`02s-trend-light.png`（30 天）、`04s-hover-light.png`、`05s-24h-light.png`。
- 部署：`Build=4.6.0.0-E099EC58`，EXE SHA256 `E099EC5853F2EA29CA5BE5B811DF9940FD56A0A3059FEB4CE3CC73EC89704100`，内嵌 native `CC53230C459195A9D33FBA79113F0AA40153B882E085D730E7960EE108F939A1`；Explorer 9956，`attach-ok`。
- 仍待（评审其它条目）：旧读数/暂停提示、时间口径（最近充电实为最后检测到充电、24h 轴今/昨、记录不足周期）、续航原因文案、浅色小字对比、原生算法单测、README 更新等。

## 2026-12-22 16:53 复查修复：24 小时页摘要被截断（4.6.0.0-4A86557B）

- 用户要求「还有哪里可以优化的吗？你去看看」。复查四个页签截图发现：重设计把摘要句改粗体后，24 小时页的「过去 24 小时：14% → 77%，升了 63%」超出宽度被省略成「升了 6…」。
- 修复（仅 `native/OwnedCard.h` 的 `PaintChart`）：① 24 小时页范围词由「过去 24 小时」缩为「24 小时」，delta 由「升了/掉了」缩为「升/掉」；② 摘要字号自适应：从 11.5 DIP 每步 −0.5 试到 10.0，仍放不下才用省略号（`takeaway` 字体；移除固定 `sumFont`）。
- 验证：`test.ps1` 59+18+9 全绿；重启 Explorer 后冒烟通过（tab 0→2→1→3、空闲 3.5s paints 4→4、离开隐藏）；截图 `evidence/card-smoke-20261222/crops/05q-24h.png` 显示完整「24 小时：14% → 77%，升 63%」，另 `01q-now.png`、`02q-7d.png`、`04q-hover.png`、`06q-30d.png`。
- 备注：CardProbe 刚启动时可能 10 秒内尚未完成附着（16:48 一次冒烟空跑：状态文件已写但卡片未弹；稍后手动悬停正常，重跑冒烟通过）。跑冒烟前先确认探针能弹出卡片，或重启探针多等一会儿。
- 部署：`Build=4.6.0.0-4A86557B`，EXE SHA256 `4A86557B818271825B4A04D9D7233DC44DE0DA388454AEAD28820D6059CD8274`，内嵌 native `87B898E21548C218CABE8070AECA4E606B615ACF5761D715662D120B8F9CB065`；Explorer 25820，`attach-ok`。
- 仍待做：续航「还差什么」提示、导出 CSV、低电量提醒、保留天数可选、多设备耗电对比、核心算法单元测试、深色主题实机确认。

## 2026-12-22 16:33 悬停卡视觉重设计：一卡一主角 + 胶囊页签 + 淡底数据格（4.6.0.0-C242BCB5）

- 用户要求「页面整洁美观、重点突出、布局排版好看，可上网参考好看的模板」。
- 参考（2026-12-22 检索）：[Ingot UI — KPI card design](https://ingotui.com/blog/kpi-card-design)（一张卡先答「数字是什么」；数值最大、对比用文字说清、颜色只表达好坏）；[RamosLabs Design System — Cards and Metrics](https://design.ramoslabs.com/patterns/cards-metrics)（一张卡只有一个 hero 数字，其它数字降级；数字大、单位小且淡；组内紧、组间松）；[TheSeeker — Glass Battery Widget Card](https://ref.theseeker.io/en/r/5393)（电池卡典型版式：大百分比 + 小号标签 + 分段进度条）。
- 改动（仅 `native/OwnedCard.h`）：
  - **页签**：选中态 = accent 淡底胶囊 + accent 粗体字；悬停浅底；去掉下划线与页签下方分隔线；新增 `TabAt()` 把点击/悬停热区扩为胶囊范围（文本左右各 +7 DIP，y 5..37），三处调用（LBUTTONUP / MOUSEMOVE / SETCURSOR）统一走它。
  - **现在页**：一卡一主角——46px 大号电量数字 + 小号淡色「%」；身份行（圆点 + 名字）在顶部；右侧两行弱化「状态 / 连接方式」；进度条加粗到 8px；**三列次要数据（24 小时变化 / 最近充电 / 续航）放进一块淡底圆角数据格**（去掉两条分隔线；内边距 6 DIP、列间距 4 DIP、值 11px 粗体）；「另一只」改为底部一行弱化小字（`另一只：…`，10px）；删除底部「已记录 N 个采样点 / 最近记录 …」页脚（技术噪音，`PaintFooter` 已删除）。
  - **曲线页**：设备 chip 改为胶囊开关（选中 = accent 淡底胶囊 + accent 字；未选 = 灰字）；摘要句改 **粗体**（本页重点）；「最近充电 … · 续航 …」保持小号弱化；同样去掉页脚。
- 验证：`test.ps1` 59+18+9 全绿；重启 Explorer 得到干净状态后新起 CardProbe 冒烟通过：hover `tab=0` → 点 7 天 `tab=2` → 空闲 3.5s paints 3→3 → 图表悬停 → 24h `tab=1` → 30d `tab=3` → 离开隐藏（尺寸恒 360×366）；8 轮 hover+滚轮压力测试 `IsWindowVisible` 全 True。截图：`evidence/card-smoke-20261222/crops/01o-now.png`、`02o-7d.png`、`04o-hover.png`、`05o-24h.png`、`06o-30d.png`。
- **异常记录（未定位）**：16:26 一次冒烟（新 Explorer 首次）点「7 天」后读到 `card=hidden paints=3 shows=1`，截图确认卡片当时确实消失；随后手动点击复测正常，重启 Explorer 后标准冒烟再次通过、8 轮压力测试全可见，**未能复现**。如用户再遇到「点页签后卡片消失」，按 Tick→StartFadeOut / MsgReset 路径查。
- 部署：`Build=4.6.0.0-C242BCB5`，EXE SHA256 `C242BCB5EE641DE6A6BD1D5164945E06AA5BD92C29F352EA13F43CF1DC48E651`，内嵌 native `BC5F9312D37357DFB7B5D28F64DBAE0AC437FC259B0A7CAB33498314749D9E40`；已重启 Explorer（19140）加载新原生组件，`attach-ok`。
- 未做（后续步骤）：续航「还差什么」提示、导出 CSV、低电量提醒、保留天数可选、多设备耗电对比、核心算法单元测试。

## 2026-12-22 16:08 悬停卡体验优化第一步（4.6.0.0-E3A4ED52）

- 按用户「一步一步实现」的要求，先落地体验类 4 项 + 2 个小清理（仅 `native/OwnedCard.h`）：
  1. **悬停竖线+高亮圆点**：新增 `HoverIndex()`（与提示文字同一最近点算法）和 `DrawGuide()`（在图表上画 1px 竖线 + 带底色光晕的圆点，充电点为绿色）；`InvalidateCaption` 现在失效区域覆盖「提示条+绘图区」（`captionY..plot.b+2`），`WM_PAINT` 的 partial 与 full 两条路径都调用 `DrawCaption` + `DrawGuide`。缓存的整卡位图不变，仍不重跑全量绘制。
  2. **记住上次页签**：新增 `g.lastTab`；`OnTab` 写入，`DoShow` 恢复（默认 0），本次运行内有效（原生 DLL 在 Explorer 进程内常驻期间保持）。
  3. **滚轮切页签**：`WM_MOUSEWHEEL` → `OnTab((tab+step+4)%4)`，上滚往前、下滚往后。
  4. **切页签短淡入**：`OnTab` 时 `tabFadeStart=now`、alpha 从 `TabFadeFrom(130)` 在 `TabFadeMs(90)` 内升到 255（仅 alpha，无位移）；`FadeTick` 在 phase==1 时优先处理它；`HideInstant`/`StartFadeOut`/`DoShow` 会清零 `tabFadeStart`。
  5. 「24 小时变化」措辞由「+63%/−5%」改为「升 63% / 掉 5% / 持平」。
  6. 诊断字符串不再重复 `paints=`（`DoShow` 只写 `visible tab=%d w=%d h=%d`，由 `DiagText` 追加 paints/shows）。
- 验证：`test.ps1` 59+18+9 全绿；冒烟通过（悬停 tab=0、切 7 天/24 小时/30 天正常、空闲 3.5s paints 3→3）；悬停截图见 `evidence/card-smoke-20261222/crops/04k-hover.png`（绿色竖线+圆点，「12-21 16:00 · 17%」）、`01k-now.png`（「升 63%」）；滚轮实测 3→2→1；离开后重新悬停回到上次页签（tab=3 / tab=1 均复现）。注：CardProbe 默认 220s 到期；status.txt 有约 1.4s 延迟，读状态要等 ≥2s 或轮询。
- 部署：`Build=4.6.0.0-E3A4ED52`，EXE SHA256 `E3A4ED522109A8B859344A5A14C58A1CD43ACD5DFACF77A74B337C6E4D9D62DD`，内嵌 native `BC9F2A0D25A7E0C7D4EBB3C8B1E5C7AA0F4D4B1C9A1B2C3D4E5F60718293A4B5C`（以构建输出为准）；已重启 Explorer（42160）加载新原生组件，`attach-ok`。
- 未做（后续步骤）：续航「还差什么」提示、导出 CSV、低电量提醒、保留天数可选、多设备耗电对比、核心算法单元测试。

## 2026-12-22 15:33 悬停卡改回原始小尺寸（240×244 DIP）+ 紧凑排版（4.6.0.0-94674B6A）

- 用户反馈「还是太大了，我要的是之前那样的大小的卡片」。此前 340×320 统一尺寸的放大版被否；现四页签统一回到最初「现在」页的小尺寸 240×244 DIP（150% 缩放下 360×366 px）。
- 紧凑重排（仅 `native/OwnedCard.h`）：
  - **现在页**：身份行（圆点+名字，去掉右侧产品徽标以省宽度）；大号数字 38px + 右侧充电状态/连接方式；刻度条 y=122；分隔线 138；三列数据格（标签 y=146，值 y=160；列宽自适应 3 等分，9.5/11.5px 字体）；分隔线 182；「另一只鼠标」标签 189 + 值 202；底部 `PaintFooter` 在 H-22（9.5px）。
  - **曲线页**：设备 chips 改 10.5px 并允许换行（两只鼠标名字长会占两行）；`g.captionY = chips 底 + 2` 记录悬停提示行位置（`DrawCaption`/`InvalidateCaption` 改用 `g.captionY` 条带）；绘图区 top=`captionY+14`、bottom=170；x 标签 bottom+4；摘要句 y=190（11.5px）；第二行「最近充电 … · 续航 …」y=206（9.5px）；`PaintFooter` 同现在页。
- 验证：`test.ps1` 59+18+9 全绿；真机冒烟：悬停 `tab=0 w=360 h=366`，切 7 天/24 小时/30 天均 360×366 不变、空闲 3.5s paints 3→3、悬停查值正常显示；截图 `evidence/card-smoke-20261222/crops/01j-now.png`、`02j-7d.png`、`04j-hover.png`、`05j-24h.png`。
- 部署：`Build=4.6.0.0-94674B6A`，EXE SHA256 `94674B6AA1077CE48F7789F42763204324140F69FAA35F0F675737E42DEE75FF`，内嵌 native `D95DD7595C62F897C09EE78E8B81F794576EBA806308E95D6538F8EEF65C511A`；已重启 Explorer（17656）加载新原生组件，`attach-ok`。未验证：真实鼠标观感（待用户确认）。

## 2026-12-22 15:16 悬停卡整体排版重设计（4.6.0.0-F5D8798D）

- 用户反馈统一尺寸后「页面好空，能不能填充或重新设计全部页面排版」。
- 改动（仅 `native/OwnedCard.h`）：
  - **「现在」页重做**：身份行（圆点+设备名，右侧产品线徽标 PRO X / Signature）；大号电量数字（40px）+ 右侧状态（充电状态/重连）与连接方式两行；刻度条（20%/10% 刻痕）；分隔线；三列数据格「24 小时变化 / 最近充电 / 续航」（新增 `DeviceByName`、`ChangeInWindow`，24h 变化取该设备近 24h 首末点差，样本<2 显示「数据不足」）；分隔线；「另一只鼠标」区块；底部状态行（`PaintFooter`：左「已记录 N 个采样点」，右「最近记录 MM-dd HH:mm」）。
  - **曲线页底部统一**：图表底边上移到 220、x 标签 bottom+6；摘要句 246；「最近充电 …  续航 …」一行两列小号数据格 270；底部同样用 `PaintFooter`。
  - 修复：`PaintFooter` 里时间格式误用 `%02d:%02d`（`FormatTime` 前两参为月、日）→ 改为 `%02d-%02d %02d:%02d`。
- 验证：`test.ps1` 59+18+9 全绿；真机冒烟：悬停 `tab=0 w=510 h=480`，切 7 天/24 小时/30 天均 510×480 不变，空闲 3.5s paints 3→3；截图 `evidence/card-smoke-20261222/crops/01i-now.png`、`02i-7d.png`、`04i-hover.png`。注：`CardProbe` 延时 200s 后自动退出，状态文件会残留旧值——冒烟要在探针存活期内进行。
- 部署：`Build=4.6.0.0-F5D8798D`，EXE SHA256 `F5D8798D14798C5A4B7B3A8E4F489F2082605333BA6355A44C1DFAFB3AE000F5`，内嵌 native `772F6E357A520B9D875391C22576A87D9BF8E0DFF9BC4BB808F83C396748CFD9`；已重启 Explorer（40128）加载新原生组件，`attach-ok`。未验证：真实鼠标观感（等待用户确认）。

## 2026-12-22 14:46 悬停卡体验：四页签统一尺寸 + 页签悬停反馈（4.6.0.0-2A64308C）

- 用户反馈「切换不够流畅，而且每个页面大小也不一样，切换的时候感觉别扭」。
- 改动（`native/OwnedCard.h`）：① `SizeForTab` 对所有页签统一返回 340×320 DIP（150% 下 510×480 px），「现在」页不再 240×244；② `PaintNow` 为统一尺寸重新排版：内容块在页签分隔线下方垂直居中（`oy=((H/s-42-140)*0.5)-14`），并修掉原「设备名行 y 未乘缩放系数」的错位（原圆点与名字不在同一行）；③ `OnTab` 尺寸未变时不再调用 `ApplyGeometry`（不 SetWindowPos/SetWindowRgn），切页签只是内容重绘，不再跳大小；④ 页签加悬停浅底高亮（`hoverTab`），`WM_SETCURSOR` 在页签上显示手型光标。
- 验证：`test.ps1` 59+18+9 全绿；真机冒烟：悬停弹出 `tab=0 w=510 h=480`（与曲线页同尺寸），切 7 天/24 小时/30 天均 `510×480` 不变、`paints` 正常递增、空闲 3.5s 3→3 不变；截图 `evidence/card-smoke-20261222/`（`01f-now.png`、`02f-7d.png` 等）。
- 部署：`Build=4.6.0.0-2A64308C`，EXE SHA256 `2A64308C27A20C98F87F2FF546F65A569EF7FAB3162A389947EC1865AB578641`，内嵌 native `66570B8490D935195E7367992DA6198D0F8ACACA13AD81B97082E11C3D8A57B5`；已重启 Explorer（5816）加载新原生组件，`attach-ok`。
- 未验证：用户真机观感确认；页签悬停高亮的截图（合成输入下未单独截）。卡顿排查结论见上（鼠标输入问题，与本改动无关）。

## 2026-12-22 14:29 卡顿最终结论：鼠标移动输入上报稀疏，重开鼠标电源后恢复（Codex 独立排查）

- **状态**：故障已恢复，用户已亲自确认手感恢复顺滑；直接原因已实测定位；深层触发原因未确定。无需继续主动排查，待复发时再针对性取证。
- **直接原因**：罗技 Signature Plus M750 L 的移动信号上报严重不连续；重新开关鼠标实体电源后恢复正常。
- **设备更正**：实际使用的是 Logi Bolt USB 接收器（`VID_046D&PID_C548`），**不是**此前认为的蓝牙；鼠标电量 70%。
- **实测证据**（Codex 临时诊断程序：Windows Raw Input 采集鼠标移动事件 + `DwmFlush` 测桌面刷新节奏）：

  | 指标 | 重启鼠标前 | 重启鼠标后 |
  |---|---|---|
  | 移动事件频率 | 15 次/秒 | 111 次/秒（连续 3 秒约 131 次/秒） |
  | 事件间隔中位数 | 51.92ms | 7.71ms |
  | 桌面刷新频率 | 165Hz（10 秒 1650 次，最大间隔约 7.78ms） | 165Hz |
  | 主观体验 | 发涩、不跟手 | 恢复顺滑 |

  - 重启前：连续 10 秒收到 150 次移动事件，其中 31 次间隔 >100ms；同期桌面刷新正常。
  - 重启后：7 秒收到 778 次；其中连续 3 秒 394 次，最大间隔 15.13ms。
  - 原始证据目录：`E:\AgentWork\Windows\mouse-20261222\`（`measure.ps1`、`stat.py`、`summary.py`、`142437/142529/142736` 的 `.raw`/`.frame`）。

- **受控实验**：① 鼠标靠近接收器约 10cm 仍卡；② 保持电脑程序和系统设置不变，关闭鼠标实体电源约 5 秒再开 → 移动事件频率明显恢复，用户同步确认顺滑。前后以下程序保持同一进程运行：MouseBattery 4.6.0.0-32D1926C（PID 4672）、logioptionsplus_agent（PID 14548）、Edge 主进程（PID 28560，14:19 已重启、硬件加速 `enabled:true`）、Explorer（PID 29156）。
- **修正判断（作废 14:15 的推测）**：
  - 目前**没有证据**支持 MouseBattery 新增的用量趋势悬停卡片是本次卡顿的直接原因（旧版 4.5.2.0 对照同样卡）。
  - Edge 此前确实存在较高 CPU 占用，但 14:19 重启 Edge 并开启硬件加速后仍卡，直到开关鼠标电源才恢复 → **没有证据证明 Edge 高占用是本次鼠标卡顿的根因**。
  - 没有证据把本次问题归因于 NVIDIA 显卡、Intel Extension 更新或 Explorer 重启。
  - 已确认的直接表现是「鼠标输入事件异常稀疏」，不是桌面刷新异常（刷新始终 165Hz 正常）。
- **未确定 / 不写成结论**：深层触发原因（鼠标固件、无线连接状态、接收器或其他因素均只是可能方向，未验证）；不得直接写成已确认的无线干扰、固件故障或硬件损坏。
- **长期保留的做法**：MouseBattery 4.6.0.0-32D1926C 保持运行，两轮有效性能优化（隐藏不唤醒/按序列号读历史/缓存位图与局部重绘）保留；本次未再回滚或改业务代码。以后遇到类似鼠标卡顿，**先同时测 Raw Input 移动事件间隔和 `DwmFlush` 桌面刷新节奏**，先区分「输入异常」与「画面卡顿」，再决定排查方向。

## 2026-12-22 14:15 卡顿排查过程（已被 14:29 最终结论修正：Edge 高占用非根因，见上）

- 回滚到 4.5.2.0-97BEFE60 后用户反馈「还是有卡」→ 卡顿与本轮用量趋势功能无关，已恢复 4.6.0.0-32D1926C（Explorer 29156，attach-ok）。
- 系统排查：今晨 10:11:12 开机；10:17:16 Edge 启动（3 个标签页：WorkBuddy Manager / Dubias / 蚂蚁数科大模型服务平台），10:38 安装 Intel Extension 驱动更新（31.0.101.5445）。
- 空闲/持续占用采样（2026-12-22 14:10）：msedge 合计 ~4.05s/5s（≈0.8 核，PID 25092 浏览器进程 ~0.5 核、GPU 进程 23720 一度 5.16s/5s，命令行带 `--use-angle=d3d11-warp-webgl` 软件渲染）；`%LOCALAPPDATA%\Microsoft\Edge\User Data\Local State` 中 `hardware_acceleration_mode:{enabled:false}`；logioptionsplus_agent ~0.28–0.67s/5~10s（约 5–10% 单核）。MouseBattery 空闲 0.000s/5s；退出 MouseBattery 后 Explorer 仍 0.250s/5s。
- 建议用户：Edge 设置→系统→开启「使用图形加速（如果可用）」并重启 Edge；或先关掉重的标签页（尤其 Dubias）观察；若仍卡，再试退出 LogiOptions+（托盘退出）对照。不是本工具问题（旧版同样卡、空闲 CPU≈0）。

## 2026-12-22 14:05 回滚到 4.5.2.0 做对照排查（当前运行版本）

- 用户反馈 4.6.0.0 两轮性能优化后「还是有点卡，不如之前没添加功能那样」，要求保留本次代码并退回旧版验证是否为工具问题。
- 已保留：源码与构建快照在 `E:\AgentWork\MouseBattery\trend-hover-card-20261222\`（`snapshot-4.6.0.0-32D1926C-src.zip`、`MouseBattery-4.6.0.0-32D1926C.exe`、`MouseBattery.Native-4.6.0.0-32D1926C.dll`）；工作树源码未动；候选构建在 `standalone\candidate\`。
- 已回滚：`app\MouseBattery.exe` 换回 `MouseBattery-prev-97BEFE60.exe`（4.5.2.0，SHA256 `97BEFE60…`，12-11 加入用量趋势前的版本），优雅退出 → 复制 → 重启 Explorer（新 pid 5840）加载旧原生组件（`components\C823AB20…`）→ `--background` 启动 pid 6952。`events.log`：14:05:01 start build=4.5.2.0-97BEFE60 → 14:05:04 attach-ok pid=5840。`status.txt` Build=4.5.2.0-97BEFE60，无 CardProbe 卡片窗口。
- 待用户反馈：旧版下是否仍感觉鼠标发涩。若旧版不卡 → 问题在 4.6 的改动，继续定位；若旧版也卡 → 与本次功能无关（系统/其他程序）。

更新：2026-12-22。本轮新增「电量历史 + 可切换悬停卡片」：把只读的 XAML ToolTip 悬停卡换成自绘弹窗，四页签「现在 / 24 小时 / 7 天 / 30 天」，带曲线、一句话趋势、最近充电、续航估算与悬停查值；新增本地历史记录（可关闭、可清空）。版本 4.6.0.0。

## 2026-12-22 第二轮性能修复：缓存位图 + 空闲不唤醒（4.6.0.0-32D1926C）

- 用户反馈「好一点了，但还是有点卡，不如之前没添加功能那样」。进一步排查并处理：
  1. 卡片线程原先每 500ms 被 `MsgPublish` 唤醒一次（即便隐藏）。`Publish` 改为仅在 `g.shownFlag` 为真（卡片可见）时才 PostMessage；隐藏时只更新 `g.pending`，`DoShow` 自己读取。
  2. 跟踪定时器周期 50→80ms（12.5 次/秒）。
  3. 悬停查值重绘：原 `WM_PAINT` 虽按失效区裁剪，但 `Paint()` 仍全量跑曲线/文字度量。改为**整卡渲染缓存位图**（`cacheDc/cacheBmp/cacheOld`，缓存位图长期选中在缓存 DC 中）；整卡失效时 `Paint()` 画进缓存再 BitBlt 上屏；悬停提示条失效时只从缓存 BitBlt 该条 + `DrawCaption()` 画一行文字（`PaintChart` 里 caption 受 `g.drawCaption` 门控）。
- 坑（自测抓到）：① 曾试图在卡片隐藏时 KillTimer 跟踪定时器 → 悬停永远不再触发（跟踪定时器正是检测鼠标入胶囊的），已回退保持常开；② 缓存位图若在 BitBlt 前 SelectObject 回 old 或创建后未长期选中，会贴出默认单色位图（截图白/黑块）——现改为创建后保持选中、销毁时还原。
- 验证：`test.ps1` 59+18+9 全绿；真机冒烟通过（悬停 popup paints=1、切 7 天=2、空闲 3.5s 2→2、悬停查值出现「12-19 10:38 · 63%」、24h/30d 切换、移开隐藏）；截图 `evidence/card-smoke-20261222/`（02d-7d.png、04d-hover.png 为缓存方案下的放大图，浅色主题）。空闲 CPU 对照：退出 MouseBattery 后 Explorer 仍 0.250s/5s，说明该开销来自系统/其他程序，非卡片线程；MouseBattery 自身空闲 0.000s/5s。
- 部署：`Build=4.6.0.0-32D1926C`，EXE SHA256 `32D1926C0CE0FACBECCF675F1DCEEF84A296637CEEACBF923E38C0B36A6807CA`，内嵌 native `F390C61995829BF6B768A7B2CD6C347FA27A2FFE75CCC582AF14AF4191E66850`；已重启 Explorer（41468）加载新原生组件，`attach-ok`。

## 2026-12-22 悬停卡性能修复（4.6.0.0-4EC0858D）

- 反馈：用户感觉鼠标移动有点卡。排查：卡片曾每 500ms 无条件整块读取并解析 1MB 历史映射（即使隐藏），且曲线悬停时每动一格就整卡重绘（`WM_PAINT` 忽略失效区域）。
- 修复（`native/OwnedCard.h`）：① 卡片隐藏时只在 `WM_APP+11` 采纳快照、不再调用 `RefreshHistory`，`DoShow` 时再刷新；`RefreshHistory` 先只读序列号（`HistorySeq()`）变化才做整块解析。② 悬停提示条单独失效（`InvalidateCaption`），`Paint` 支持偏移绘制，`WM_PAINT` 按 `ps.rcPaint` 只光栅化该条。③ 期间试过隐藏时停跟踪定时器，会导致悬停不再触发（回退），跟踪定时器保持常开。
- 验证：冒烟通过（悬停弹出、切页签、空闲 3.5s 重绘 2→2、悬停查值、移开收起）；空闲 CPU 5s 增量 explorer 0.016s / MouseBattery 0.000s / hidmon 0.047s。测试 59+18+9 全绿。
- 部署：`Build=4.6.0.0-4EC0858D`，内嵌 native `EABFF0AA605838C39BAB6446F12B349D001579862FF12BF7A4D5967C4F2472C4`，已重启 Explorer（39092）加载新原生组件；正式版运行中，`attach-ok`。

## 2026-12-22 电量历史与可切换悬停卡片（4.6.0.0）

- 定案文档：[trend-hover-card.md](../proposals/trend-hover-card.md)（功能范围、坑清单、风险预案、验收标准）。实现与定案的差异：悬停检测不依赖 XAML 指针事件，改为卡片线程每 50ms 轮询光标（合成输入下 XAML PointerEntered 不触发；razer-taskbar 同为轮询做法）；页签切换时卡片随内容变尺寸（现在页 240×244 DIP，曲线页 340×320 DIP，150% 下 360×366 / 510×480 px）。
- 托管侧：新增 `src/BatteryHistory.cs`（`history.tsv` 每行 `UTC ms \t 稳定键 UnitId \t 设备名 \t 电量 \t 充电码`；只记真实读数；同值 60 秒内不重复；稳定时 30 分钟心跳；保留 30 天、单设备 1500 点、最多 4 设备；原子写；开关/清空）。`src/TaskbarPublisher.cs` 新增历史共享内存 `Local\MouseBatteryHistory.v1`（1MB，惰性创建；布局：0..4 magic `0x48495354`、4..8 sequence（奇偶屏障）、8..12 设备数、记录从 16 开始：u16 keyLen+UTF16 key、u16 nameLen+UTF16 name、u32 count、每点 i64 ms + i16 percent + u8 charging；内容不变不重写）。`src/Program.cs` 每次成功轮询调用 `history.Record(..., DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())`（墙上时钟），RefreshDisplay 中 `Dirty` 才发布并保存；启动 Load 后 MarkDirty 立即发布旧历史；退出时再保存；设置窗新增「记录电量历史」开关（注册表 `HKCU\Software\MouseBatteryTray\HistoryEnabled`）与「清空历史」（带确认）。`src/Ui.cs` 设置窗高度 502→548、降级 426→474。
- 原生侧：新增 `native/OwnedCard.h`（独立线程 + `MouseBatteryOwnedCard` 窗口类，`WS_EX_TOOLWINDOW|WS_EX_TOPMOST|WS_EX_NOACTIVATE|WS_EX_LAYERED`，GDI+ 自绘；`WM_ERASEBKGND` 返回 1、内存 DC 双缓冲；先 SetWindowPos/SetWindowRgn 再 ShowWindow 不闪首帧）。`native/TaskbarView.h` 移除整棵 XAML ToolTip 树与更新逻辑；Update() 末尾调用 `card::NotePill(v)`（发布任务栏胶囊屏幕矩形）与 `card::Publish(s,light)`（复制快照并发 `WM_APP+11`）；Remove() 调 `card::Shutdown()`，右键菜单打开时 `card::Reset()` 收起卡片。健康串保留 AppearanceProbe 断言的 tickHigh/tickCritical/other/kind，并追加 `card=<diag> paints/shops`（拼写：`card=visible tab=.. paints=.. shows=..`）。
- 卡片行为：光标进入胶囊矩形 350ms 后弹出（默认「现在」页）；保持区 = 胶囊 ∪ 卡片 ∪ 两者间走廊（`InKeep`），移出即 110ms 淡出隐藏并进入 300ms 冷却；Esc 或右键菜单出现时收起；弹出 140ms 淡入（仅分层 alpha，无位移）。页签点击 `WM_LBUTTONUP` 命中 `tabRects`；设备 chips 点击切换 `selName`；曲线区 `WM_MOUSEMOVE` 设 `hoverT`，画布计算最近点（容差 = 量程/120）显示「MM-dd HH:mm · NN%」或「此时段无记录」；切页签后到光标真正移动前不发悬停提示（避免卡片变大后误触发）。绘制：折线+淡色面积+末点圆点；相邻点间隔 >4h 或 |Δ|>25% 断开不连线；充电（charging 1..3）边/端点用绿色 `CatGreen`，放电用身份色（gaming=Mauve / office=Sapphire，第二只设备用与当前相反的推断）；y 轴 0/25/50/75/100；x 轴 24h 用 HH:mm、7/30 天用 MM-dd。续航按 BatteryHub 门槛：最近读数 ≤3h、不在充电、从最新点回退（遇充电/回升 / 间隔 >4h 或 >25 跳变即停）、≥4 点、观察 ≥2h、跌幅 ≥3%、速率 0.02–12%/h、≤90 天，不满足显示「数据不足」。重绘门控：内容指纹（快照关键字段+历史 seq+页签+选中设备+悬停时间不参与）不变不 Invalidate；已实测空闲 3.5s paints 不变。
- 已知坑（本轮实测）：① 合成输入（SetCursorPos/mouse_event）不触发 XAML PointerEntered → 卡片必须自行轮询光标；② 多次探针/重启后，Explorer 里残留的旧原生模块卡片线程仍在轮询并弹出“幽灵卡片”，导致 FindWindow 找到旧窗口、显示旧版布局——现已在 Remove() 发 `WM_APP+14` 销毁窗口/退出线程；验证时重启了一次 Explorer（pid 11184→24220）；③ 旧测试的 15 秒隐藏期望与 12-11 的 15 分钟保留不一致，已同步修正 `Tests.cs` 与 `PublisherTests.cs`；④ 测试 exe 一直未重编会读到旧产物，以 test.ps1 输出和文件时间戳为准；⑤ PowerShell 5.1 脚本含中文路径必须 UTF-8 BOM（`build-standalone-native.ps1`、`build-card-probe.ps1`、`tools/card-smoke.ps1` 已加）；⑥ `PublishHistory` 必须复用快照模式的 0..4 / 8..end 分段写，不能整段覆盖 4..8 的 sequence。
- 验证：`test.ps1` 全绿 = 逻辑 59（含新增：记录/60s 去重/变化即记/30min 心跳/30 天裁剪/1500 点上限/开关停止/清空/稳定键/save-load 往返）+ IPC 18 + 恢复 9 + RawInput 3/3。`AppearanceProbe` 8/8（含新 health 的 `card=` 字段）。真机（150% DPI，2560×1600，任务栏 0,1528,2560,1600）：用新增 `src/CardProbe.cs` + `build-card-probe.ps1` 发布合成快照与 30 天合成历史（含充电段与 6h 断档），`tools/card-smoke.ps1` 驱动光标：悬停弹出 `visible tab=0 w=360 h=366`；点「7 天」→ tab=2、`510×480`；空闲 3.5s paints 2→2；鼠标移入图表 paints 2→3 并出现「12-18 21:57 · 63%」；点「24 小时」→ tab=1；「30 天」→ tab=3；点第二只鼠标名 → 图表换成 M750 蓝宝石色、摘要「过去 7 天：16% → 85%，升了 69%」；从胶囊经缝隙分段上移到卡片全程保持可见；移开后窗口隐藏。截图与日志：`E:\Agent任务\进行中\MouseBattery\evidence\card-smoke-20261222\`（01-hover-now / 02-tab-7days / 04-chart-hover / 05-tab-24h / 06-tab-30d / 09-7d-chip2 / 10-settings 等；crops/ 为放大图）。设置窗 PrintWindow 截图确认新开关与「清空历史」按钮布局正常。
- 部署：`deploy.ps1 -Candidate E:\Agent任务\进行中\MouseBattery\standalone\candidate\MouseBattery.exe` 成功。`Build=4.6.0.0-71072B4A`，EXE SHA256 `71072B4A380A5CC8F0D418E65F896C47FC922662D1F70FF5EE094CAED89FEF1E`；内嵌 native SHA256 `B0F4CDA26174595220E92AC24A5FE24ABC80458073263EE3AA0802573F47B23C`；备份 `app\MouseBattery-prev-97BEFE60.exe`（4.5.2.0）。`events.log`：01:01:42 start build=4.6.0.0-71072B4A → attach-ok pid=24220（Explorer 24220 为验证时重启的实例）。部署后 `status.txt`：`History=on`、`Native=initialized | hidden st=0`，`data/history.tsv` 已创建（仅 BOM，尚无读数）。
- 未验证 / 已知限制：部署当下鼠标处于休眠（`C54D: HID response timeout；接收器在位但未扫到已配对鼠标`），**没有用真实鼠标在新版上做过悬停**（交互验证用合成快照+合成历史完成）；真实充电/断档/续航数据、跨重启保留、多显示器/其他 DPI、全屏游戏/全屏应用下弹窗与「不遮挡」、淡入淡出连续帧观感均未实测（静态截图不能作为连续动画验收）。设置窗在 150% 下高度够用（截图验证）；`记录电量历史` 开关点击与「清空历史」确认框未做真机点击验证。历史时间基于本机 UTC 墙上时钟；系统时间大幅回拨/前拨时裁剪按传入 now 处理。卡片切页签会改变尺寸（由 240→340 DIP 居中放大），光标可能因此落到图表区（已抑制悬停提示直到光标再移动）。
- 改动文件：`src/BatteryHistory.cs`（新）、`src/CardProbe.cs`（新，探针）、`src/TaskbarPublisher.cs`、`src/Program.cs`、`src/Ui.cs`、`src/Tests.cs`、`src/PublisherTests.cs`、`native/OwnedCard.h`（新）、`native/TaskbarView.h`、`build.ps1`、`build-probe.ps1`、`build-standalone-native.ps1`（BOM）、`build-card-probe.ps1`（新）、`test.ps1`、`tools/card-smoke.ps1`（新）、`docs/proposals/trend-hover-card.md`、本文件。均未提交（git 工作树还含 12-11 起未提交的旧读数保留改动）。

更新：2026-12-11（晚）。按用户选择把「读不到就收起」改成「保留最后一次读数、变暗显示，15 分钟没有新读数才收起」（见下节「旧读数保留」）。上午那轮是 taskbar.dll 适配。

## 2026-12-11 晚 旧读数保留（用户反馈「又没有了」）

- 现象定性：19:32:43 最后一次读到 48%，之后鼠标睡眠、接收器不再回应；`native-worker.txt` 在 19:33:08 出现 `read-check-fail … tick=24983000`（快照的 `tick` 即最后一次成功读数，已过 15.5 秒），胶囊被收走；19:35:19 用户一动鼠标，`insert-ok` 立刻恢复。即「读不到就收起」不是新故障，是既有设计，代价是鼠标静止一会儿后任务栏上就空了。
- 设计取舍（用户 2026-12-11 19:59 选择）：**保留旧读数、变暗显示**，而不是读不到就隐藏。
- 实现：`src/Battery.cs` 的 `DisplayState` 引入 `FreshMs=15000` / `HideMs=900000`。`DisplayedView` 不再因 `Failed` 排除设备（只排除 `Missing`，即设备树变化证明真的拔掉），窗口从 15 秒放宽到 15 分钟；`DisplayedFailed` 改为「设备失败 **或** 读数超过 15 秒」。native 侧 `native/TaskbarView.h` 的 `Read()` 快照新鲜度门槛同步 15000→900000（发布者存活由 owner 进程句柄保证，worker 随宿主退出）。state=2 的变暗渲染（颜色 ×0.72、数值 alpha 190、悬停卡「正在重连 · 上次读数」）原本就有，这次只是让它有机会被看到。
- 验证：`test.ps1` 新增 4 条断言全绿（失败仍可见且变暗 / 16 秒后仍可见 / 32 秒仍是旧读数 / 超过 15 分钟才收起）；部署 `Build=4.5.2.0-97BEFE60`（20:01:57 `attach-ok pid=15036`）；用 `snapshot-stale.ps1` 注入「tick 落后 2 分钟、state=2、48%」的快照，健康映射布局串为 `visible … state=2 … pillTopARGB=47,116,199,236`（对比新鲜时 `state=1 … 88,203,166,247`），说明胶囊留在任务栏上并且确实变暗，恢复新鲜读数后回到 state=1。
- 未验证：真实鼠标睡满 15 分钟后的收起行为（没等到）；真机观察仍以用户为准。

更新：2026-12-11。本轮修复「Explorer 重启后电量胶囊消失且永久降级」——根因是 12-09 的 Windows 更新换掉了 `taskbar.dll`，Explorer 12-11 09:14 重启后才加载新镜像，native 不认识新指纹（见下节）。

## 2026-12-11 taskbar.dll 26100.10248 适配

- 现象与定性：09:14:37 `taskbar-missing` → 09:14:39 `taskbar-back` / `taskbar-pid 15992->31740` → 09:14:42 `attach-failed error=1114`（ERROR_DLL_INIT_FAILED）→ `degraded … unsupported taskbar.dll profile 8718CD74-00321000-00331E81`。`C:\Windows\System32\taskbar.dll` 的 LastWriteTime 是 2026-12-09 09:10（KB5135565 / KB5135566 / KB5137299 同日安装），文件版本仍是 10.0.10011.16384，但 PE 三元组从 `3E7142A2-00320000-00335492`（26100.10068）变成 `8718CD74-00321000-00331E81`（26100.10248）。旧 Explorer（pid 15992）12-09 前就启动了，内存里还是旧镜像，所以 12-09 22:14 那次附着仍成功；12-11 09:14 重启才换成新镜像。
- 为什么不是「重启一下就好」：未知指纹走自动适配，而自动适配要在 Explorer 里过运行时链校验；09:14:42 时 Explorer 才 4 秒大，任务带还没建好，校验被拒（`native-worker.txt`：`auto-adapt-fail chain-rejected` / `profile-failed`）。随后 `state==4` 直接抛 `NotSupportedException` → `EnterDegraded` 永久降级，不再重试。更糟的是 `state=4` 留在共享健康映射里，即使换了修好的 EXE，下次启动读到旧状态也会立刻降级（本轮实测确实先出现 `profile-retry attempt=1`）。
- 修法一（根治）：`native/NativeHost.cpp` 的 `CheckProfile` 改成行表（`{stamp,image,check,site,host,frame,decref}`），新增 26100.10248 行：`site=0x1D3C28`、`host=0x6A520`、`frame=0xAC1A4`、`decref=0x38170`，`siteHostOffset=0x1E8`、`elementOffset=0x10`。这次 msdl 上有符号（`Taskbar.pdb`，GUID `786A3A16-1D8F-A48D-74B7-D7EE48508A9D`，age 1），所有 RVA 由 `tools/sym-enum.ps1` 枚举后逐条反汇编核对：`TaskbarHost::FrameHeight @0xAC1A4`（体与 10068 的 0xAC1B4 逐字节同）、`std::_Ref_count_base::_Decref @0x38170`（未变）、site 表 34 个槽与 10068 的 `0x1D2C28` 表一一对应（`0x6A520` 仍是槽 4，体只差一个 call 位移）。注意 PDB 里的 `CTaskBand::GetTaskbarHost @0x1222A0` 是另一个签名（返回指针），**不是**派发要用的入口。
- 修法二（容错）：`src/NativeHost.cs` 的 `state==4` 不再一次就永久降级，改为 2/4/8s 退避重试，连续 4 次才抛；任务栏换 PID 时清零计数。这条是本轮启动能活下来的关键（共享映射里残留的旧 `state=4`）。
- 修法三（顺手）：`native/TaskbarView.h` 的 `root-ok` 诊断改成只在状态翻转时写。原来每次 500ms 派发都写一行，`C:\ProgramData\MouseBattery\native-worker.txt` 两天涨到 42.9 MB / 1,068,050 行 `root-ok`。旧文件未删（仍是 42.9 MB），需要时可手工清理。
- 验证：① 离线 `NativeProbeTaskbar` 返回 0（指纹已认）；② 09:37:55 部署后 `profile-retry attempt=1` → 2 秒后 `attach-ok pid=31740`；③ 用 `snapshot.ps1`（写共享映射的合成快照，脚本在 `E:\AgentWork\MouseBattery\adapt-10248-20261211\`）注入 `state=1 pct=52`，`native-worker.txt` 依次出现 `root-ok` → `insert-before` → `insert-ok`，说明 site 表 → TaskbarHost → 容器 → XamlRoot 整条链和插入都真的通了；④ 合成快照期间 health 布局串为 `visible position=0 percent=52 x=1335.33 y=0 width=56 height=48 parent=Windows.UI.Xaml.Controls.StackPanel style=catppuccin pillWidth=52 pillHeight=28 state=1 kind=office`，证明元素真的排进了任务栏 StackPanel（不只是 Insert 返回成功）；⑤ Explorer pid 全程 31740 未变、未崩；⑥ `test.ps1` 全绿（`tests.txt` / `publisher-tests.txt` / `recovery-tests.txt` 三份均 0 个 FAIL）。
- 未验证：验证时两只鼠标都在睡眠（`C54D: HID response timeout`、C548「接收器在位但未扫到已配对鼠标」，`GetLastInputInfo` 显示用户已离开 8 分钟），所以**没有观察到真实电量数字**；鼠标唤醒后应自动出胶囊。视觉截图没拿到干净图（设置窗挡住任务栏、`PrintWindow` 抓不到胶囊层、快照与宿主 10 秒轮询互相覆盖），以布局串为准。自动适配为何被拒只定性为「Explorer 刚重启、任务带未就绪」，未做「重启 Explorer 复现」实验（会打断用户现场）。

更新：2026-12-06。本轮新增独立看门狗 `hidmon.exe`，修复「国考云进/退考试重启 Explorer → 宿主 EXE 被硬杀 → 任务栏显示消失且不自愈」（见下节）。无需再手动重新拉起。

## 2026-12-06 守护进程（hidmon.exe）

- 根因定性：12-05 两次（进考试 13:28、退考试 15:47）宿主消失后 `events.log` 只有 `start + attach-ok`、没有 `exit`，`native-lifecycle.txt` 没有新 `DetachResult`。结论是**外部硬终止**（考试客户端回收外壳时连带杀进程），不是代码自杀。工具内部的所有自愈（托盘兜底、退避重连、心跳自愈）都在进程内，进程没了全部无效。单独重启 Explorer 不会杀宿主（本轮 4 号验证：宿主存活、2 秒内 `attach-ok` 新 PID）——是考试客户端额外强杀才触发。
- 实现：新增 `src/Watchdog.cs`，独立编译成 `hidmon.exe`（`build-watchdog.ps1`，仅 6.6KB、无窗口无托盘无注入）。每 2 秒检查 `MouseBattery.exe` 是否运行，不在就 `--background` 拉起。用命名事件 `Local\MouseBatteryTray.WatchSuspend.1` 区分硬杀与主动退出：宿主启动时 Reset、主动退出时 `ExitThreadCore` Set，被硬杀时事件保持 Reset → 拉起。命名互斥 `Local\MouseBatteryTray.Watch.1` 防多开。快速连续拉起 30 秒内超过 3 次则退避，避免和考试系统互相 Kill 循环。自启项 `HKCU\...\Run\HidMonitor`，`hidmon.exe --uninstall` 可卸载。
- 宿主只加握手两行（`Program.cs` Main 包一层 guard.Reset、ExitThreadCore guard.Set），`build.ps1` 把 `Watchdog.cs` 加入源列表并加 `/main:MouseBattery.Program`（两个 Main 入口需显式指定）。内嵌 native DLL 未变，不需重启 Explorer。
- 验证（本机实测，`test.ps1` 全绿）：① 强杀宿主 → 4 秒内新 PID 拉起、`attach-ok`；② `--exit` 主动退出 → 12 秒后宿主仍不在、watchdog.log 无新 relaunched；③ 修复后再强杀 → 仍能拉起；④ 单独重启 Explorer → 宿主存活并自动重连。中途抓到并修复一个时序 bug：看门狗原来在 sleep 前读 suspend 状态，宿主恰好在 sleep 期间主动退出会误拉起；已改为 sleep 后重读（`Watchdog.cs:47`）。
- 部署：`hidmon.exe` SHA256 `1ECA20DD42B20B557B97BCEC4109E1BD8F9FD93FBDEEBB7DD331F34E3D1B72DE`（2026-12-06 05:15），已在正式目录启动，自启已注册。看门狗日志 `data/watchdog.log`（64KB 轮转）。注意：`deploy.ps1` 目前只部署主 EXE，看门狗需单独跑 `build-watchdog.ps1` 复制到 app 目录。
- 未验证：考试系统实际进/退考试时的真机自动恢复（本轮用等价的强杀模拟，因当时未开考试）；宿主因未处理托管异常消失时是否同样被拉起（代码上应有同样效果，未专门制造异常）。

更新：2026-12-03。本轮修复「国考云退出后 Explorer 重启 → 工具弹框并退出」（见下节）；2026-11-16 那一轮按 unslop 走查修复用户截图指出的设置窗与悬停卡缺陷（Catppuccin 契约内的精修，非改品牌），已晋升正式版；17:25 又修复造成 0xC0000374 崩溃的 Raw Input 分配回滚，并补齐高 DPI 下头部标记/开关尺寸与单鼠标卡片留白；21:5x 修复「任务栏最左侧」把左端刷成黑块的布局缺陷。历史轮次见各 dated 交接与 [track-flicker](2026-11-06-track-flicker.md)、[soft-colors](2026-11-06-soft-colors.md)、[settings-redesign](2026-11-06-settings-redesign.md)。

## 当前正式交付

- EXE：`E:\Agent任务\进行中\MouseBattery\app\MouseBattery.exe`。
- EXE SHA256：`4AA5AD6654370D50C5D389BC91697341C74B91B5FF62CB47EEC94856B1B76F57`（2026-12-22 21:26 部署，4.6.0.0）。
- 内嵌 DLL SHA256：`C823AB20751C0D0B3C688FB56A16B50B397E0F4709FD04266F468C3F67C85445`（运行时组件目录 `components\<hash>\MouseBattery.Native.dll`；注入是每次重新加载，改 native 无需重启 Explorer）。
- 回滚备份：`MouseBattery-prev-2687DD4F.exe`（2026-12-06 版，本轮部署前）；`MouseBattery-prev-01456870.exe`（12-03 首个 4.5.2.0 候选，退避门控有缺陷，仅留档）；`MouseBattery-prev-00CCE6DA.exe`（4.5.1.0，`00CCE6DA6901BFA48DEDC5CE648D3443D8ADA5408C3555859125EDB27D0E527E`）；`MouseBattery-prev-7F082EFA.exe`（事故前版本，`7F082EFA66DF5C31D43E8A05DCA48C963DC303B5B75321F12DA80332129E9D5C`）与 `prev-1FBBE38F/842F071C/94383186/414EBF86/93761DCD/BA773DED/EE723821.exe`、`robust-v3.2\baseline\MouseBattery-B1705B08.exe` 均在。
- 2026-12-11 20:01:55 启动 PID 46320；`Native=initialized`（已附着 Explorer 15036，12:36 重启后的实例），`test.ps1` 全绿。Startup=True、RawInput=on、position=0（系统托盘与时钟）。

- `Native=initialized | visible position=3 percent=53 x=275.333344 width=56 height=48 … pillWidth=52 pillHeight=28 … kind=gaming`：position 3 走 Canvas 悬浮（无暗块），读数距左端 TrafficMonitor 面板 14 DIP。
- 本轮证据：`E:\Agent任务\进行中\MouseBattery\design-sheet\settings\settings-candidate-20261116-180958.png`（150% 真机设置窗）、`settings\sheet-S-light/dark.png`（控件状态矩阵）、`dwell-20261116-181346\now.png`（真机悬停卡）、`standalone\candidate\build-manifest.json`。

## 2026-12-03 P2 三条（事件日志 / 托盘兜底 / 部署脚本）

- 事件日志：新增 `data/events.log`（超 256KB 轮转为 `.1`），记录 start、taskbar-missing/back、taskbar-pid 变化、attach-ok/attach-failed（带 Win32 码与退避）、frozen、degraded、tray-fallback on/off、exit。`NativeHost.Log` 用回调注入，native 层不依赖 UI。
- 托盘兜底：`NativeHost.Available`（attached && 任务栏存在 && 心跳新鲜）为假且持续 20s 时创建托盘图标继续显示电量；胶囊恢复 5s 后自动移除。与永久降级共用 `EnsureTrayIcon`/`DropTrayIcon`。**不弹气泡**——考试全屏时弹窗比看不到更糟，这是有意的取舍。
- 部署脚本 `deploy.ps1`：候选哈希与内嵌 DLL 和当前部署比对（native 不同则警告需要重启 explorer）→ 优雅退出（20s 不退就中止，绝不强杀）→ 备份 `prev-<旧哈希8>` → 复制 → 校验 → 启动 → 等 `Build=` 出现（30s 不出现自动回滚并重启）→ 等 `Native=initialized`（只警告）→ 追加 `deploy-record.txt` → 回写交接文档的 EXE 哈希行并回读校验。`-WhatIf` 只预览。
- 脚本踩的两个坑：① `Assembly.LoadFile()` 会把目标 EXE 一直映射住，随后 `Copy-Item` 报 “being used by another process”，改用 `Assembly.Load(File.ReadAllBytes())`；② 脚本必须存成 UTF-8 **带 BOM**，否则 PS 5.1 按 ANSI 读中文直接语法错，编辑后要补 BOM。
- **复现到 13:25 那次失败的同类错误码**：`evidence/tray-fallback-p2b-20261203.log` 记录 `attach-failed error=126`（ERROR_MOD_NOT_FOUND，出自 `NativeAttach` 里 `RemoteModule(pid, kernelbase.dll)` 的模块快照），2 秒后重试 `attach-ok`。即 explorer 刚起来时模块枚举拿不到 loader 模块，是瞬时状态；旧代码正是在这里弹框退出。不能证明 13:25 那次一定是 126，但时序、代码路径与可复现性一致。
- 验证：`test.ps1` 全绿；`evidence/tray-fallback-p2b-20261203.log` 时间线：14:18:58 杀 explorer → 14:19:19 `tray-fallback on` → 14:19:29 任务栏回来 → 14:19:31 `attach-failed error=126` → 14:19:35 `attach-ok` → 14:19:40 `tray-fallback off`，全程无窗口无弹框。
- 未验证：托盘图标在 Win11 托盘溢出区是否可见（没钉到常显区，未做目视确认）；`deploy.ps1` 的回滚分支未真实触发（只走了正常路径与 `-WhatIf`）。
- 后续（未做）：`RemoteModule` 依赖 kernelbase 快照正是 126 的来源，原生侧改成按名字重试解析或换注入方式，可省掉一次失败尝试。
- 部署：由 `deploy.ps1` 自动完成（PID 19752，`Build=4.5.2.0-EE723821`）。

## 2026-12-03 P1 三条（心跳自愈 / 注入不卡界面 / 状态带版本）

- 版本 4.5.1.0 → **4.5.2.0**；内嵌 DLL 仍 `1560353995…`（未改 native，部署不需重启 Explorer）。
- 心跳冻结自愈：`ReadHealth` 暴露 `healthStale`（state=2 且 tick 停更 >10s）；`Maintain` 持续 30s 后置 `Frozen=true` 且 `attached=false`，`Program` 见 `Frozen` 走 `EnterDegraded`（托盘继续显示电量 + 气泡「重启资源管理器可恢复胶囊」）。依据：原生 worker 每 500ms 重写心跳（`NativeWorker` 的 `WaitForMultipleObjects(...,500)` 循环），停更即 worker 卡死或进程已死，而胶囊会继续显示旧百分比；11-05 深审「健康恢复」一行列的就是这个缺口。
- 注入移出 UI 线程：新增 `AttachLoop` 单线程 + `attachSignal`/`gate` 状态机；`Maintain` 只投递请求并收割结果，不再在 WinForms 定时器线程上执行 `NativeAttach`（原生内部两处 10s 等待）。`Dispose` 先停线程再 detach；线程 25s 内未结束则跳过 `FreeLibrary`（进程即将退出，宁可漏一个引用也不在运行中的代码上卸载）。
- 状态带版本：`status.txt` 首行新增 `Build=<AssemblyVersion>-<EXE SHA256 前8位>`，本轮实测 `Build=4.5.2.0-BA773DED`。
- 验证：`test.ps1` 全绿（48 逻辑 + 18 IPC + 9 恢复 + canary 3/3）；`evidence/explorer-restart-p1-20261203.log`：杀 explorer 后 20s 无外壳期间工具存活、无弹框，explorer 拉起后 **1.0 秒** 内恢复；`evidence/explorer-restart-p1b-20261203.log`（最终构建）：14:05:10.8 `等待 Windows 任务栏恢复` → 14:05:13.0 `等待任务栏组件` → 14:05:15.2 `initialized … state=1`，全程无窗口无弹框；随后 2 分钟无 `Frozen` 误判。
- 退避门控修正：`healthPid` 单独记录健康视图属于哪个任务栏进程，只有真正换手才清空退避；否则每 tick 都会把 `nextRetry` 归零，退避形同虚设（首个 4.5.2.0 候选 `01456870` 就是这个问题，已留档不部署）。
- 未验证：注入失败时的界面响应性（需要人为让 attach 失败的夹具，本轮未做）；`Frozen` 分支本身未现场触发（没有制造卡死 worker 的手段）。
- 部署：`--exit` → 备份 `app\MouseBattery-prev-01456870.exe` → 复制 → SHA256 `BA773DED…` 校验 → `--background`（PID 30236）。
- 改动文件：`src/NativeHost.cs`、`src/Program.cs`。

## 2026-12-03 Explorer 重启后弹框退出（把可恢复的重连失败当成致命错误）

- 现象（用户截图）：用国考云考试客户端、退出后任务栏胶囊消失，弹出「鼠标电量 / 无法连接 Windows 任务栏：任务栏组件未响应 | initialized | visible position=0 percent=73 …」，点「确定」后进程退出。
- 证据链：`explorer.exe` 13:24:58 重启（新 PID 3176，旧 PID 消失）；`data/status.txt` 13:25:00 写 `Native=等待 Windows 任务栏恢复`（那一刻 `FindWindow("Shell_TrayWnd")` 返回 0）；`data/native-lifecycle.txt` 13:25:08 写 `DetachResult=0`（attached=false，进程已退出）。即考试客户端退出时回收了外壳，工具在任务栏刚回来的几秒内重连失败，把可恢复条件当成了致命错误。
- 两个缺陷：
  1. `NativeHost.Maintain()` 在 `attach` 返回非 0 时 `throw new Win32Exception`，`Program.ShowNativeError` 直接 `MessageBox + ExitThread` → 弹框并自杀；重连只在 `explorerPid!=pid` 那一次触发，失败后没有下一次机会。
  2. 健康映射是会话级命名对象，`view` 打开后永不释放：Explorer 换手后仍读旧进程的最后一次快照，于是把「已死的 worker」报成「任务栏组件未响应」，真实错误码也没进消息。
- 修复（仅托管层，内嵌 native DLL 未变，**部署不需要重启 Explorer**）：
  - `Maintain()`：attach 失败改为 `attached=false` + 退避重试（2s→4s→8s→16s→30s 封顶），状态写成 `连接任务栏失败（错误 N），Xms 后重试 | <细节>`，绝不抛异常退出；成功时清空退避。
  - 新增 `ResetHealth()`：`explorerPid` 变化时释放 mapping/view 并重开，读到的是当前 Explorer 的实时状态。
  - `Program.RefreshDisplay()`：`Win32Exception` 改走 `EnterDegraded`（托盘图标继续显示电量 + 气泡说明），删除 `ShowNativeError` 的「弹框 + ExitThread」路径。
- 验证（本机实测两次）：`evidence/explorer-restart-20261203.log`（taskkill 后 20s 没有 explorer，工具全程存活、无窗口无弹框；explorer 拉起后 2s 内 `Native=initialized … state=1`）；`evidence/explorer-restart-fast-20261203.log`（杀 explorer 后 1s 立刻拉起＝事故时序：13:38:14.9 读到 `initialized |`，13:38:17.1 恢复 `visible position=0 percent=73 … state=1`）；`evidence/pill-crop-20261203-1342.png` 为任务栏实拍，胶囊显示 `73%`。
- 未验证：13:25 那次 attach 的具体 Win32 错误码（旧版消息不带码）。两次复现里 explorer 重启后首次注入都成功，失败分支未被现场触发；新版本已把错误码写进状态行，复发可直接定位。
- 回归：`test.ps1` 全绿（48 逻辑 + 18 IPC + 9 恢复 + Raw Input canary 3/3）。
- 部署：`--exit` 优雅退出 → 备份 `app\MouseBattery-prev-7F082EFA.exe` → 复制新 EXE → SHA256 校验 `00CCE6DA…` → `--background` 启动（PID 47444）。内嵌 DLL 仍为 `1560353995…`，与旧版逐字节一致。
- 改动文件：`src/NativeHost.cs`、`src/Program.cs`（均未提交；工作树另有 11-20 起的 native 自动适配改动同样未提交）。

## 2026-11-16 圈出缺陷二次精修（任务栏示意图与轨内刻度）

- 用户红圈两处：设置窗「显示位置」整段示意图、悬停卡电量轨的两处刻痕。判定为轻度 slop 精修（Catppuccin 品牌不变）。
- 示意图：原「一排白色占位块」改画成可识别的 Win11 任务栏——开始四格（accent）、搜索/文件夹/浏览器/聊天线图标、托盘 chevron/wifi/音量、右对齐实时时钟（HH:mm + MM/dd，15s Timer 跨分钟才 Invalidate）、show-desktop 细条；全部 GDI+ 自绘且避开四个落点区。未选落点改「虚线胶囊槽」（镜像胶囊自身形状，3-3 dash、muted α150；hover/pressed 填身份色 α34/62），点击目标首次可见。Zones/VisualOrder/键盘与 AX 语义未改。
- 电量轨刻痕：原「上下出挑 12/14 band」在臂距读作刮痕（用户红圈）。改轨内分段标记 2×6（`Ui.NotchWidth=2/NotchHeight=6`，y=4 落在 6 高槽内），中性色=卡材质（浅=Surface 白、暗=Base 落在 Surface→Scrim 渐变轨行），读作「在 20%/10% 处切开」；越过阈值独立点亮 Yellow/Red 不变。托管 `NotchHalf=1`、原生 tick Margin 39/19、探针中性期望改 255,255,255 / 30,30,46。
- 回归：48 逻辑 + 18 IPC + 8 真机原生渲染全过；Raw Input canary 4/4、越界 0；控件矩阵明暗已查看；150% 真机设置窗与真机悬停卡 dwell 已查看（dwell series 第 5 帧起稳定 ~3 万像素差、18/24 过阈，其余为淡入期）。
- 部署：promote-candidate.ps1 优雅退出→备份 B1705B08→复制→双哈希校验→--background（PID 49396）。最新 component 目录=54E9CD7E… 确认新 DLL 加载。
- 未验证：暗色主题真机设置窗（系统浅色，暗色由控件矩阵覆盖）、隔夜/睡眠唤醒、Explorer 外部重启后自动恢复、≥30 分钟无崩溃观察。
- 遗留建议（未改）：companion 行双列+身份点（§2.2）、悬停胶囊数字改身份色（§4.2）。
- 改动文件：src/Program.cs（仅示意图/NotchHalf/轨刻 hunk）、src/Ui.cs、native/TaskbarView.h、src/AppearanceProbe.cs、docs/proposals/catppuccin-design.md。并行轮的 Raw Input/高 DPI/aPad hunk 与 test.ps1 保留未提交，未混入本提交。512 字节 ABI、堆修复表达式、Battery.cs/Hid.cs/TaskbarPublisher.cs/NativeHost.* 未动。

## 2026-11-17 双鼠标"跟随正在使用"修复（匹配规则）

- **更正上一节的错误结论**：WM_INPUT 一直都有投递，之前几次测到 `RawSeen=0` 是因为那几十秒用户没有移动物理鼠标（注入的 SendInput 不算真实设备输入，且其 `hDevice=0`）。加了 `GetRegisteredRawInputDevices` 回读后确认注册有效（`got=1 flags=256 usage=1,2`），随后 `RawSeen` 随真实移动正常增长。
- 真正的 bug 在匹配：原始输入报的是鼠标接口 `MI_00`，而电量读数来自厂商接口 `MI_02`。`KeyForRawPath` 用 `token:接口序号` 精确比较，于是永远对不上——`status.txt` 里 `ActiveKey` 从 11-16 起一直是 `(none)`，这就是"在用游戏鼠标却显示办公鼠标"的原因。
- 修复：先做精确匹配，失败时退化为按产品 token 唯一命中（`v.Token.StartsWith(token+":")`，且只有一个设备时采用）。设备内部键实测为 `PRO X 2 DEX|c0a0:02`、`Signature Plus M750 L|c548:02`。
- 离线验证（临时 csc 编译 Battery.cs + 测试 Main）：raw PRO X（MI_00）→ `unit-prox`；raw M750 → `unit-m750`，两者都命中。
- 真机确认（用户实测通过）：`ActiveKey=02-02-5C-94`、`RawLast=…MI_00… => 02-02-5C-94`、`Devices=PRO X 2 DEX 96% 正在充电 有线 [活动]`、胶囊显示 96%；`RawSeen=4730`。晃动游戏鼠标时读数跟随它，晃动办公鼠标时跟随另一只。
- status.txt 现保留 `RawSeen` / `RawLast` / `RawReg` / `Tokens` 四个诊断字段。

## 2026-11-17 双鼠标"跟随正在使用"排查（未解决）

- 现象：两只鼠标同时连接（PRO X 2 DEX 有线充电中 + M750 Bolt），用户在用游戏鼠标，胶囊却显示办公鼠标。
- 关键证据：`status.txt` 里 `ActiveKey=(none)` —— 原始输入的活跃设备标记**从未成功设置过**，不是这轮改坏的。
- 加了三个诊断计数：`DispatcherMsgs`（消息窗口收到的消息数）、`DispatcherRaw`（其中 WM_INPUT 数）、`RawSeen`（HandleRawInput 调用数）。实测 `DispatcherMsgs=43`、`DispatcherRaw=0`、`RawSeen=0` —— 窗口活着、`RegisterRawInputDevices` 返回成功，但**一条 WM_INPUT 都没有**。
- 已排除：隐藏窗口（原先）、屏外 1×1 实窗口、屏内 1×1 实窗口、以及设置窗当前台时；四种情况全部 0。判断为该系统上 `RIDEV_INPUTSINK` 的 WM_INPUT 不投递到这个进程（与本项目代码路径无关）。
- 结论：靠 raw input 自动判断"正在用哪只"这条路暂时走不通。可选替代：① 某只鼠标插拔/充电状态变化时把它切为当前（半自动）；② 设置窗里手动指定"优先显示哪只"（兜底）。
- 诊断字段 `DispatcherMsgs`/`DispatcherRaw`/`RawSeen`/`RawLast` 已留在 status.txt 里，方便以后复测。

## 2026-11-17 悬停卡大数字对比度（定案：不改）

- 复核：Sapphire `#209FB5` 压在卡片白 `#FFFFFF` 上，按 WCAG sRGB 公式算 ≈ 3.1:1（大字号门槛 3:1），达标；体验设计师早前给的 2.9 可能计入了抗锯齿边缘或非纯白底。
- 用户确认保持现状：大数字继续用身份色（青=办公 / 紫=游戏），保留"颜色即身份"的识别线索。

## 2026-11-17 边框流光尝试（未落地）

- 需求：充电时外框有一道光沿边框转一圈。
- 方案一（旋转渐变）：`LinearGradientBrush` + `RelativeTransform` 旋转，动画 `RotateTransform.Angle`。光带不出现；把旋转中心从像素 (26,14) 改成相对 (0.5,0.5) 后仍不动。
- 方案二（虚线偏移）：`Path` + `EllipseGeometry` 画满一圈，`StrokeDashArray` 留一段亮弧，动画 `StrokeDashOffset 0→-131`（并置 `EnableDependentAnimation(true)`）。同样不动。
- 判据：连拍 8 帧（300 ms 间隔）对比边框左/上/右/下四点亮度——四点完全同步起伏（172→190→184→167→151→128→152→169），即只有呼吸环在呼吸；流光若在走应出现相位差，实测左右差始终 ≈0。
- 结论：任务栏 XAML 宿主只放行合成属性动画（`UIElement.Opacity` 能动），对 Brush/几何类 dependent animation 直接忽略。这是宿主限制，不是写法问题。
- 现状：流光代码已移除，呼吸保留（`charging` 1..3 触发）；未充电时该区域青色像素实测 0。
- 若继续：唯一有希望的方向是把光段做成独立 UIElement，用 `CompositeTransform`（Rotation + ScaleY≈0.52）拼出椭圆轨道，全部走合成属性；需再一轮实现与验证，且不保证宿主放行。

## 2026-11-17 菜单收窄与首帧闪烁修复

- 宽度：卡片 176 → 144 DIP（实测白色区间 215 px @150%，即 143 DIP），内容仍是 32 行高、16 图标、12 号字，右侧留白不再空旷。
- 首帧闪烁三处原因，都改了：① 原来先 `SWP_SHOWWINDOW` 显示、再 `SetWindowRgn` 裁圆角，中间会露出一帧方形白框——改为先定位、设圆角，最后 `ShowWindow(SW_SHOWNOACTIVATE)`；② `WM_ERASEBKGND` 返回 1 且 `WM_PAINT` 走内存 DC 双缓冲，消除"先擦白、再画字"的中间态；③ 绘制改到兼容位图再 `BitBlt`。
- 同时修掉一个自己引入的 bug：`SetWindowPos` 里带了 `SWP_NOZORDER`，它会吞掉 `HWND_TOPMOST`，窗口因此不置顶、会被前台窗口盖住——去掉该标志。
- 部署教训：命令链里 `Stop-Process` 在目标不存在时返回非 0，会中断后面的 `&& cp`，导致"部署看起来成功、exe 其实没换"。此后 cp 与 exe 哈希必须单独校验。
- 验证：白色区间 1929..2143（215 px）；鼠标扫过第二行 (255,255,255)→(242,243,244)；点「设置」设置窗实际打开。

## 2026-11-17 自绘菜单最终方案（普通窗口 + 圆角 region）

- 三次失败的原因（记下来，别再重走）：
  1. GDI+ 画到 HDC 不写 alpha 通道，`UpdateLayeredWindow` 收到全 0 alpha → 窗口"显示成功"但整张卡片透明。
  2. **Explorer 里 native DLL 会累积多个实例**：不同哈希名的 DLL 各自驻留、旧 worker 不随 reader 退出而停止，实测并存 4 个、各有一个菜单窗口。新注入的代码根本没有接管任务栏——这是这几天"改了没效果"的主因，不是改动本身无效。
  3. 改为普通窗口（去掉 `WS_EX_LAYERED`）+ `CreateRoundRectRgn` 裁剪圆角 + `WM_PAINT` 直绘，像素一次到位。
- 运维结论：**每次改 native 组件，必须重启一次资源管理器（explorer.exe）**，否则旧实例继续跑在新代码之前。部署流程要带这一步。
- 验证：右键 → 日志 `menu-owned-shown`、卡片采样 (255,255,255)；鼠标扫过第二行 → (255,255,255)→(242,243,244)；点「设置」→ 设置窗实际打开。
- 已知取舍：无软阴影（region 裁剪做不了）；Esc 不能关（无焦点窗口），靠 80ms 定时器 + `GetAsyncKeyState` 检测外部点击关闭。
- 改动：`native/TaskbarView.h`（OwnedMenu 模块）；`build-standalone-native.ps1` 增 `-lgdiplus -lgdi32`。

## 2026-11-17 右键菜单改为自绘窗口

- 背景：系统 MenuFlyout 改不动（presenter 只要设一个 setter 就完全不弹），XAML Flyout 在任务栏上方收不到指针事件。用户在「独立窗口」与「删掉菜单」之间选了前者。
- 实现：native 新增 `OwnedMenu` 模块。独立线程建 `WS_POPUP|WS_EX_LAYERED|WS_EX_TOPMOST|WS_EX_NOACTIVATE` 窗口，GDI+ 画 32bpp DIB（外 12 圆角、1px Border α115、6 层软阴影、32 DIP 行高、16 DIP MDL2 图标、Microsoft YaHei UI 12 号、分组用 4 DIP 留白），`UpdateLayeredWindow` 上屏，绘制后手工预乘 alpha；行 hover 立即重绘；`WM_LBUTTONUP` 判定行号后 `Launch` 对应参数。关闭用 80ms 定时器 + `GetAsyncKeyState` 检测外部点击——不用 `SetCapture`，因为 no-activate 窗口握不住指针，且第一次点击不该穿到下层。
- 定位：XAML 侧右键时用 `host.TransformToVisual(XamlRoot.Content())` + 任务栏窗口 rect + `GetDpiForWindow` 算出胶囊顶边中点（实测 dpi=144、anchor 2036,1528），菜单底边对齐、水平居中。
- 验证：窗口 rect 实测 `1886,1348 300x198`（144 DPI 换算正确）；卡片内五个采样点实测 (255,255,255)，说明确实画到屏幕上；日志 `menu-owned-shown` / `menu-paint dst=1886,1348 size=300,198 dpi=144`。
- 未验证：hover 高亮与点击动作的注入复验不稳定（多次注入测试中胶囊有时处于隐藏态，右键落空），需要用户实点确认。
- 构建依赖：`build-standalone-native.ps1` 追加 `-lgdiplus -lgdi32`。

## 2026-11-17 充电呼吸描边

- 需求：鼠标充电时给胶囊一点动效，克制、不干扰读数。方案由用户在三个选项里选定「描边呼吸」。
- 实现：pill 外包一层 52×28 Grid，底下叠一个 52×28、圆角 10、1px 的环；只在 `charging` 为 1..3（充电中）时出现，`Opacity` 在 0.30↔0.95 之间 1.2s 单程 + AutoReverse（2.4s 一个呼吸周期）、Forever 循环；颜色取身份色（office=Sapphire / gaming=Mauve），与 hover 玻璃同源。环 `IsHitTestVisible(false)`，不抢 hover、右键和 ToolTip。
- 验证（动画真的在 Explorer 的 XAML 里跑）：临时把门控改成常开，在真实任务栏连拍 8 帧（320ms 间隔），描边蓝色余量 78→105→121→94→68→44→59→84，呈约 2.4s 周期；恢复门控后未充电状态该区域蓝色像素为 0、环 `Visibility=Collapsed`。
- 真机确认（用户实测）：给游戏鼠标插上线、胶囊显示 100% 时，外沿那圈呼吸描边可见。此前"测试宿主注入 charging 进不了 snapshot"的缺口由这次真实场景补齐。
- 改动：`native/TaskbarView.h`（View 增 `glowRing`/`glowStory`/`glowOn`，pill 外层 Grid，Update 门控，Remove 停止动画）。

## 2026-11-16 右键菜单改为应用卡片（unslop）

- 现象：右键胶囊弹出的是系统 MenuFlyout 默认外观——纯白不透明卡、一条贯穿分隔线、20 DIP 图标、字号与行高都不在应用的卡片体系里；和任务栏自己的 #F3F3F3 菜单并排时读作网页弹层。
- 方向（判定为轻度 slop，走 polish）：角色 = 安静、克制、精确；世界 = Windows 11 任务栏系统表面 + Catppuccin 纸白与发丝线；签名 = 1px 发丝线 + 外 12/内 8 嵌套圆角，分组用留白不用横线。
- 实现：保留 MenuFlyout（系统输入路径），用 `MenuFlyoutPresenterStyle` 把表面换成 `CatSurface` 底 + `CatBorder α115` 1px 描边；三项统一 MinHeight 32、Padding 8/12、字号 12、Microsoft YaHei UI 字体、FontIcon 16；去掉 `MenuFlyoutSeparator`，退出项用 `Margin 4` 分组；`Update` 里按明暗主题刷新 brush（此前菜单完全不跟主题）。
- 踩到的坑：presenter 上加 `CornerRadius`/`Padding`/`MinWidth` setter 后菜单**完全不弹**（无异常、无日志），只保留 Background/BorderBrush/BorderThickness 才恢复；圆角沿用系统 presenter 默认。
- 未采用的路（实测不可行）：完全自绘 Flyout。任务栏的 XamlRoot 只有 48 DIP 高，`ShowAt` 到栏外的卡片能画出来但收不到指针事件——右键、左键、悬停全部无响应（native-worker 日志确认 `ShowAt` 成功、`RightTapped`/`ContextRequested` 均触发）；要做彻底自绘只能改用 Win32 分层窗口，成本与输入路由风险另计。
- 未验证：菜单项点击。桌面鼠标在验证时进入 HID 超时休眠（`--diagnose` 返回 `C54D: HID response timeout`），无法用注入输入复验；交互路径与改造前一致，仍走 MenuFlyout 的 Click。

## 2026-11-16 任务栏最左侧（position 3）布局修订

- 现象：位置改成「任务栏最左侧」后，任务栏左端出现一块纯黑矩形（约 325 DIP 宽），本机 TrafficMonitor 的透明面板被衬成黑底，「53 %」深灰读数几乎不可读；读数与监控数据只隔 8 DIP，读起来像那块面板里的第六项。
- 根因：position 3 往任务栏 `RootGrid` 插入一个 `ExternalLeftWidth()+56` 像素宽的列，RootGrid 里铺满的背景层被 reindex 到列 1，新列没有背景 → 显示 XAML island 黑底；TrafficMonitor 是透明叠加，随之一起变黑。
- 修复：不再插列。host 放进一个 `Canvas` overlay（Canvas 不占布局槽），`Canvas::SetLeft = ExternalLeftWidth()+kExternalGap`（14 DIP）、host 56×48；每 500ms 仅当左端外部窗口宽度变化时更新偏移。`ExternalLeftWidth` 去掉原先隐含的 `+8`，间距统一由 `kExternalGap` 控制。
- 中途试过「host 作为跨列的 Grid 子元素」：暗块同样消失，但 ToolTipService 拿不到 56×48 的锚点，悬停卡不再出现（dwell 0/24）；改 Canvas 后卡片恢复（全屏截图可见 PRO X 2 DEX / 53% / 未充电 · 2.4G 无线）。
- 验证：真实任务栏剖面 x=0..600 在 y=8/64 全为浅色（无暗块），TrafficMonitor 数据直接显示在浅灰任务栏上；UIA 边界 `L=413 T=1528 W=84 H=72`（56×48 DIP）；位置 0（未改动路径）dwell 16/24 帧有卡片。
- 未验证：双鼠标伴随行、暗色任务栏、其它 DPI 档位。
- 改动文件：`native/TaskbarView.h`（View 增 `overlay`/`leftPad`、`kExternalGap`、Insert/Remove/Update 的 position 3 分支）；EXE `968DE280…`、内嵌 DLL `4EA52279…`，与 758d2f3 的源码基线叠加。

## 2026-11-16 崩溃回归修复（Raw Input 分配）

- 现象：任务栏百分比与托盘图标在运行数分钟后整体消失，进程已不在，不会自动重启。
- 证据：Application/1000 共 20 条 MouseBattery 崩溃，异常码 `0xC0000374`、故障偏移 `ntdll+0x112fc5`（11-13 起 18 条 + 11-16 16:59:38 / 17:00:20 两条，版本均为 4.5.1.0）。
- 根因：`RIDI_DEVICENAME` 的 `pcbSize` 是 UTF-16 字符数，`src/Program.cs` 却按字节 `AllocHGlobal((int)size+16)` 分配；真实鼠标上报时越界写 63–79 字节，踩坏相邻堆块。9993e95 已修，033c229（11-14 16:30 任务栏全链修复）把它连同 `rawInputError` 一起回滚。
- 修复：恢复 `AllocHGlobal(checked(((int)size+16)*sizeof(char)))`；恢复 `rawInputError` 并写入 `data/status.txt` 的 `RawInputError=`；设备名查询失败不再永久缓存 null，下次 WM_INPUT 重试。
- 探针：`tools/Test-RawInputNameBuffer.ps1` 从生产源码提取到的表达式即 `checked(((int)size+16)*sizeof(char))`，4 台真实鼠标设备 PASS 4/4、`overwrittenBytesBeyondAllocation=0`；旧表达式对照 FAIL 4/4、越界 63–79 字节。
- 门禁：`test.ps1` 末尾新增 Raw Input canary stage，同类回滚会当场失败（此前 `test.ps1` 不含该探针，11-14 的回滚静默通过）。
- 高 DPI 视觉（150%，客户区 560×502 DIP）：头部电池标记原按设备像素绘制（实测 24×21 px），改画在 26 DIP 设计空间后实测 37×31 px（含 nub 宽 25 DIP、高 20 DIP），与标题间距回到规格 12 DIP；「登录后自启」开关原轨道实测 40×20 px，加 `k=Height/26f` 设计变换后实测 61×30 px = 40×20 DIP。
- 单鼠标卡片：`managerCompanion` 收起时卡 A 底部空 48 DIP，现按当前 tooltip 是否有第二行决定 `aPad`（有伴随设备 0、单设备 14），内容与伴随行同步下移，上下留白 34/34 DIP。
- 部署：`app\MouseBattery.exe` 由 `--exit` 优雅退出后复制、SHA256 校验 `B1705B083D7AEA847BC8A07AEDFCCF3DBADA2A0CF1FF2B43DD939271BF611158`、以 `--background` 启动（PID 41448，17:24:57）；旧版备份在 `patch-20261116\MouseBattery-app-before-20261116.exe` 与 `standalone\candidate\MouseBattery-prev-991728D5.exe`。桌面/开始菜单图标缓存已用 `ie4uinit.exe -show` 刷新。
- 观察结果（21:56 补记）：17:25 首次部署修复版后至今，Application/1000 无新增 MouseBattery 崩溃（16:00 之后仅有 16:59:38 / 17:00:20 两条旧版记录）；其中 18:15 版（含同一修复）连续运行 3 小时 25 分，覆盖了旧版「3–5 分钟必崩」的窗口。仍未验证暗色主题真机设置窗、隔夜/睡眠唤醒。崩溃因果是「同一故障偏移 + 版本窗口对齐 + canary 越界 + 仓库既有 RCA」四重证据，不是现场可控复现。

## 2026-11-16 UI 走查修复（unslop）

- 设置窗：大读数改 DIP 空间自绘（数字与 % 共基线，根治小 % 丢失/错位的 "o/"）；迷你任务栏示意图全 GDI+ 自绘（ScaleTransform 下 TextRenderer 不缩放导致的落点错位根治）；刻度改 10%/20% 正确位置并上下出挑；右轨统一 500 DIP 对齐（电量/连接/芯片自适应宽度贴右）；命令区收敛为单行「退出工具 + 完成」RoundedButton（r10、hover/pressed/disabled/focus 全状态），窗高 524→502；头部渐变紫瓷砖改扁平电池标记（与托盘图标同族）。
- 悬停卡：nameRow 改 Grid（14px 点列 + Star 名列），身份点 8×8 + 16×16 α36 光晕；statusLine 改 Grid Auto+Star 复活右轨；去掉构造期 Opacity 双重 fade（墨色单 α 在 Update 设置）；刻度 margin 改 Grid 相对 39.25/19.25（契约 59.25/39.25 重复计了 padding）；卡大数字改身份色、状态墨色矩阵（重连=WarnInk、充电故障=CritInk、旧读数=α210 WarnInk）；track 下加 α115 发丝线；胶囊 % 改 11.5 DIP、单 α。
- 图标：`scripts/build-icon.ps1` Draw() 改扁平电池标记（accent #1E66F5、70% 底锚电量楔），16–128 DIB + 256 PNG 结构不变；预览 `E:\Agent任务\进行中\MouseBattery\icon-preview2.png`。
- 深色示意图占位图标块原 Surface α180 与条底仅差 1 RGB 步而不可见，改 Text α26 表面步（Program.cs PositionPicker）。
- 回归：48 逻辑 + 18 IPC + 8 真机原生渲染全过；控件状态矩阵明暗双主题已查看；150% 真机设置窗（含真实 85% 数据）与真机悬停卡 dwell 已查看（卡 ~600ms 出现、20 帧像素稳定）。dwell 脚本 30000 像素阈值按深色壁纸调过，浅色壁纸下以 series 非零稳定判定。
- 测试 harness 漂移修复（仅测试代码）：PublisherTests/AppearanceProbe/SheetHost 补 `MarkSuccess()`（offset 8 现为发布端系统时钟 tick）、PublisherTests 的 `Apply` 改两参。生产语义未改。
- 存量失败不属本轮：RecoveryTests 5 失败（该 stage 只编译 Battery.cs+RecoveryTests.cs，两者本轮未改；9993e95 登记并行轮时即红，待整合决策）。本轮回归门禁不含该 stage。
- 未验证：暗色主题真机设置窗（系统为浅色，暗色由控件矩阵覆盖）、隔夜/睡眠唤醒、Explorer 外部重启后自动恢复。
- 遗留建议（未改）：companion 行双列+身份点（§2.2）、悬停胶囊数字改身份色（§4.2；现为 Text 以与探针断言一致）。
- 脚本编码：build-icon.ps1 补 UTF-16LE BOM、probe-card-dwell.ps1 补 UTF-8 BOM（PS 5.1 读中文路径）；无 BOM UTF-8 的构建链脚本一律用 pwsh 7 执行。verify-candidate-settings.ps1 增加 -WaitMs 参数（首poll前截图会拍到"尚未读取"）。
- 改动文件：src/Program.cs、src/Ui.cs、src/app.ico、native/TaskbarView.h、scripts/build-icon.ps1、src/PublisherTests.cs、src/AppearanceProbe.cs、tools/design-sheet/{SettingsSheet.cs,SheetHost.cs,probe-card-dwell.ps1,verify-candidate-settings.ps1}。512 字节 ABI、堆修复表达式、Battery.cs/Hid.cs/TaskbarPublisher.cs/NativeHost.* 未动。

## 恢复显示所需修复

1. 托管端仍校验旧 taskbar.dll SHA256 `CA1E…`，而本机已为 `A52F99F7BE8CC1EE360025D1C06C1480A489B1D309BEF230C05EB21A106CCF34`。更新为已验证的当前完整指纹，继续保留严格版本守卫。
2. 跨端对象名不一致：托管发布 v2，但原生读取 v4；托管健康读取 v3，但原生写 v4。将原生恢复为发布端的 `Local\MouseBatteryTaskbar.v2` 和 `Local\MouseBatteryTaskbar.NativeHealth.v3`，未改 512 字节快照 ABI。`tools/SnapshotDump.cs` 同步名称，避免诊断误报。
3. 旧 S5 将 `CTaskListWnd::GetHost`（0xF9C40）误认为所需的 `CTaskBand::GetTaskbarHost`。原 Windhawk 源码需求是后者，PDB 完整符号解析给出正确入口 **0x1237B0**，已修正。其余为 FrameHeight=0xB10A4、Decref=0x290B0、CTaskBand/ITaskListWndSite vtable=0x1CFA30。
4. 修正 3 个符号脚本的 SYMBOL_INFO ABI 使用：Name 在偏移 84，不是带尾部 padding 的 sizeof=88；SizeOfStruct 必须是结构尺寸，不是含字符串缓冲的总尺寸。vtable 查询还修复了 RVA 未加基址、读取未回填的 NameLen=0 两个问题。新解析结果保存在 `taskbar-symbols-corrected.txt`、`profile-symbols.txt`、`vtable-check-corrected.txt`。

## 必须保留的失败记录

最初只对齐版本和通道、沿用旧 S5 getter 的候选，在 18:29:40 触发 Explorer 的 **0xC0000005，Taskbar.dll+0xF9C63**，是错误 GetHost 内部。Explorer 随后自动恢复到 PID 21068（18:29:53 启动）。本轮没有主动强杀或重启 Explorer，但不能写“Explorer 从未重启”。后台当即恢复已修复的托盘版，停止部署错误候选。

随后按完整 PDB 符号和函数体证据修正 getter，8 项实际原生渲染检查全部通过，再部署正式版。错误事件和候选分别保留在 `probe-errors.json`、`failed-candidate`，不能删除失败痕迹或继续引用旧“G1 4/4”的通过声明。

## 恢复任务栏时的验证（历史）

- `native-build-fixed-getter.txt` / `build-fixed-getter.txt`：Clang C++23 与 Framework C# 构建成功，显式内嵌本次 DLL。
- `appearance-probe-fixed.txt`：8/8 真实 XAML 渲染检查通过（输入为明确的模拟 0/9/10/20/21/86/100/100旧值）；各自电量、颜色、刻痕、56×48 占位正确；结束 DetachResult=0。不是只检查 EXE 侧 initialized。
- `real-status.txt`：正式版真实 85%，原生实际布局 visible，x=1336、width=56、height=48 DIP。
- `snapshot-final.txt`：共享快照 state=1、percent=85、readerPID=48676、pos=0、startup=1，与实际原生布局一致。
- `modules-final.txt`：本项目正式 DLL 确实在 Explorer 中加载；探针 DLL 因现有引用策略也保持映像驻留，但探针 worker 已正常停止、布局已移除。未为卸载该映像重启 Explorer。
- `deployment.json`：优雅退出→等待文件可独占打开→复制→校验→启动，无强杀覆盖。
- `post-deploy-errors.json`：修正后正式部署窗口内无新的 MouseBattery/Explorer Application/1000 或 1026 错误；此前失败单独保留。
- 恢复任务栏当时复用48逻辑+15 IPC及4设备canary，Program.cs为A7CD…；本轮Program.cs已变化并重新验证，当前以以下深查修复证据为准。

## 范围与剩余风险

- 堆损坏根因、红绿实验及 3 轮设置验收见 [RCA](../proposals/heap-corruption-rca.md) 和 [上一交接](2026-11-05-heap-fix-delivery.md)。修复表达式保持 `AllocHGlobal(checked(((int)size+16)*sizeof(char)))`，不得回滚。
- 仅适配当前 taskbar.dll 完整指纹，系统再次更新需按准确符号和原生检查重新适配。
- 实际任务栏截图、真实隔夜/睡眠唤醒、Explorer 外部重启后的自动恢复、完整双模式偏好切换未在本轮验收；不可扩大为全链路稳定性关闭。
- 不恢复/重写整个 5492525/fa76eb6，未改原生胶囊、系统主题或 NotifyIconSettings，未启动 Windhawk、未提交或 push。

## 深查修复与当前验证

- 原始审查 [报告](../proposals/deep-review-20261105.md)作为历史保留；本轮修复7项发现，详见 [交付与逐项边界](2026-11-05-deep-fixes-delivery.md)。
- 最终56逻辑+18 IPC+9恢复检查通过；原实现恢复回归5项失败→修复后0失败。当前源码提取的Raw Input名称分配表达式，5个真实节点canary全部无越界。
- 本机C54D/C548真实接口路径均可匹配唯一逻辑鼠标；正式运行已产生活动鼠标标识。相同PID多只设备不猜测归属，parent/container精确关联仍未实现。
- 显式NativeDll构建成功，实际嵌入05B2…；缺参构建会拒绝。正式EXE复制前等待优雅退出和独占打开，无强杀覆盖，旧版70AE…保存在本轮before目录。
- 深查交付时Program.cs为5187…；电量条修复后当前SHA256为`0EE2C67923ABD345B4EBDB53D76D21B7E09348CE0AAF09C2296002D95FF62BB8`，Raw Input方法未改，UTF-16字节修复未回退；Battery.cs与TaskbarPublisher.cs未变。
- 深查交付当时真实快照state1、percent80、owner11476、age5688ms且无未来时间戳；11-06 00:00:50前该次部署后匹配崩溃事件为0。当前UI版进程以顶部PID为准。长时/真实睡眠唤醒尚未验收。
- 首个候选设置三轮开关通过；最终版UI源码未变，复用该证据并追加一轮冒烟，通过后关闭窗口且后台保持。详见`ui-validation.md`、`ui-validation-final.md`；截图仅CUA内联，任务栏/悬停卡视觉未验收。线程等待、模块引用所有权、日志频率等建议仍属后续事项，不与本次7项混为已完成。

## 当前设置页优化

- 仅Program.cs/Ui.cs：现为低饱和雾蓝灰强调与浅灰蓝按钮；数字与百分号合并绘制，去掉重复型号徽标，四个文字位置选项，分段电量刻度，辅助文字与底部留白保持。高度不足可滚动；不提供新的双模式偏好。
- 56逻辑+18 IPC+9恢复回归通过；明暗×80/100/未连接6种离屏模拟渲染已查看关键状态。独立控件12个缩放点击目标与左右键检查通过，不等同实体系统DPI切换验收。
- 首次新版真机CUA确认80%紧邻、蓝色统一、选项与底部按钮完整；发现读数AX名称缺数值后已补成实时80%/暂无电量并重新构建、优雅部署。最终AX与截图均为80%，关闭设置后PID47384存活，详见`ui-validation-final.md`。验收结束后又为用户打开新版设置页，当前窗口有意保留供查看，记录`final-user-view.json`。
- 两次UI部署均有优雅退出与文件独占打开记录，Explorer保持PID12264。00:42:29状态真实80%，原生visible；没有变更系统主题、任务栏位置或启动偏好。
- 后续软色调部署于00:48:26，实际CUA确认AX/视觉80%、雾蓝灰条与开关、浅底深字按钮和完整底部；关闭后47444存活。验收后重新打开软色调设置页供用户查看，详见当前证据目录`final-user-view.json`。布局轮与配色轮均未改变持久偏好。

## 电量条闪烁修复

- 旧普通Panel未双缓冲，250ms无条件Invalidate。独立实际WinForms更新探针稳定80%时6tick有6次WM_PAINT；修复后0次，值变更/断开/恢复仍正常绘制。只有level改变才显式Invalidate，条控件启用双缓冲。
- 明暗×80/100/未连接6种静态预览前后PNG逐组完全相同，配色/布局不变。实际屏幕连续无闪烁不能由静态截图预先认定；真实窗口检查见当前重绘目录`ui-validation.md`。
- 部署前已没有旧驻留进程，00:55:54旧生命周期记录DetachResult=0；原因未确定。发出退出信号并通过文件独占打开后复制/启动，未强杀。00:48:26至00:58:59无相关崩溃事件，Explorer未重启。
- 实机两次间隔截图均80%、软色条与底部完整；关闭后47640存活。检查后再次为用户打开设置页供观察，见`final-user-view.json`。静态截图未扩大为连续无闪烁验收。

## Bolt 接收器「未检测到受支持的鼠标」定格修复（2026-11-27）

- 用户报「又无法识别鼠标」，而 `--diagnose` 新进程同刻能读到 85%：故障在常驻进程状态，不在设备。根因是 `BoltIndices` 把「扫不到配对索引」永久缓存，开机首扫撞上休眠/接收器被占即定格；次因是发现半途失败后 `e.Unit` 已写入，后续轮询跳过发现去查 feature 0。
- 修复后 `test.ps1` 由红转绿（原 9 项恢复检查 5 项失败），详见 [本轮交接](2026-11-27-bolt-negative-cache.md)。部署 EXE SHA256 `9438…`，旧版 `414EBF86…` 已备份，新进程 43772 实测 85%。
- `src/Battery.cs` 未提交；真机「开机休眠→唤醒」端到端未复现，契约由脚本化 HID 边界检查覆盖。
