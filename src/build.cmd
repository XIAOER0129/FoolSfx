@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
  echo [ERROR] dotnet SDK not found.
  pause
  exit /b 1
)

dotnet build -c Release
if errorlevel 1 (
  echo.
  echo [ERROR] build failed.
  pause
  exit /b 1
)

echo.
echo Syncing into deploy folder...
if not exist "deploy" mkdir "deploy"
copy /Y "bin\Release\net9.0\FoolSfx.dll" "deploy\FoolSfx.dll" >nul
copy /Y "FoolSfx.json" "deploy\FoolSfx.json" >nul
echo Done. Now run deploy.cmd to install into the game.
pause