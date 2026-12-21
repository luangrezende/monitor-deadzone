@echo off
rem Builds, installs to %LOCALAPPDATA%\Programs\MonitorDeadzone and opens the app.
rem The running copy is only closed after a successful build.
setlocal
set "ROOT=%~dp0"
set "STAGE=%ROOT%artifacts\publish"
set "INSTALL=%LOCALAPPDATA%\Programs\MonitorDeadzone"

dotnet publish "%ROOT%src\MonitorDeadzone\MonitorDeadzone.csproj" -c Release -o "%STAGE%" -p:PublishSingleFile=true -p:DebugType=none --nologo -v q
if errorlevel 1 (
  echo Build failed; the installed app was left as it is.
  exit /b 1
)

taskkill /im MonitorDeadzone.exe /f >nul 2>&1
if not exist "%INSTALL%" mkdir "%INSTALL%"
rem The killed process can hold the file for a moment; retry the copy for up to 10 s.
for /l %%i in (1,1,20) do (
  copy /y "%STAGE%\MonitorDeadzone.exe" "%INSTALL%\MonitorDeadzone.exe" >nul 2>&1 && goto :installed
  ping -n 1 -w 500 127.0.0.1 >nul
)
echo Could not replace %INSTALL%\MonitorDeadzone.exe
exit /b 1
:installed
start "" "%INSTALL%\MonitorDeadzone.exe" %*
