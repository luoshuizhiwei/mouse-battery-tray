param([string]$OutputDirectory = 'E:\Agent任务\进行中\MouseBattery\app')
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources = @('Watchdog.cs') | ForEach-Object { Join-Path $PSScriptRoot "src\$_" }
& $compiler /nologo /optimize+ /platform:x64 /target:winexe "/out:$OutputDirectory\hidmon.exe" $sources
if ($LASTEXITCODE -ne 0) { throw "Build failed: $LASTEXITCODE" }
Get-FileHash -Algorithm SHA256 -LiteralPath "$OutputDirectory\hidmon.exe"
