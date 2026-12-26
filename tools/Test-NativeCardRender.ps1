param(
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [string]$CompilerRoot='E:\AgentWork\MouseBattery\toolchain\taskbar-v2\build-tools\Compiler'
)
$ErrorActionPreference='Stop'

$compiler=Join-Path $CompilerRoot 'bin\clang++.exe'
if(-not (Test-Path -LiteralPath $compiler -PathType Leaf)) { throw "Native compiler missing: $compiler" }
$buildDirectory=Join-Path $OutputDirectory 'build'
$sceneDirectory=Join-Path $OutputDirectory 'scenes'
New-Item -ItemType Directory -Force -Path $buildDirectory,$sceneDirectory | Out-Null
$renderer=Join-Path $buildDirectory 'NativeCardRender.exe'
$arguments=@(
    '-std=c++23','-O2','-static','-municode',
    '-DUNICODE','-D_UNICODE','-D_WIN32_WINNT=0x0A00','-DWINVER=0x0A00','-D__USE_MINGW_ANSI_STDIO=0',
    '-target','x86_64-w64-mingw32',
    '-I',(Join-Path $PSScriptRoot '..\native'),
    (Join-Path $PSScriptRoot 'NativeCardRender.cpp'),
    '-o',$renderer,
    '-lole32','-loleaut32','-lruntimeobject','-lshell32','-luser32','-lgdiplus','-lgdi32'
)
Push-Location $CompilerRoot
try {
    & $compiler @arguments
    if($LASTEXITCODE -ne 0) { throw "Native card renderer build failed: $LASTEXITCODE" }
} finally { Pop-Location }

& $renderer $sceneDirectory
if($LASTEXITCODE -ne 0) { throw "Native card render failed: $LASTEXITCODE" }
$scenes=@(
    '01-now-light.png','02-now-dark.png','03-now-real-single.png','04-now-empty.png',
    '05-now-100-stale.png','06-now-longnames.png','07-trend7-light.png','08-trend7-dark.png',
    '09-trend7-hover.png','10-trend24-light.png','11-trend30-light.png','12-trend-empty.png',
    '13-trend-longnames.png','14-trend-real-single.png','15-trend24-flat-dark.png'
)
foreach($scene in $scenes) {
    $image=Join-Path $sceneDirectory $scene
    if(-not (Test-Path -LiteralPath $image -PathType Leaf)) { throw "Native card render missing: $image" }
    if((Get-Item -LiteralPath $image).Length -le 0) { throw "Native card render is empty: $image" }
}
Write-Output "Native card render: $($scenes.Count) scenes"
