@echo off
title Restaurar a barra do Windows
cd /d "%~dp0"
set "COPIA=%~dp0copia-da-barra.reg"
if not exist CelestiaBar.exe cd ..\..
echo Devolvendo a barra do Windows...
if exist CelestiaBar.exe start "" /wait CelestiaBar.exe /restaurar
schtasks /query /tn BarraLateral >nul 2>&1
if errorlevel 1 goto pergunta
echo O Windows vai pedir permissao para tirar o inicio imediato da barra nova.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0inicio.ps1" -Tirar
:pergunta
ping -n 4 127.0.0.1 >nul
choice /c SN /m "A barra do Windows voltou"
if not errorlevel 2 exit /b
echo.
echo Vou fechar a barra nova e reiniciar o explorador do Windows. As pastas abertas vao fechar.
pause
taskkill /f /im CelestiaBar.exe >nul 2>&1
taskkill /f /im explorer.exe >nul 2>&1
if exist "%COPIA%" reg import "%COPIA%" >nul 2>&1
start "" explorer.exe
echo Pronto. Se ela ainda se esconder sozinha, desligue isso em
echo Configuracoes - Personalizacao - Barra de tarefas.
pause
