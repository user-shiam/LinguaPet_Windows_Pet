@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
    echo The .NET 8 SDK is missing.
    echo Install it from https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)
dotnet publish LinguaPet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "%~dp0dist"
if errorlevel 1 (
    echo Build failed. Read the error shown above.
    pause
    exit /b 1
)
echo.
echo LinguaPet is ready at:
echo %~dp0dist\LinguaPet.exe
pause
