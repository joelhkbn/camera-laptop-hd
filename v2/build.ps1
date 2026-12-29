param([string]$Build='D:\Codex\Build\camera-laptop-hd\v2-x64',[switch]$Native)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot\.."
try {
    $bin=Join-Path $Build 'bin'
    New-Item -ItemType Directory -Force $bin | Out-Null
    if($Native -or !(Test-Path "$bin\KJSource.dll") -or !(Test-Path "$bin\KJHost.exe")) {
        & .\v2\native.ps1 -Build $Build
        if($LASTEXITCODE){throw 'Native build'}
    }
    function Compile-HD($name,$entry,$sources,$options=@()) {
        & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /optimize+ "/main:$entry" "/out:$Build\$name.exe" @options @sources
        if($LASTEXITCODE){throw "Build $name"}
    }
    $control=@('v2\Frames.cs','v2\Control.cs','src\camctl.cs','src\Adaptive.cs','src\ProfileMode.cs')
    $session=@('v2\Frames.cs','v2\Ai.cs','v2\Session.cs')
    $model=@('/resource:v2\model\luma.cl,luma.cl','/resource:v2\model\luma.bin,luma.bin')
    Compile-HD CheckV2 CheckV2 ($control+'checks\V2.cs')
    Compile-HD SessionChecks SessionChecks ($session+'checks\Session.cs')
    Compile-HD NeutralChecks NeutralChecks ($session+'checks\Neutral.cs')
    Compile-HD AiChecks AiChecks ($session+'checks\Ai.cs') $model
    Compile-HD UiCheck UiCheck @('checks\Ui.cs','v2\PanelHD.cs')
    foreach($test in 'CheckV2','SessionChecks','UiCheck','NeutralChecks','AiChecks'){
        & "$Build\$test.exe"
        if($LASTEXITCODE){throw $test}
    }
    Compile-HD 'bin\KJControl' CamCtl.HDControl $control
    Compile-HD 'bin\KJSession' Session $session $model
    Compile-HD 'bin\KameraJernihHD' PanelHD @('v2\PanelHD.cs') @('/target:winexe')
    Compile-HD 'bin\KJRegister' Register @('v2\Register.cs') @('/target:winexe','/win32manifest:src\app.manifest',"/resource:$bin\KJSource.dll,KJSource.dll")
    $setup=@(
        '/target:winexe',
        '/win32manifest:src\app.manifest',
        "/resource:$bin\KameraJernihHD.exe,KameraJernihHD.exe",
        "/resource:$bin\KJSession.exe,KJSession.exe",
        "/resource:$bin\KJControl.exe,KJControl.exe",
        "/resource:$bin\KJRegister.exe,KJRegister.exe",
        "/resource:$bin\KJHost.exe,KJHost.exe",
        '/resource:v2\README.md,README.md',
        '/resource:v2\LICENSE-VCamSample.txt,LICENSE-VCamSample.txt',
        '/resource:v2\LICENSE-WIL.txt,LICENSE-WIL.txt'
    )
    Compile-HD 'bin\KameraJernihHD-Setup' KameraJernihHDSetup.Program @('v2\SetupHD.cs') $setup
} finally { Pop-Location }
