@echo off
rem SPDX-License-Identifier: GPL-3.0-only
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
 echo Missing x64 .NET Framework compiler.
 pause
 exit /b 1
)
"%CSC%" /nologo /target:winexe /platform:x64 /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:theme.css,theme.css /resource:labels.js,labels.js /out:PanelTheme.exe Skin.cs
if errorlevel 1 (
 echo Build failed.
 pause
 exit /b 1
)
echo Built PanelTheme.exe
