@echo off
rem Double-click: runs Apply.ps1 without the execution-policy / signing error. Extra args are passed through.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Apply.ps1" %*
pause
