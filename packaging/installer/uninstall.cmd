@echo off
rem AegisGraph kaldırma betiği. Kullanıcı verisi (%LOCALAPPDATA%\AegisGraph) korunur.
setlocal
set "DEST=%LOCALAPPDATA%\Programs\AegisGraph"
set "MENU=%APPDATA%\Microsoft\Windows\Start Menu\Programs\AegisGraph"
if exist "%MENU%" rmdir /s /q "%MENU%"
rem Kendini silebilmek için geçici bir kopyadan devam edilir
copy /y "%~f0" "%TEMP%\aegis_uninstall_tmp.cmd" >nul
start "" /min cmd /c "ping -n 2 127.0.0.1 >nul & rmdir /s /q ""%DEST%"" & del ""%TEMP%\aegis_uninstall_tmp.cmd"""
echo AegisGraph kaldiriliyor...
endlocal
