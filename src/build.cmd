@echo off
rem Builds Langue.exe with the C# compiler that ships with Windows (.NET Framework 4).
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize /platform:x64 /out:Langue.exe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll Langue.cs
