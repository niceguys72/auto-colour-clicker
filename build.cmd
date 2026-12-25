@echo off
cd /d "%~dp0"
if not exist bin mkdir bin
set "compiler=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%compiler%" /nologo /unsafe /optimize /out:bin\Tests.exe Tests.cs Scanner.cs || exit /b 1
bin\Tests.exe || exit /b 1
if exist App.cs "%compiler%" /nologo /unsafe /optimize /target:winexe /out:bin\AutoColourClicker.exe App.cs Scanner.cs Desktop.cs
