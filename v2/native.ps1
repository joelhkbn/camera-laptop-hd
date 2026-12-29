param([string]$Build='D:\Codex\Build\camera-laptop-hd\v2-x64')
$ErrorActionPreference='Stop'
$native=Join-Path $Build 'native'
$bin=Join-Path $Build 'bin'
New-Item -ItemType Directory -Force $native,$bin | Out-Null
function Get-PinnedDependency($name,$url,$rev) {
    $path=Join-Path $Build $name
    if (!(Test-Path $path)) {
        git init -q $path
        git -C $path fetch -q --depth 1 $url $rev
        if($LASTEXITCODE){throw "Fetch $name"}
        git -C $path checkout -q --detach FETCH_HEAD
    }
    if ((git -C $path rev-parse HEAD) -ne $rev -or (git -C $path status --porcelain)) {throw "Verify $path"}
}
Get-PinnedDependency VCamSample https://github.com/smourier/VCamSample.git 58b6d4b0e0c2c97fdffd66d23e7c8da6b89f570d
Get-PinnedDependency wil https://github.com/microsoft/wil.git 8bab4b25e77415ee737d2f3cd547c989c73bd920
$src="$Build\VCamSample\VCamSampleSource"
Copy-Item "$src\*.h","$src\*.def" $native
foreach ($name in 'Activator','MediaSource','MFTools','EnumNames','Tools','WinTrace') { Copy-Item "$src\$name.cpp" $native }
$code=Get-Content "$src\dllmain.cpp" -Raw
$code -replace 'GUID CLSID_VCam = [^;]+;', 'GUID CLSID_VCam = {0x8bd55803,0x225a,0x4bd8,{0x88,0xd3,0x2a,0xe1,0xba,0x01,0x18,0x81}};' | Set-Content "$native\dllmain.cpp" -Encoding UTF8
Copy-Item "$PSScriptRoot\FrameGenerator.h","$PSScriptRoot\MediaStream.cpp","$PSScriptRoot\Host.cpp" $native
$vs=& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -products '*' -latest -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if(!$vs){throw 'MSVC x64 is required'}
@"
@echo off
call "$vs\Common7\Tools\VsDevCmd.bat" -arch=x64 -host_arch=x64 >nul || exit /b 1
cd /d "$native"
set opt=/nologo /O2 /EHsc /std:c++20 /MT /utf-8 /DUNICODE /D_UNICODE /DNDEBUG /I"$Build\wil\include"
cl %opt% Host.cpp /Fe:"$bin\KJHost.exe" /link mfplat.lib mfsensorgroup.lib ole32.lib || exit /b 1
cl %opt% /MP4 /LD Activator.cpp MediaSource.cpp MediaStream.cpp dllmain.cpp MFTools.cpp EnumNames.cpp Tools.cpp WinTrace.cpp /Fe:"$bin\KJSource.dll" /link /DEF:VCamSampleSource.def windowsapp.lib mf.lib mfplat.lib mfuuid.lib mfsensorgroup.lib ole32.lib oleaut32.lib advapi32.lib propsys.lib strmiids.lib runtimeobject.lib user32.lib shlwapi.lib || exit /b 1
"@ | Set-Content "$native\make.cmd" -Encoding ASCII
& "$native\make.cmd"
if($LASTEXITCODE){throw 'Native build failed'}

