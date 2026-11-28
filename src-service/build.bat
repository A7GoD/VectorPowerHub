@echo off
setlocal
echo Building VectorPowerService...

:: Locate MSBuild or csc
set "MSBUILD="
if exist "%ProgramFiles(x86)%\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD=%ProgramFiles(x86)%\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe"
) else if exist "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe" (
    set "MSBUILD=%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
) else if exist "%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe" (
    echo Using csc.exe compiler directly...
    if not exist "..\bin" mkdir "..\bin"
    "%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe" /target:exe /out:..\bin\VectorPowerService.exe /reference:System.ServiceProcess.dll Program.cs PowerService.cs IpcServer.cs CommandExecutor.cs
    goto done
)

if not defined MSBUILD (
    for /f "delims=" %%i in ('"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -property installationPath 2>nul') do (
        if exist "%%i\MSBuild\Current\Bin\MSBuild.exe" set "MSBUILD=%%i\MSBuild\Current\Bin\MSBuild.exe"
    )
)

if defined MSBUILD (
    echo Using MSBuild: "%MSBUILD%"
    "%MSBUILD%" VectorPowerService.csproj /p:Configuration=Release
) else (
    echo Error: Could not find MSBuild or .NET Framework 4.0 csc.exe.
    exit /b 1
)

:done
echo Build complete. Output in ..\bin\VectorPowerService.exe
endlocal
