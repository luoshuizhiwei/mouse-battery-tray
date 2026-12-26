param(
    [string]$StatusPath = 'E:\Agent任务\进行中\MouseBattery\evidence\card-probe\status.txt',
    [string]$EvidenceDir = 'E:\Agent任务\进行中\MouseBattery\evidence\card-smoke-20261222'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class W {
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
}
"@
[void][W]::SetProcessDPIAware()
New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null
$log = New-Object System.Collections.ArrayList
function Say([string]$msg) { $line = ('[{0:HH:mm:ss.fff}] {1}' -f (Get-Date), $msg); Write-Host $line; [void]$log.Add($line) }
function Read-Status { $s=''; try { $s = Get-Content -LiteralPath $StatusPath -Raw -Encoding UTF8 } catch {}; return $s }
function Wait-Card([string]$pattern, [int]$timeoutMs = 4000) {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    do { $s = Read-Status; if ($s -match ('card=visible[^\r\n]*' + $pattern)) { return $s }; Start-Sleep -Milliseconds 120 } while ($sw.ElapsedMilliseconds -lt $timeoutMs)
    return (Read-Status)
}
function CardAll([string]$st) { $m = [regex]::Match($st, 'card=(.*?)(\r?\n|$)'); if ($m.Success) { return $m.Groups[1].Value } else { return '' } }
function CardPaints([string]$st) { $m = [regex]::Match($st, 'paints=(\d+) shows=(\d+)'); if ($m.Success) { return $m.Groups[1].Value } else { return '?' } }
function Shot([string]$name) {
    $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
    $g.Dispose()
    $bmp.Save((Join-Path $EvidenceDir ($name + '.png')), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Say "shot $name"
}
function Click ([int]$x, [int]$y) {
    [void][W]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120
    [void][W]::SetCursorPos($x + 1, $y); Start-Sleep -Milliseconds 120
    [W]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 60
    [W]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
}

$tb = [W]::FindWindow('Shell_TrayWnd', $null)
if ($tb -eq [IntPtr]::Zero) { throw 'taskbar window not found' }
$tbr = New-Object W+RECT
[void][W]::GetWindowRect($tb, [ref]$tbr)
$scale = [W]::GetDpiForWindow($tb) / 96.0
Say "taskbar rect=$($tbr.left),$($tbr.top),$($tbr.right),$($tbr.bottom) dpiScale=$scale"
$st = Read-Status
$m = [regex]::Match($st, 'percent=(\d+) x=([0-9.]+) y=([0-9.]+) ')
if (-not $m.Success) { throw 'cannot find pill layout in status' }
$pillDipX = [double]$m.Groups[2].Value; $pillDipY = [double]$m.Groups[3].Value
$pillX = [int]($tbr.left + ($pillDipX + 28) * $scale)
$pillY = [int]($tbr.top + ($pillDipY + 24) * $scale)
Say "pill center screen=$pillX,$pillY"

$card = [W]::FindWindow('MouseBatteryOwnedCard', $null)
Say "card hwnd=$card initially visible=$([W]::IsWindowVisible($card))"
function CardRect { $r = New-Object W+RECT; [void][W]::GetWindowRect($card, [ref]$r); return $r }
function DipX([int]$rLeft, [double]$dip) { return [int]($rLeft + $dip * $scale) }
function DipY([int]$rTop, [double]$dip) { return [int]($rTop + $dip * $scale) }

# 1) hover the pill: the card must open on the original "now" card (no tabs)
[void][W]::SetCursorPos($pillX, $pillY); Start-Sleep -Milliseconds 140
[void][W]::SetCursorPos($pillX + 1, $pillY); Start-Sleep -Milliseconds 900
$st = Wait-Card 'view=now' 4000
Say "after hover: visible=$([W]::IsWindowVisible($card)) card=$(CardAll $st)"
Start-Sleep -Milliseconds 250
Shot '01-hover-now'

# 2) click the trend preview block (DIP x=120, y=165 from the card's top-left)
$cr = CardRect
Click (DipX $cr.left 120) (DipY $cr.top 165)
Start-Sleep -Milliseconds 500
$st = Wait-Card 'trend=' 4500
Say "after open trend: rect=$($cr.left),$($cr.top),$($cr.right),$($cr.bottom) card=$(CardAll $st)"
Start-Sleep -Milliseconds 200
Shot '02-trend-7d'

# 3) repaint gate: pointer stays still for 3.5 s while the card is idle
$p1 = CardPaints $st
Start-Sleep -Milliseconds 3500
$st2 = Read-Status
$p2 = CardPaints $st2
Say "gate (idle 3.5s): paints $p1 -> $p2 card=$(CardAll $st2)"
Shot '03-trend-idle'

# 4) hover over the chart -> caption; capture
$cr = CardRect
[void][W]::SetCursorPos((DipX $cr.left 200), (DipY $cr.top 150)); Start-Sleep -Milliseconds 450
Say "after chart hover: card=$(CardAll (Read-Status))"
Shot '04-chart-hover'

# 5) click the '24 小时' range pill (top bar: x=110 DIP, y=25 DIP)
$cr = CardRect
Click (DipX $cr.left 110) (DipY $cr.top 25)
Start-Sleep -Milliseconds 500
$st = Wait-Card 'trend=1' 4500
Say "after range 24h: card=$(CardAll $st)"
Shot '05-trend-24h'

# 6) click the '30 天' range pill (x=202 DIP, y=25 DIP)
$cr = CardRect
Click (DipX $cr.left 202) (DipY $cr.top 25)
Start-Sleep -Milliseconds 500
$st = Wait-Card 'trend=3' 4500
Say "after range 30d: card=$(CardAll $st)"
Shot '06-trend-30d'

# 7) click '‹ 返回' (x=34 DIP, y=24 DIP) -> back to the now card
$cr = CardRect
Click (DipX $cr.left 34) (DipY $cr.top 24)
Start-Sleep -Milliseconds 500
$st = Wait-Card 'view=now' 4500
Say "after back: card=$(CardAll $st)"
Shot '08-back-now'

# 8) reopen trend: the last range (30 天) should be remembered
$cr = CardRect
Click (DipX $cr.left 120) (DipY $cr.top 165)
Start-Sleep -Milliseconds 500
$st = Wait-Card 'trend=3' 4500
Say "after reopen trend: card=$(CardAll $st)"

# 9) leave the card -> must hide
[void][W]::SetCursorPos(120, 320); Start-Sleep -Milliseconds 900
$vis = [W]::IsWindowVisible($card)
$st = Read-Status
Say "after leave: visible=$vis card=$(CardAll $st)"
Shot '07-after-leave'
[System.IO.File]::WriteAllLines((Join-Path $EvidenceDir 'smoke-log.txt'), $log, [System.Text.Encoding]::UTF8)
