param(
    [string]$CompilerRoot='E:\AgentWork\MouseBattery\toolchain\taskbar-v2\build-tools\Compiler',
    [string]$OutputDirectory='E:\Agent任务\进行中\MouseBattery\standalone\candidate'
)
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$output=Join-Path $OutputDirectory 'MouseBattery.Native.dll'
$source=Join-Path $PSScriptRoot 'native\NativeHost.cpp'
Push-Location $CompilerRoot
try {
    & "$CompilerRoot\bin\clang++.exe" -std=c++23 -O2 -shared -static -DUNICODE -D_UNICODE -D_WIN32_WINNT=0x0A00 -DWINVER=0x0A00 -D__USE_MINGW_ANSI_STDIO=0 -target x86_64-w64-mingw32 $source -o $output -lole32 -loleaut32 -lruntimeobject -lshell32 -luser32 -lgdiplus -lgdi32
    if($LASTEXITCODE -ne 0) {throw "Native component build failed: $LASTEXITCODE"}
} finally {Pop-Location}
Get-FileHash -LiteralPath $output
