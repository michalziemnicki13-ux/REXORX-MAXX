@echo off
chcp 65001 >nul
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo Nie znaleziono .NET SDK. Zainstaluj .NET 8 SDK i uruchom ponownie.
  pause
  exit /b 1
)
dotnet run --project "REXORX.MAXX.csproj"
pause