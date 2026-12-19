@echo off
rem Builds HeatPadFv.dll from HeatPadFv.cpp and the installed NVIDIA FrameView SDK.
rem Needs Visual Studio with the C++ tools, and the NVIDIA App (it installs the FrameView SDK).
rem Usage: build.cmd OUTPUT_FOLDER
setlocal
set "SDK=%ProgramFiles%\NVIDIA Corporation\FrameViewSDK\SDK\Public_Release"
if not exist "%SDK%\FvSDK.h" (echo The NVIDIA FrameView SDK is not installed: "%SDK%" & exit /b 1)
for /f "usebackq delims=" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VS=%%i"
if not defined VS (echo Visual Studio with the C++ tools is not installed & exit /b 1)
call "%VS%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
set "OUT=%~1"
if "%OUT%"=="" set "OUT=%~dp0..\prebuilt"
cd /d "%TEMP%" || exit /b 1
cl /nologo /O2 /MT /LD /EHsc /W4 /WX /I "%SDK%" "%~dp0HeatPadFv.cpp" /Fo"%TEMP%\HeatPadFv.obj" /link "%SDK%\FvSDK_x64.lib" wintrust.lib crypt32.lib setupapi.lib advapi32.lib msi.lib version.lib /OUT:"%OUT%\HeatPadFv.dll" /IMPLIB:"%TEMP%\HeatPadFv.lib" || exit /b 1
echo Built "%OUT%\HeatPadFv.dll"
