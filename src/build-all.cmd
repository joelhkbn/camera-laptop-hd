@echo off
setlocal
cd /d "%~dp0"
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo csc.exe tidak ditemukan di %CSC%
  exit /b 1
)
echo [1/3] camctl.exe
"%CSC%" -nologo -optimize+ -out:camctl.exe camctl.cs Adaptive.cs ProfileMode.cs || exit /b 1
echo [2/3] KameraJernih.exe
"%CSC%" -nologo -optimize+ -target:winexe -out:KameraJernih.exe -r:System.Windows.Forms.dll -r:System.Drawing.dll KameraJernih.cs ProfileMode.cs || exit /b 1
echo [3/3] KameraJernih-Setup.exe
if not exist ..\dist mkdir ..\dist
"%CSC%" -nologo -optimize+ -target:winexe -out:..\dist\KameraJernih-Setup.exe -r:System.Windows.Forms.dll -r:System.Drawing.dll -win32manifest:app.manifest -resource:camctl.exe,camctl.exe -resource:KameraJernih.exe,KameraJernih.exe -resource:..\README.md,README.md Setup.cs ProfileMode.cs || exit /b 1
echo Build OK: ..\dist\KameraJernih-Setup.exe
