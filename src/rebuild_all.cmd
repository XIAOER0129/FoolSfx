@echo off
setlocal
cd /d "%~dp0"

rem --- locate dotnet: prefer portable SDK on D: ---
set "DOTNET="
if exist "D:\dotnet9\dotnet.exe"            set "DOTNET=D:\dotnet9\dotnet.exe"
if exist "D:\dotnet-sdk-9\dotnet.exe"       set "DOTNET=D:\dotnet-sdk-9\dotnet.exe"
if exist "C:\Program Files\dotnet\sdk"      if "%DOTNET%"=="" set "DOTNET=dotnet"
if not "%DOTNET%"=="" goto :found
where dotnet >nul 2>nul && set "DOTNET=dotnet"
:found
if "%DOTNET%"=="" (
  echo [ERROR] No .NET SDK found.
  echo   Download dotnet-sdk-9.0.321-win-x64.zip and extract to D:\dotnet9
  pause
  exit /b 1
)

echo Using: %DOTNET%
echo Started at %DATE% %TIME% > build_out.txt
echo Using: %DOTNET% >> build_out.txt
echo. >> build_out.txt

"%DOTNET%" --list-sdks >> build_out.txt 2>&1
"%DOTNET%" build -c Release >> build_out.txt 2>&1
set "RC=%ERRORLEVEL%"
type build_out.txt

echo.
if not "%RC%"=="0" (
  echo [FAILED] exit code %RC% >> build_out.txt
  echo [FAILED] exit code %RC%
  pause
  exit /b %RC%
)

echo Syncing and installing...
if not exist "deploy" mkdir "deploy"
copy /Y "bin\Release\net9.0\FoolSfx.dll" "deploy\FoolSfx.dll" >nul
copy /Y "FoolSfx.json" "deploy\FoolSfx.json" >nul

set "SRC=%~dp0deploy"
set "D1=%APPDATA%\SlayTheSpire2\mods\FoolSfx"
set "D2=D:\Steam\steamapps\common\Slay the Spire 2\mods\FoolSfx"
for %%D in ("%D1%" "%D2%") do (
  if not exist "%%~D" mkdir "%%~D"
  copy /Y "%SRC%\FoolSfx.dll"  "%%~D\" >nul
  copy /Y "%SRC%\FoolSfx.json" "%%~D\" >nul
  copy /Y "%SRC%\wah.wav"      "%%~D\" >nul
  copy /Y "%SRC%\cho.wav"      "%%~D\" >nul
  copy /Y "%SRC%\ki.wav"       "%%~D\" >nul
  copy /Y "%SRC%\all3.wav"     "%%~D\" >nul
  echo   installed: %%~D
)

echo.
echo OK. DLL now:
dir "bin\Release\net9.0\FoolSfx.dll" | find "FoolSfx.dll"
pause