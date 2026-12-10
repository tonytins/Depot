@echo off
rem Run by pupnet after dotnet publish on Windows. pupnet takes a script path here, not a command, so this starts
rem post-publish.ps1, beside it, which does the work.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0post-publish.ps1"
exit /b %errorlevel%
