@echo off
setlocal
if "%~1"=="" (
  echo Usage: build-mono.bat "C:\Path\To\Gorilla Tag"
  exit /b 1
)
dotnet build "%~dp0GorillaChess.csproj" -p:GameDir="%~1" -c Release
endlocal
