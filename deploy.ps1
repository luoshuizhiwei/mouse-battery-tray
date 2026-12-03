<#
  部署一个候选 EXE：校验哈希 → 优雅退出 → 备份 → 复制 → 启动 → 确认新构建真的在跑。
  校验不过自动回滚到备份并重启；成功后追加部署记录，并把交接文档里的 EXE 哈希行改成实际部署值。

  用法：
    powershell -NoProfile -ExecutionPolicy Bypass -File deploy.ps1 -Candidate <exe> [-WhatIf]

  退出码：0 成功（或 -WhatIf 预览通过）；非 0 失败（此时旧版已恢复或未被改动）。
#>
param(
    [Parameter(Mandatory=$true)][string]$Candidate,
    [string]$AppDirectory='E:\Agent任务\进行中\MouseBattery\app',
    [string]$Handoff='docs\handoff\current.md',
    [switch]$WhatIf
)
$ErrorActionPreference='Stop'

function Get-Sha([string]$path) { (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash }
function Get-EmbeddedNative([string]$exe) {
    # Load from bytes: Assembly.LoadFile keeps the file mapped and would block
    # overwriting the deployed EXE later in this same run.
    $asm=[System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes($exe))
    $stream=$asm.GetManifestResourceStream('MouseBattery.Native.dll')
    if(-not $stream) { return $null }
    $sha=[System.Security.Cryptography.SHA256]::Create()
    try { ($sha.ComputeHash($stream) | ForEach-Object { $_.ToString('X2') }) -join '' }
    finally { $stream.Dispose() }
}
function Get-Processes { @(Get-Process MouseBattery -ErrorAction SilentlyContinue) }

if(-not (Test-Path -LiteralPath $Candidate)) { throw "候选不存在：$Candidate" }
$target=Join-Path $AppDirectory 'MouseBattery.exe'
if(-not (Test-Path -LiteralPath $target)) { throw "正式目录里没有 MouseBattery.exe：$target" }

$newHash=Get-Sha $Candidate
$oldHash=Get-Sha $target
$newNative=Get-EmbeddedNative $Candidate
$oldNative=Get-EmbeddedNative $target
$version=[System.Reflection.AssemblyName]::GetAssemblyName($Candidate).Version.ToString()

Write-Host "candidate : $Candidate"
Write-Host "version   : $version"
Write-Host "new hash  : $newHash"
Write-Host "old hash  : $oldHash"
Write-Host "new native: $newNative"
Write-Host "old native: $oldNative"

if($newHash -eq $oldHash) { Write-Host '候选与当前部署完全相同，无需部署。'; exit 0 }
if($newNative -ne $oldNative) {
    Write-Warning '内嵌原生组件与当前部署不同：原生改动必须重启资源管理器后才会接管，本次部署不会自动重启它。'
}

$statusPath=Join-Path $AppDirectory 'data\status.txt'
$expectedBuild="$version-$($newHash.Substring(0,8))"
Write-Host "expect build line: Build=$expectedBuild"

if($WhatIf) {
    Write-Host ''
    Write-Host '--- 预览（未做任何改动）---'
    Write-Host "会优雅退出当前实例 → 备份为 MouseBattery-prev-$($oldHash.Substring(0,8)).exe → 复制候选 → 启动 → 等到 status.txt 出现 Build=$expectedBuild"
    if(Test-Path -LiteralPath $Handoff) {
        $text=[System.IO.File]::ReadAllText((Resolve-Path -LiteralPath $Handoff))
        $match=[regex]::Match($text,'(?m)^- EXE SHA256：`([0-9A-F]{64})`')
        if($match.Success) { Write-Host "交接文档当前写的是 $($match.Groups[1].Value)，会改成 $newHash" }
        else { Write-Warning '交接文档里找不到「- EXE SHA256：」行，部署后不会自动回写' }
    }
    exit 0
}

# 1) graceful stop
if(Get-Processes) {
    & $target --exit | Out-Null
    $deadline=(Get-Date).AddSeconds(20)
    while((Get-Processes) -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 300 }
    if(Get-Processes) { throw '旧实例 20 秒内没有退出，已中止部署（未强制结束进程）' }
}

# 2) backup
$backup=Join-Path $AppDirectory ("MouseBattery-prev-{0}.exe" -f $oldHash.Substring(0,8))
if(-not (Test-Path -LiteralPath $backup)) { Copy-Item -LiteralPath $target -Destination $backup -Force }
Write-Host "backup    : $backup"

# 3) copy + verify
Copy-Item -LiteralPath $Candidate -Destination $target -Force
$deployed=Get-Sha $target
if($deployed -ne $newHash) {
    Copy-Item -LiteralPath $backup -Destination $target -Force
    throw "复制后哈希不符（$deployed），已恢复备份"
}

# 4) start + confirm the new build is really running
Start-Process -FilePath $target -ArgumentList '--background'
$deadline=(Get-Date).AddSeconds(30)
$ok=$false
while((Get-Date) -lt $deadline) {
    Start-Sleep -Milliseconds 500
    if(-not (Test-Path -LiteralPath $statusPath)) { continue }
    try { $line=Select-String -LiteralPath $statusPath -Pattern ('^Build='+[regex]::Escape($expectedBuild)+'$') -Encoding UTF8 } catch { $line=$null }
    if($line) { $ok=$true; break }
}
if(-not $ok) {
    Write-Warning "新构建 30 秒内没有写出 Build=$expectedBuild，回滚"
    if(Get-Processes) { & $target --exit | Out-Null; Start-Sleep -Seconds 4 }
    Copy-Item -LiteralPath $backup -Destination $target -Force
    Start-Process -FilePath $target -ArgumentList '--background'
    throw '部署校验失败，已回滚到上一版并重启'
}

$pid2=(Get-Processes | Select-Object -First 1).Id
# Confirm the pill actually attached. A degraded start is still a valid deploy,
# so this warns instead of rolling back.
$native=''
$deadline=(Get-Date).AddSeconds(20)
while((Get-Date) -lt $deadline) {
    try { $native=(Select-String -LiteralPath $statusPath -Pattern '^Native=' -Encoding UTF8 | Select-Object -Last 1).Line } catch { $native='' }
    if($native -match '^Native=initialized') { break }
    Start-Sleep -Milliseconds 500
}
if($native -notmatch '^Native=initialized') { Write-Warning "20 秒内未见 Native=initialized（当前：$native），部署已完成但胶囊可能未接管" }
Write-Host ''
Write-Host "deployed  : $newHash"
Write-Host "pid       : $pid2"
Write-Host "status    : $native"

# 5) deploy record
$record='E:\Agent任务\进行中\MouseBattery\deploy-record.txt'
$stamp=(Get-Date).ToString('yyyy-MM-dd HH:mm:ss')
Add-Content -LiteralPath $record -Value ("{0} version={1} exe={2} prev={3} pid={4}" -f $stamp,$version,$newHash,$oldHash,$pid2) -Encoding UTF8

# 6) keep the handoff honest: rewrite the one hash line, verify it landed
if(Test-Path -LiteralPath $Handoff) {
    $full=(Resolve-Path -LiteralPath $Handoff).Path
    $text=[System.IO.File]::ReadAllText($full)
    $matches=[regex]::Matches($text,'(?m)^- EXE SHA256：`([0-9A-F]{64})`([^\r\n]*)$')
    if($matches.Count -eq 1) {
        $replacement=('- EXE SHA256：`{0}`（{1} 部署，{2}）。' -f $newHash,(Get-Date).ToString('yyyy-MM-dd HH:mm'),$version)
        $updated=$text.Substring(0,$matches[0].Index)+$replacement+$text.Substring($matches[0].Index+$matches[0].Length)
        [System.IO.File]::WriteAllText($full,$updated,(New-Object System.Text.UTF8Encoding($false)))
        $check=[System.IO.File]::ReadAllText($full)
        if($check.Contains($newHash)) { Write-Host "handoff   : 已更新 $Handoff" }
        else { Write-Warning '交接文档写入后未找到新哈希，请手工核对' }
    } else { Write-Warning ("交接文档里 EXE 哈希行有 {0} 处匹配（应为 1），未自动回写" -f $matches.Count) }
}
Write-Host 'done'
exit 0
