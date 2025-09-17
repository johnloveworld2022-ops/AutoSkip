@echo off
setlocal
cd /d %~dp0
"%~dp0AutoSkip.exe" --verbose
pause
endlocal

