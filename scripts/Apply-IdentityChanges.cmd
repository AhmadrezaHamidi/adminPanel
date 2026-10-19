@echo off
rem Runs Apply-IdentityChanges.ps1 without changing the PowerShell execution policy.
rem Double-click: asks for your identityservice folder, shows the report, then asks before writing.
rem Command line: Apply-IdentityChanges.cmd -Target "D:\Projects\Identity\identityservice" [-Apply]
setlocal
set "PS1=%~dp0Apply-IdentityChanges.ps1"
if not "%~1"=="" (
  powershell -NoProfile -ExecutionPolicy Bypass -File "%PS1%" %*
  goto :end
)
set "TARGET=D:\Projects\Identity\identityservice"
set /p "TARGET=identityservice folder [%TARGET%]: "
powershell -NoProfile -ExecutionPolicy Bypass -File "%PS1%" -Target "%TARGET%"
if errorlevel 1 goto :end
echo.
set "ANSWER=n"
set /p "ANSWER=Apply these changes now? (y/n): "
if /i "%ANSWER%"=="y" powershell -NoProfile -ExecutionPolicy Bypass -File "%PS1%" -Target "%TARGET%" -Apply
:end
echo.
pause
