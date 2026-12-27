@echo off
title Tela de login da barra ao ligar o PC
cd /d "%~dp0.."
if not exist CelestiaBar.exe (
  echo Nao encontrei o CelestiaBar.exe. Abra antes o "Compilar e abrir.bat".
  pause
  exit /b 1
)
echo O Windows vai pedir permissao de administrador.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0login.ps1" -Exe "%CD%\CelestiaBar.exe" -Usuario "%USERDOMAIN%\%USERNAME%"
if "%errorlevel%"=="2" exit /b
if not "%errorlevel%"=="0" (
  echo Nao terminou. Se voce fechou a janela no meio, abra este arquivo de novo.
  pause
  exit /b 1
)
CelestiaBar.exe /login-ligar
