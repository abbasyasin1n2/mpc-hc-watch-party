@echo off
rem Uses the C# compiler that ships with Windows, so there is nothing to install.
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /warnaserror /optimize
if not exist bin mkdir bin
%CSC% /target:winexe /out:bin\mpc-hc-watch-party.exe src\*.cs || exit /b 1
%CSC% /out:bin\tests.exe tests\*.cs src\Party.cs || exit /b 1
bin\tests.exe
