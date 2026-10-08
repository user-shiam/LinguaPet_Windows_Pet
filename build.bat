@echo off
cd /d "%~dp0"
if not exist OfflineRuntime\python\python.exe (
  echo Run python offline\setup.py first to prepare the offline language pack.
  exit /b 1
)
dotnet publish LinguaPet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist-offline
if errorlevel 1 exit /b 1
echo Offline build is in dist-offline. Keep the whole folder together.
