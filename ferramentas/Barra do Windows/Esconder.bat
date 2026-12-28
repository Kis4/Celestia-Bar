@echo off
cd /d "%~dp0"
if not exist CelestiaBar.exe cd ..\..
start "" CelestiaBar.exe /esconder
