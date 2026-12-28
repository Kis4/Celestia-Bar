@echo off
title Voltar para a tela do Windows
cd /d "%~dp0..\.."
echo O Windows vai pedir permissao de administrador.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0login.ps1" -Tirar -Usuario "%USERDOMAIN%\%USERNAME%"
if "%errorlevel%"=="3" (
  echo Alguma parte nao voltou. Veja a mensagem na outra janela e rode este arquivo de novo.
  pause
  exit /b 1
)
if not "%errorlevel%"=="0" (
  echo Nao terminou. Rode este arquivo de novo.
  pause
  exit /b 1
)
if exist CelestiaBar.exe CelestiaBar.exe /login-tirar
