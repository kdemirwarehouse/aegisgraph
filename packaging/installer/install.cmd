@echo off
rem AegisGraph kurulum betiği (IExpress tarafından geçici klasörde çalıştırılır)
setlocal
set "DEST=%LOCALAPPDATA%\Programs\AegisGraph"
echo AegisGraph kuruluyor: %DEST%
if exist "%DEST%" rmdir /s /q "%DEST%"
mkdir "%DEST%"
tar -xf payload.zip -C "%DEST%"
if errorlevel 1 (
  echo Dosyalar acilamadi.
  exit /b 1
)
copy /y uninstall.cmd "%DEST%\uninstall.cmd" >nul
powershell -NoProfile -ExecutionPolicy Bypass -File install.ps1 -Dest "%DEST%"
echo Kurulum tamamlandi. Baslat menusunden AegisGraph'i acabilirsiniz.
endlocal
