@echo off
rem Runs Apply-IdentityChanges.ps1 without changing the PowerShell execution policy.
rem Usage: Apply-IdentityChanges.cmd -Target "D:\Projects\Identity\identityservice" [-Apply]
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Apply-IdentityChanges.ps1" %*
