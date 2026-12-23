@echo off
cd /d "%~dp0"
echo Running C# 14 lesson checks...
dotnet run -- --verify > verify-console.txt 2>&1
echo Done. Exit code %ERRORLEVEL% >> verify-console.txt
