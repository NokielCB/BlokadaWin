@echo off
rem Buduje BlokadaWin.exe kompilatorem C# wbudowanym w Windows (.NET Framework 4.x)
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /optimize /out:BlokadaWin.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll BlokadaWin.cs
if errorlevel 1 (echo Blad kompilacji & pause & exit /b 1)
echo Gotowe: BlokadaWin.exe
