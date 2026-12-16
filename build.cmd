@echo off
setlocal
set "DIR=%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Could not find the .NET Framework C# compiler ^(csc.exe^).
  echo This compiler comes with Windows.
  exit /b 1
)

"%CSC%" -nologo -target:winexe -platform:anycpu -optimize+ -codepage:65001 ^
  -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll ^
  -win32manifest:"%DIR%app.manifest" -win32icon:"%DIR%assets\app.ico" ^
  -out:"%DIR%FolderSizeExplorer.exe" ^
  "%DIR%src\*.cs"
if errorlevel 1 exit /b 1

copy /y "%DIR%app.config" "%DIR%FolderSizeExplorer.exe.config" >nul
if errorlevel 1 exit /b 1
echo Built "%DIR%FolderSizeExplorer.exe"
exit /b 0
