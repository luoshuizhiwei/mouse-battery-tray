param([string]$ArtifactRoot = 'E:\Agent任务\进行中\MouseBattery')
$ErrorActionPreference = 'Stop'
$root = $ArtifactRoot
New-Item -ItemType Directory -Force "$root\build","$root\evidence" | Out-Null
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources = @('Hid.cs','Battery.cs','BatteryHistory.cs','TrayIcon.cs','Tests.cs','DisplayMode.cs','Ui.cs') | ForEach-Object { Join-Path $PSScriptRoot "src\$_" }
& $compiler /nologo /optimize+ /platform:x64 /target:exe /reference:System.Drawing.dll "/out:$root\build\Tests.exe" $sources
if ($LASTEXITCODE -ne 0) { throw "Test build failed: $LASTEXITCODE" }
& "$root\build\Tests.exe" "$root\evidence\icons.png" | Tee-Object -FilePath "$root\evidence\tests.txt"
if ($LASTEXITCODE -ne 0) { throw "Tests failed: $LASTEXITCODE" }
$publisherSources = @('Hid.cs','Battery.cs','BatteryHistory.cs','TaskbarPublisher.cs','PublisherTests.cs','DisplayMode.cs','Ui.cs') | ForEach-Object { Join-Path $PSScriptRoot "src\$_" }
& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$root\build\PublisherTests.exe" $publisherSources
if ($LASTEXITCODE -ne 0) { throw "Publisher test build failed: $LASTEXITCODE" }
& "$root\build\PublisherTests.exe" | Tee-Object -FilePath "$root\evidence\publisher-tests.txt"
if ($LASTEXITCODE -ne 0) { throw "Publisher tests failed: $LASTEXITCODE" }
$recoverySources = @('Battery.cs','RecoveryTests.cs') | ForEach-Object { Join-Path $PSScriptRoot "src\$_" }
& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$root\build\RecoveryTests.exe" $recoverySources
if ($LASTEXITCODE -ne 0) { throw "Recovery test build failed: $LASTEXITCODE" }
& "$root\build\RecoveryTests.exe" | Tee-Object -FilePath "$root\evidence\recovery-tests.txt"
if ($LASTEXITCODE -ne 0) { throw "Recovery tests failed: $LASTEXITCODE" }

# Watchdog gate: the resident helper's whole contract (attach without a second
# launch, relaunch after a hard kill, stay quiet after a deliberate exit, never
# start the tool on its own) runs against dummy processes under names private
# to the run; the installed tool and its own watchdog are not touched.
$watchdogSources = @('Watchdog.cs','WatchdogTests.cs') | ForEach-Object { Join-Path $PSScriptRoot "src\$_" }
& $compiler /nologo /optimize+ /platform:x64 /target:exe /main:WatchdogTests "/out:$root\build\WatchdogTests.exe" $watchdogSources
if ($LASTEXITCODE -ne 0) { throw "Watchdog test build failed: $LASTEXITCODE" }
& "$root\build\WatchdogTests.exe" "$root\build\watchdog-test" | Tee-Object -FilePath "$root\evidence\watchdog-tests.txt"
if ($LASTEXITCODE -ne 0) { throw "Watchdog tests failed: $LASTEXITCODE" }

# Native render gate: compile the real owned-card drawing code and render
# synthetic scenes without attaching to Explorer or opening the live mappings.
$renderStamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$nativeRenderDirectory = Join-Path $root "evidence\native-card-render\$renderStamp"
& (Join-Path $PSScriptRoot 'tools\Test-NativeCardRender.ps1') -OutputDirectory $nativeRenderDirectory | Tee-Object -FilePath (Join-Path $root "evidence\native-card-render-$renderStamp.txt")

# Product compile gate: build the full managed executable with the most recently
# built native component as its embedded resource. Both outputs are isolated
# from the formal installation and are never launched or deployed.
$nativeBuildDirectory = Join-Path $root 'build\native-source-gate'
& (Join-Path $PSScriptRoot 'build-standalone-native.ps1') -OutputDirectory $nativeBuildDirectory | Tee-Object -FilePath "$root\evidence\native-source-build.txt"
if ($LASTEXITCODE -ne 0) { throw "Native source build gate failed: $LASTEXITCODE" }
$nativeDll = Join-Path $nativeBuildDirectory 'MouseBattery.Native.dll'
if (-not (Test-Path -LiteralPath $nativeDll -PathType Leaf)) { throw "Native source build output missing: $nativeDll" }
$productCompileDirectory = Join-Path $root 'build\product-compile'
& (Join-Path $PSScriptRoot 'build.ps1') -OutputDirectory $productCompileDirectory -NativeDll $nativeDll | Tee-Object -FilePath "$root\evidence\product-compile.txt"
if ($LASTEXITCODE -ne 0) { throw "Product compile gate failed: $LASTEXITCODE" }

# Native component recovery gate: exercise the exact on-disk materialization
# method used by NativeHost against synthetic files in the test build area.
$nativeHostTestSources = @('NativeHost.cs','NativeHostFileTests.cs') | ForEach-Object { Join-Path $PSScriptRoot "src\$_" }
$nativeHostTests = Join-Path $root 'build\NativeHostFileTests.exe'
& $compiler /nologo /optimize+ /platform:x64 /target:exe /main:MouseBattery.NativeHostFileTests /reference:System.Core.dll "/out:$nativeHostTests" $nativeHostTestSources
if ($LASTEXITCODE -ne 0) { throw "NativeHost file test build failed: $LASTEXITCODE" }
& $nativeHostTests (Join-Path $root 'build\native-host-file-tests') | Tee-Object -FilePath "$root\evidence\native-host-file-tests.txt"
if ($LASTEXITCODE -ne 0) { throw "NativeHost file tests failed: $LASTEXITCODE" }

# Regression gate: RIDI_DEVICENAME is measured in UTF-16 characters while
# AllocHGlobal counts bytes. 9993e95 fixed the mismatch, 033c229 rolled it
# back and the process died with 0xC0000374 - keep the probe in the gate.
$probe = Join-Path $PSScriptRoot 'tools\Test-RawInputNameBuffer.ps1'
if (Test-Path $probe) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $probe -OutputDirectory "$root\evidence\raw-name-probe" | Tee-Object -FilePath "$root\evidence\raw-name-buffer.txt"
    if ($LASTEXITCODE -ne 0) { throw "Raw Input device-name buffer probe failed (heap overflow)" }
} else {
    Write-Warning 'Raw Input device-name probe missing; gate skipped'
}
