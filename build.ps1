$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& .\make-icon.ps1
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /target:winexe /out:numpad.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll Engine.cs App.cs Settings.cs Test.cs /r:System.Core.dll /win32icon:app.ico
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$p = Start-Process .\numpad.exe -ArgumentList '--test' -WorkingDirectory $PSScriptRoot -Wait -PassThru
Get-Content test-result.txt -Encoding UTF8
exit $p.ExitCode
