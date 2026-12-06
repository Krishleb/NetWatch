@echo off
setlocal

set "ROOT=%~dp0"
set "ICO=%ROOT%assets\netwatch.ico"
set "MANIFEST=%ROOT%src\app.manifest"
set "OUTDIR=%ROOT%dist"
set "OUT=%OUTDIR%\NetWatch.exe"
set "RSP=%OUTDIR%\sources.rsp"

if not exist "%OUTDIR%" mkdir "%OUTDIR%"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] csc.exe not found. Install .NET Framework 4.x.
    exit /b 1
)

if exist "%RSP%" del "%RSP%"
for /r "%ROOT%src" %%f in (*.cs) do >>"%RSP%" echo "%%~f"

echo Compiling NetWatch...
"%CSC%" /nologo /target:winexe /optimize+ /out:"%OUT%" /win32icon:"%ICO%" /win32manifest:"%MANIFEST%" @"%RSP%"
if errorlevel 1 (
    echo [ERROR] build failed
    exit /b 1
)

echo.
echo Built: %OUT%
