# Run in Windows PowerShell from the root of the GitHub checkout.
$ErrorActionPreference="Stop"
Set-Location -LiteralPath $PSScriptRoot
$src="CCZU-Auto-Login-GitHub\src"
$csc=Join-Path $env:windir Microsoft.NET\Framework64\v4.0.30319\csc.exe
$out=Join-Path $PSScriptRoot dist
New-Item -ItemType Directory -Force $out | Out-Null
Add-Type -AssemblyName System.Drawing
$bitmap=New-Object System.Drawing.Bitmap(64,64)
$gfx=[System.Drawing.Graphics]::FromImage($bitmap)
$gfx.SmoothingMode="AntiAlias"
$fill=New-Object Drawing.SolidBrush([Drawing.Color]::FromArgb(16,92,202))
$gfx.FillEllipse($fill,1,1,62,62)
$pen=[Drawing.Pen]::new([Drawing.Color]::White,4)
$pen.StartCap=$pen.EndCap=[Drawing.Drawing2D.LineCap]::Round
foreach($r in 10,18,26){$gfx.DrawArc($pen,(32-$r),(46-$r),(2*$r),(2*$r),227,86)}
$gfx.FillEllipse([Drawing.Brushes]::White,29,43,6,6)
$icon=[Drawing.Icon]::FromHandle($bitmap.GetHicon())
$stream=[IO.File]::Create("$out\app.ico")
try {$icon.Save($stream)} finally {$stream.Dispose();$icon.Dispose();$pen.Dispose();$fill.Dispose();$gfx.Dispose();$bitmap.Dispose()}
$flags=@("/nologo","/optimize+","/target:winexe","/win32icon:$out\app.ico","/r:System.Windows.Forms.dll","/r:System.Drawing.dll")
& $csc @flags /r:System.Web.Extensions.dll /r:System.Security.dll "/out:$out\CCZUAutoLogin.exe" "$src\Portal.cs" "$src\Tray.cs" "$src\Settings.cs" "$src\ConnectionNotice.cs" "$src\Campus.cs"
if($LASTEXITCODE){throw "Tray app build failed"}
& $csc @flags /r:Microsoft.CSharp.dll "/resource:$out\CCZUAutoLogin.exe,CCZUAutoLogin.exe" "/out:$out\CCZU-Setup.exe" WindowsSetup.cs
if($LASTEXITCODE){throw "Setup build failed"}
$p=Start-Process -FilePath "$out\CCZU-Setup.exe" -ArgumentList "--check-package" -WindowStyle Hidden -Wait -PassThru
if($p.ExitCode){throw "Package check failed"}
Write-Host "Built and checked dist\CCZU-Setup.exe"
