<#
  交付目录的备份保留策略。deploy.ps1 部署成功后会自动调用；也可以单独运行。
    MouseBattery-prev-*.exe ：保留最近 KeepPrev 个，外加每个版本号的最后一个
    components\<hash>\      ：保留当前 EXE 与上述备份各自内嵌的组件；其余可由 EXE 随时重建
  默认只预览，逐条打印将删除的精确路径；加 -Apply 才删除，且逐个路径删除，不用通配符。
  用法：
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\Prune-App.ps1 [-AppDirectory <dir>] [-KeepPrev 3] [-Apply]
  退出码：0 完成（含预览）；1 目录或文件无法评估，尚未删除任何东西；2 部分路径删不掉（被占用），其余已删。
#>
param(
    [string]$AppDirectory='E:\Agent任务\进行中\MouseBattery\app',
    [ValidateRange(1,20)][int]$KeepPrev=3,
    [switch]$Apply
)
$ErrorActionPreference='Stop'

function Get-EmbeddedNative([string]$exe) {
    # Same lookup as deploy.ps1: load from bytes so the file is never left mapped.
    try {
        $asm=[System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes($exe))
        $stream=$asm.GetManifestResourceStream('MouseBattery.Native.dll')
        if(-not $stream) { return $null }
        $sha=[System.Security.Cryptography.SHA256]::Create()
        try { return (($sha.ComputeHash($stream) | ForEach-Object { $_.ToString('X2') }) -join '') } finally { $stream.Dispose() }
    } catch { return $null }
}
function Get-Version([string]$exe) {
    try { return [System.Reflection.AssemblyName]::GetAssemblyName($exe).Version.ToString() } catch { return $null }
}
function Get-Bytes([string[]]$paths) {
    $sum=0
    foreach($p in $paths) {
        if(Test-Path -LiteralPath $p -PathType Container) { $sum+=(Get-ChildItem -LiteralPath $p -Recurse -File | Measure-Object Length -Sum).Sum }
        else { $sum+=(Get-Item -LiteralPath $p).Length }
    }
    return $sum
}
function Test-ReparsePoint($item) { return (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) }

if(-not (Test-Path -LiteralPath $AppDirectory -PathType Container)) { throw "目录不存在：$AppDirectory" }
$app=(Resolve-Path -LiteralPath $AppDirectory).Path.TrimEnd('\')
if(Test-ReparsePoint (Get-Item -LiteralPath $app)) { throw "目录本身是联接点或符号链接，拒绝处理：$app" }
$componentsRoot=Join-Path $app 'components'
$cmp=[System.StringComparer]::OrdinalIgnoreCase

# ---- what must stay ---------------------------------------------------------
$exe=Join-Path $app 'MouseBattery.exe'
$keepNative=[System.Collections.Generic.HashSet[string]]::new($cmp)
$currentNative=if(Test-Path -LiteralPath $exe) { Get-EmbeddedNative $exe } else { $null }
if($currentNative) { [void]$keepNative.Add($currentNative) }

$prevs=@(Get-ChildItem -LiteralPath $app -File | Where-Object { $_.Name -match '^MouseBattery-prev-[0-9A-Fa-f]{8}\.exe$' } | Sort-Object CreationTime -Descending)
$skipped=@($prevs | Where-Object { Test-ReparsePoint $_ })
$prevs=@($prevs | Where-Object { -not (Test-ReparsePoint $_) })
$keepList=[System.Collections.Generic.HashSet[string]]::new($cmp)
foreach($p in ($prevs | Select-Object -First $KeepPrev)) { [void]$keepList.Add($p.FullName) }
# The last backup of every version line stays however old it is: it is the
# rollback target for "go back to the previous release", not just "previous build".
$versions=@{}
foreach($p in $prevs) { $v=Get-Version $p.FullName; if($v) { if(-not $versions.ContainsKey($v) -or $p.CreationTime -gt $versions[$v].CreationTime) { $versions[$v]=$p } } }
foreach($p in $versions.Values) { [void]$keepList.Add($p.FullName) }
foreach($p in $keepList) { $n=Get-EmbeddedNative $p; if($n) { [void]$keepNative.Add($n) } }
$removePrev=@($prevs | Where-Object { -not $keepList.Contains($_.FullName) })

$dirs=@(); if(Test-Path -LiteralPath $componentsRoot) { $dirs=@(Get-ChildItem -LiteralPath $componentsRoot -Directory | Where-Object { $_.Name -match '^[0-9A-Fa-f]{64}$' }) }
$skipped+=@($dirs | Where-Object { Test-ReparsePoint $_ })
$dirs=@($dirs | Where-Object { -not (Test-ReparsePoint $_) })
$keepDirs=@($dirs | Where-Object { $keepNative.Contains($_.Name) })
$removeDirs=@($dirs | Where-Object { -not $keepNative.Contains($_.Name) })

# ---- plan -------------------------------------------------------------------
"目录          : $app"
"当前组件      : $(if($currentNative) { $currentNative.Substring(0,16)+'…' } else { '（读不到 EXE 内嵌组件）' })"
"保留备份 {0,3} 个:" -f $keepList.Count
foreach($p in ($keepList | Sort-Object)) { "    {0}  v{1}  {2:yyyy-MM-dd HH:mm}" -f (Split-Path $p -Leaf), (Get-Version $p), (Get-Item -LiteralPath $p).CreationTime }
"保留组件 {0,3} 个:" -f $keepDirs.Count
foreach($d in $keepDirs) { "    components\{0}" -f $d.Name }
$bytes=Get-Bytes (@($removePrev | ForEach-Object { $_.FullName }) + @($removeDirs | ForEach-Object { $_.FullName }))
"将删除        : 备份 {0} 个 + 组件目录 {1} 个，共 {2:N1} MB" -f $removePrev.Count, $removeDirs.Count, ($bytes/1MB)
foreach($p in $removePrev) { "    删  {0}" -f $p.FullName }
foreach($d in $removeDirs) { "    删  {0}\" -f $d.FullName }
foreach($s in $skipped) { "    跳过（联接点/符号链接，不处理）  {0}" -f $s.FullName }
if($removePrev.Count -eq 0 -and $removeDirs.Count -eq 0) { '没有需要清理的内容。'; exit 0 }
if(-not $Apply) { '预览模式：未删除任何文件。确认后加 -Apply 执行。'; exit 0 }

# ---- apply: one explicit path at a time, never a wildcard --------------------
$failed=0
foreach($f in $removePrev) {
    if(-not $f.FullName.StartsWith($app+'\',[System.StringComparison]::OrdinalIgnoreCase)) { throw "拒绝删除目录之外的路径：$($f.FullName)" }
    try { Remove-Item -LiteralPath $f.FullName -Force } catch { $failed++; Write-Warning "删不掉（被占用？）：$($f.FullName) — $($_.Exception.Message)" }
}
foreach($d in $removeDirs) {
    if(-not $d.FullName.StartsWith($componentsRoot+'\',[System.StringComparison]::OrdinalIgnoreCase)) { throw "拒绝删除 components 之外的路径：$($d.FullName)" }
    try { Remove-Item -LiteralPath $d.FullName -Recurse -Force } catch { $failed++; Write-Warning "删不掉（被占用？）：$($d.FullName) — $($_.Exception.Message)" }
}
# ---- verify what had to stay did stay -----------------------------------------
foreach($p in $keepList) { if(-not (Test-Path -LiteralPath $p -PathType Leaf)) { Write-Warning "保留项不见了：$p"; $failed++ } }
foreach($d in $keepDirs) { if(-not (Test-Path -LiteralPath $d.FullName -PathType Container)) { Write-Warning "保留项不见了：$($d.FullName)"; $failed++ } }
"清理后        : 备份 {0} 个，组件目录 {1} 个，失败 {2}" -f @(Get-ChildItem -LiteralPath $app -File | Where-Object { $_.Name -match '^MouseBattery-prev-[0-9A-Fa-f]{8}\.exe$' }).Count, @(Get-ChildItem -LiteralPath $componentsRoot -Directory).Count, $failed
if($failed -gt 0) { exit 2 }
exit 0
