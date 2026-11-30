@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0DomService-Install.ps1"
exit /b %errorlevel%