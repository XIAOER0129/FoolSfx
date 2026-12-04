@echo off
setlocal
set "SRC=%~dp0deploy"
set "DST1=%APPDATA%\SlayTheSpire2\mods\FoolSfx"
set "DST2=D:\Steam\steamapps\common\Slay the Spire 2\mods\FoolSfx"

if not exist "%SRC%\FoolSfx.dll" (
  echo [ERROR] deploy folder not found.
  pause
  exit /b 1
)

echo Installing to both locations...
for %%D in ("%DST1%" "%DST2%") do (
  if not exist "%%~D" mkdir "%%~D"
  copy /Y "%SRC%\FoolSfx.dll"  "%%~D\" >nul
  copy /Y "%SRC%\FoolSfx.json" "%%~D\" >nul
  copy /Y "%SRC%\wah.wav"      "%%~D\" >nul
  copy /Y "%SRC%\cho.wav"      "%%~D\" >nul
  copy /Y "%SRC%\ki.wav"       "%%~D\" >nul
  copy /Y "%SRC%\all3.wav"     "%%~D\" >nul
  echo   -^> %%~D
)

echo.
echo --- Installed: user data dir ---
dir /b "%DST1%"
echo --- Installed: game dir ---
dir /b "%DST2%"
echo.
echo Now start the game. If it asks whether to load mods, answer YES.
pause