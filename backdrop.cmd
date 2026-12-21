@echo off
setlocal
for /f "usebackq tokens=*" %%a in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSROOT=%%a"
if not defined VSROOT exit /b 1
call "%VSROOT%\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
cl /std:c++20 /EHsc /O2 /MT /LD /nologo Backdrop.cpp /link windowsapp.lib user32.lib /def:Backdrop.def /out:GlassHost.dll
