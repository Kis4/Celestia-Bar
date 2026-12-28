@echo off
cd /d "%~dp0"
title Celestia Bar
set "NET=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%NET%\csc.exe" (
  echo Nao encontrei o compilador do Windows em "%NET%".
  pause
  exit /b 1
)
if not exist registros mkdir registros
echo Compilando a barra...
"%NET%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /nowarn:1701,1702 /win32icon:recursos\icone.ico /win32manifest:recursos\programa.manifest /out:nova.exe /lib:"%NET%\WPF" /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /r:System.Xaml.dll /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll codigo\*.cs > registros\compilacao.txt 2>&1
if errorlevel 1 (
  echo.
  type registros\compilacao.txt
  echo.
  echo A compilacao falhou e a barra anterior continua valendo.
  echo O erro ficou salvo em registros\compilacao.txt
  if exist CelestiaBar.exe start "" CelestiaBar.exe /inicio
  pause
  exit /b 1
)
if exist nova.exe start "" /wait nova.exe /assinar
if exist CelestiaBar.exe start "" /wait CelestiaBar.exe /fechar
for /l %%i in (1,1,15) do if exist nova.exe (
  move /y nova.exe CelestiaBar.exe >nul 2>&1 || ping -n 2 127.0.0.1 >nul
)
if exist nova.exe (
  echo A barra antiga ainda esta aberta. Feche-a e abra este arquivo de novo.
  pause
  exit /b 1
)
start "" CelestiaBar.exe
