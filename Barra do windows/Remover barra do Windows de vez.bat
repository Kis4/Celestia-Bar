@echo off
title Remover a barra do Windows
cd /d "%~dp0"
set "COPIA=%~dp0copia-da-barra.reg"
if not exist CelestiaBar.exe cd ..
if not exist CelestiaBar.exe (
  echo Nao encontrei o CelestiaBar.exe. Abra antes o "Compilar e abrir.bat".
  pause
  exit /b 1
)
echo A barra do Windows vai sair da tela de vez, em todos os monitores.
echo Ela nao e apagada do disco: a mesma peca desenha a area de trabalho.
echo Para ter ela de volta, abra "Restaurar barra do Windows.bat" nesta pasta.
echo.
if not exist "%COPIA%" reg export "HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\StuckRects3" "%COPIA%" /y >nul 2>&1
start "" CelestiaBar.exe /remover
echo Para a barra nova abrir junto com o Windows, sem espera, o Windows vai pedir permissao.
echo Se voce recusar, ela continua abrindo como hoje, alguns segundos depois.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0inicio.ps1" -Exe "%CD%\CelestiaBar.exe" -Usuario "%USERDOMAIN%\%USERNAME%"
schtasks /query /tn BarraLateral >nul 2>&1
if errorlevel 1 (echo Inicio como antes.) else (echo Inicio imediato ligado.)
echo.
echo Pronto.
pause
