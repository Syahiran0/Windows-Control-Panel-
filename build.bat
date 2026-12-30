@echo off
rem Builds the app with the C# compiler that is already part of Windows.
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The .NET Framework 4 compiler was not found.
  exit /b 1
)
if not exist out mkdir out
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Management.dll /win32icon:assets\app.ico /win32manifest:src\app.manifest /resource:src\phone.html,phone.html /resource:assets\icon.png,icon.png /resource:assets\icons.png,icons.png /resource:assets\icons.txt,icons.txt /resource:assets\app.ico,app.ico "/out:out\PC Control Panel.exe" src\*.cs
if errorlevel 1 exit /b 1
echo Built "out\PC Control Panel.exe"
