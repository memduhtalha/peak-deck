@echo off
rem Builds the program and packs the portable version: dist\PEAK-<VERSION>-portable.zip
setlocal
cd /d "%~dp0.."
set /p V=<VERSION
rem a running program can be renamed; the next start cleans up
if exist PeakDeck.exe ren PeakDeck.exe PeakDeck.old%RANDOM%.exe
call ".\Start.bat" build || exit /b 1
set T=%TEMP%\peak-pack-%RANDOM%
mkdir "%T%\PEAK" || exit /b 1
copy /y PeakDeck.exe "%T%\PEAK" >nul
copy /y VERSION "%T%\PEAK" >nul
copy /y LICENSE "%T%\PEAK" >nul
copy /y LICENSE-DESIGN.md "%T%\PEAK" >nul
copy /y NAME.md "%T%\PEAK" >nul
copy /y tools\portable\*.txt "%T%\PEAK" >nul
if not exist dist mkdir dist
powershell -NoProfile -Command "Add-Type -A System.IO.Compression.FileSystem; $z = '%CD%\dist\PEAK-%V%-portable.zip'; if (Test-Path $z) { Remove-Item $z }; $a = [IO.Compression.ZipFile]::Open($z, 'Create'); Get-ChildItem '%T%\PEAK' | ForEach-Object { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($a, $_.FullName, 'PEAK/' + $_.Name) }; $a.Dispose()"
rmdir /s /q "%T%"
echo dist\PEAK-%V%-portable.zip
