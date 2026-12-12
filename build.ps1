# Baut PptTimer.exe mit dem in Windows enthaltenen C#-Compiler (kein SDK noetig).
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
Set-Location $PSScriptRoot
if (-not (Test-Path .\PptTimer.ico)) { & powershell -NoProfile -ExecutionPolicy Bypass -File .\make-icon.ps1 }
& $csc /nologo /target:winexe /optimize /win32icon:PptTimer.ico /out:PptTimer.exe `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll AssemblyInfo.cs PptTimer.cs MainForm.cs Ui.cs Ppt.cs
if ($LASTEXITCODE -eq 0) { "OK: PptTimer.exe" } else { "Build fehlgeschlagen" }
