@echo off
setlocal
cd /d %~dp0
start "AutoSkip" "%~dp0AutoSkip.exe" --tray --verbose
endlocal

