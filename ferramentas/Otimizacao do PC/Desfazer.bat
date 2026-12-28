@echo off
title Desfazer otimizacao
net session >nul 2>&1
if not errorlevel 1 goto vai
echo O Windows vai pedir permissao de administrador.
set "EU=%~f0"
powershell -NoProfile -Command "try { Start-Process -FilePath $env:EU -Verb RunAs -ErrorAction Stop } catch { exit 1 }"
if errorlevel 1 (
  echo Sem permissao, nada foi mudado.
  pause
)
exit /b
:vai
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0otimizar.ps1" -Desfazer
echo.
pause
