@echo off
rem Builds the program on first start with the C# compiler that ships with Windows (no install needed).
rem Baut das Programm beim ersten Start mit dem Compiler, der in Windows steckt.
setlocal
cd /d "%~dp0"
if exist PeakDeck.exe goto run
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set MD=%WINDIR%\System32\WinMetadata
"%FW%\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:PeakDeck.exe /win32icon:assets\peak.ico /win32manifest:assets\peak.manifest /resource:assets\remote.html,remote.html /resource:assets\earth.bin,earth.bin /resource:assets\letters.png,letters.png /resource:assets\glass.png,glass.png /resource:assets\letters-din.png,letters-din.png /resource:assets\glass-din.png,glass-din.png /resource:assets\mini-glass.png,mini-glass.png /resource:assets\grip.png,grip.png /resource:assets\logo-dots.png,logo-dots.png @assets\pictures.rsp /resource:VERSION,version.txt ^
 /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" ^
 /r:"%FW%\WPF\UIAutomationClient.dll" /r:"%FW%\WPF\UIAutomationTypes.dll" /r:"%FW%\System.Xaml.dll" /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:"%FW%\System.IO.Compression.dll" /r:"%FW%\System.Runtime.dll" ^
 /r:"%FW%\System.Runtime.WindowsRuntime.dll" /r:"%FW%\System.Runtime.InteropServices.WindowsRuntime.dll" ^
 /r:"%MD%\Windows.Foundation.winmd" /r:"%MD%\Windows.Media.winmd" /r:"%MD%\Windows.Storage.winmd" ^
 src\*.cs
if errorlevel 1 (
  echo.
  echo Build failed / Bauen fehlgeschlagen.
  pause
  exit /b 1
)
:run
if "%~1"=="build" exit /b 0
start "" PeakDeck.exe
