@echo off
setlocal
pushd "%~dp0" || exit /b 1
"%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu /win32icon:gem.ico /win32manifest:app.manifest /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.IO.Compression.dll /resource:bank.zip,bank /resource:cover.jpg,cover /resource:credits.txt,credits /out:cg_gauntlet_audio_setup.exe Window.cs Install.cs GameInfo.cs SoundTable.cs Steam.cs Build.cs
set result=%errorlevel%
popd
exit /b %result%
