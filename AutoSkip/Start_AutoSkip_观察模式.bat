@echo off
setlocal
cd /d %~dp0
"%~dp0AutoSkip.exe" --dry-run --verbose
pause
endlocal

