# 鼠标电量 · 任务栏电量显示

直接运行 `<部署目录>\app\MouseBattery.exe`。无需安装或运行 Windhawk、G HUB、.NET SDK，也不需要打开设置窗口。

应用在后台读取鼠标电量，并把百分比放进 Windows 11 的原生任务栏。默认位于系统托盘与时钟区域左侧，独立占位。配色跟随系统深浅主题（Catppuccin：浅色 Latte、深色 Mocha）。

**多鼠标自动跟随**：支持 PRO X 2 DEX（Lightspeed 接收器 / 有线）与 Signature M750 L（Bolt 接收器 / 蓝牙 BLE）。任务栏始终显示你**当前正在用的那只**（Raw Input 检测），悬停卡列出每只鼠标的电量；设备休眠时读数独立退避，互不拖累。

**静息态与原生时钟同构**：纯文字、无底色，悬停时玻璃底才出现。左键没有任何动作，右键打开菜单。≤20% 琥珀色、≤10% 红色。任务栏上唯一的动效是充电时胶囊外沿的呼吸描边。

- 再次运行 EXE 或右键电量打开设置：四个预设位置（迷你任务栏示意图，点击落点或用方向键切换）、登录自启、是否记录电量历史、清空历史、退出工具。
- 设置窗口跟随系统深浅主题实时切换；任务栏组件未适配时，窗口顶部显示降级说明条并隐藏位置选择。
- 关闭设置窗口后继续后台运行；退出工具时电量和占位一并移除。
- 任务栏最左侧的落点会避开已有的 TrafficMonitor。
- 查询失败时保留并变暗显示最近读数，15 分钟没有新读数才收起。
- **电量历史与趋势**：悬停胶囊弹出「现在」卡片，点「趋势速览」进入趋势视图（24 小时 / 7 天 / 30 天），可看曲线、一句话趋势、最近充电与续航估算；鼠标移到曲线上可查某一时刻的读数。历史只记录真实读数，存在 `data\history.tsv`，可关闭、可清空，保留 30 天。
- **守护进程**：同目录的 `hidmon.exe` 在工具被外部强杀（例如考试客户端回收外壳）后自动把它拉起来。它只守护已经运行过的工具，不会自行启动工具。关掉「登录后自动启动」后它仍会随登录启动，但只在工具被打开后才接管。

## 独立应用结构

交付入口是一个 EXE，内嵌本项目的原生组件；首次启动自动解压到应用目录的 `components\<SHA256>`，验证内容后加载。该目录是应用内部文件，请与 EXE 一起保留。状态日志位于应用目录 `data\status.txt`，事件日志 `data\events.log`，电量历史 `data\history.tsv`，最近正常退出记录 `data\native-lifecycle.txt`。

后台 EXE 使用 Windows HID / HID++ 直接读取电量。自己的原生 DLL 在 Explorer 中操作任务栏 XAML；HID I/O 留在 EXE。组件监视 EXE 进程，即使 EXE 被强制结束，也会移除界面并卸载自身。

没有捆绑或调用 Windhawk。编译阶段复用了 Clang 工具链，运行阶段不使用该目录。源码参考的许可仍保留在 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

## 当前兼容范围

已在本机 Windows 11 build 26300、主任务栏、150% 缩放验证。由于使用了系统任务栏内部接口，程序启动前会核对 `System32\taskbar.dll`：已知版本直接使用已验证的地址；未知版本自动按特征定位并做运行时链路校验；两者都不通过时自动降级为托盘图标，继续读取真实电量、自动提升图标到任务栏可见角并发气球提示。任务栏模式使用的是系统内部接口，Windows 更新后行为可能变化。尚未验收多显示器、跨屏 DPI、全屏应用下的悬停卡。

登录自启项在 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下：`MouseBatteryTray`（工具本身）和 `HidMonitor`（守护进程）。位置保存在 `HKCU\Software\MouseBatteryTray\TaskbarPosition`。移动应用前先关闭自启，移动后再开启。

## 开发与验证

```powershell
pwsh .\build-standalone-native.ps1                   # 原生组件
pwsh .\build.ps1 -NativeDll <上一步输出的 DLL>        # 主程序（内嵌原生组件）
pwsh .\test.ps1                                      # 逻辑 / IPC / 恢复 / 看门狗 四段回归 + Raw Input canary
pwsh .\build-probe.ps1 -NativeDll <DLL>              # AppearanceProbe：真实原生渲染验证（运行前需退出正式版）
pwsh .\build-card-probe.ps1 -NativeDll <DLL>         # CardProbe：悬停卡冒烟用的合成数据源
pwsh .\build-watchdog.ps1                            # 守护进程 hidmon.exe
pwsh .\deploy.ps1 -Candidate <exe> [-WhatIf]         # 部署；-WhatIf 只预览
```

使用本机 .NET Framework 自带的 C# 编译器（只支持 C# 5 语法）和 Clang / C++ WinRT 工具链，无 NuGet。脚本建议用 pwsh 7 运行：无 BOM 的脚本里含中文路径，Windows PowerShell 5.1 会读错。

源码分工：`src/NativeHost.cs` 负责内嵌组件、版本校验和启动；`native/NativeHost.cpp` 负责独立加载及生命周期；`native/TaskbarView.h` 负责任务栏原生布局；`native/OwnedCard.h` 是悬停卡；`src/Battery.cs` 与 `src/Hid.cs` 负责设备读取与显示状态；`src/BatteryHistory.cs` 负责电量历史；`src/Watchdog.cs` 是守护进程。

`test.ps1` 的四段回归各是一个独立的小程序（`src/Tests.cs`、`PublisherTests.cs`、`RecoveryTests.cs`、`WatchdogTests.cs`），具体项数以脚本输出为准。部署后由 `tools\Prune-App.ps1` 的保留策略控制备份和旧组件目录的数量。

精确交付指纹、已知缺口和未验证项见 [现态页](docs/handoff/current.md)，按日期的详细记录见 [交接日志](docs/handoff/journal.md)。旧 Windhawk 方案仅作为历史源码和恢复资产保留。

## 协议与来源

HID++ 协议参考 [Logitech specification](https://lekensteyn.nl/files/logitech/logitech_hidpp_2.0_specification_draft_2012-06-04.pdf) 与 [Solaar](https://github.com/pwr-Solaar/Solaar/blob/master/lib/logitech_receiver/hidpp20.py)。任务栏 XamlRoot 发现及布局方式参考 [taskbar-folder-menus](https://github.com/ramensoftware/windhawk-mods/blob/main/mods/taskbar-folder-menus.wh.cpp)，许可见上述 notices。
