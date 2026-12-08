@echo off
setlocal
cd /d "%~dp0"

set "PROFILE=%~dp0profile"
set "START=%~dp0home\index.html"
set "CHROME=%~dp0chrome-win\chrome.exe"

if not exist "%CHROME%" (
  echo chrome-win\chrome.exe not found.
  pause
  exit /b 1
)

start "" "%CHROME%" --user-data-dir="%PROFILE%" --no-first-run --no-default-browser-check --lang=zh-CN --start-maximized "%START%"
