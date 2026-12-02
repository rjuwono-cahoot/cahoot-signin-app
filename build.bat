@echo off
rem Builds CahootSignIn.exe with the C# compiler included in Windows (.NET Framework 4.x)
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
cd /d "%~dp0"
"%CSC%" /nologo /target:winexe /optimize+ /out:CahootSignIn.exe /win32icon:app.ico /resource:logo.png,logo.png /resource:app.ico,app.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll CahootSignIn.cs Dashboard.cs
if errorlevel 1 (echo Build failed. & pause & exit /b 1)
echo Built CahootSignIn.exe
pause
