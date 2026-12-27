@echo off
setlocal
dotnet build Runtime\HacknetTabComplete.csproj -c Release
if errorlevel 1 exit /b 1
dotnet publish Patcher\HacknetTabCompletePatcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=true -p:EnableCompressionInSingleFile=true -o publish
if errorlevel 1 exit /b 1
copy /Y apply.bat publish\ >nul
copy /Y restore.bat publish\ >nul
echo Build complete: publish\
endlocal
