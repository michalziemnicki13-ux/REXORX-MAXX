@echo off
chcp 65001 >nul
title MAXRTI
where dotnet >nul 2>nul
if errorlevel 1 (
  echo Nie znaleziono .NET SDK.
  echo Zainstaluj .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
dotnet run
pause
