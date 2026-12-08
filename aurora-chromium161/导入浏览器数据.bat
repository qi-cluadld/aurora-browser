@echo off
setlocal
cd /d "%~dp0"
start "" "%~dp0chrome-win\chrome.exe" --user-data-dir="%~dp0profile" --no-first-run --no-default-browser-check "chrome://settings/importData"
