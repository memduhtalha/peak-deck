@echo off
rem Builds the program on first start with the C# compiler that ships with Windows (no install needed).
rem Baut das Programm beim ersten Start mit dem Compiler, der in Windows steckt.
setlocal
cd /d "%~dp0"
if exist PeakDeck.exe goto run
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set MD=%WINDIR%\System32\WinMetadata
"%FW%\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:PeakDeck.exe /win32icon:assets\peak.ico /resource:assets\face.png,face.png /resource:assets\face-down.png,face-down.png /resource:assets\dark.png,dark.png /resource:assets\dark-down.png,dark-down.png /resource:assets\carbon.png,carbon.png /resource:assets\carbon-down.png,carbon-down.png /resource:assets\walnut.png,walnut.png /resource:assets\walnut-down.png,walnut-down.png /resource:assets\gold.png,gold.png /resource:assets\gold-down.png,gold-down.png /resource:assets\piano.png,piano.png /resource:assets\piano-down.png,piano-down.png /resource:assets\pearl.png,pearl.png /resource:assets\pearl-down.png,pearl-down.png /resource:assets\red.png,red.png /resource:assets\red-down.png,red-down.png /resource:assets\letters.png,letters.png /resource:assets\glass.png,glass.png /resource:assets\mini-face.png,mini-face.png /resource:assets\mini-dark.png,mini-dark.png /resource:assets\mini-carbon.png,mini-carbon.png /resource:assets\mini-walnut.png,mini-walnut.png /resource:assets\mini-gold.png,mini-gold.png /resource:assets\mini-piano.png,mini-piano.png /resource:assets\mini-pearl.png,mini-pearl.png /resource:assets\mini-red.png,mini-red.png /resource:assets\mini-glass.png,mini-glass.png /resource:assets\shape-neon.zip,shape-neon.zip /resource:assets\shape-summit.zip,shape-summit.zip /resource:assets\shape-eagle.zip,shape-eagle.zip /resource:assets\shape-skyline.zip,shape-skyline.zip /resource:assets\grip.png,grip.png /resource:assets\logo-dots.png,logo-dots.png /resource:VERSION,version.txt ^
 /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" ^
 /r:"%FW%\WPF\UIAutomationClient.dll" /r:"%FW%\WPF\UIAutomationTypes.dll" /r:"%FW%\System.Xaml.dll" /r:System.Drawing.dll /r:"%FW%\System.IO.Compression.dll" /r:"%FW%\System.Runtime.dll" ^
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
