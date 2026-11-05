@echo off
title Launch Antigravity Shop
echo Starting Antigravity Shop Development Servers...
powershell -ExecutionPolicy Bypass -File "%~dp0run-dev.ps1"
pause
