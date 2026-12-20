param([switch]$DesktopCheck,[switch]$Stage)
$ErrorActionPreference="Stop"
Set-Location -LiteralPath $PSScriptRoot
$fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$target=Join-Path (Split-Path -Parent $PSScriptRoot) 'OrangeDesk.exe'
Add-Type -AssemblyName System.Drawing
$bitmap=New-Object System.Drawing.Bitmap 64,64
$g=[System.Drawing.Graphics]::FromImage($bitmap)
$g.SmoothingMode='AntiAlias'
$g.FillEllipse([System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(205,94,51)),3,10,58,53)
$g.FillEllipse([System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(240,147,75)),6,10,52,48)
$g.TranslateTransform(31,8)
$g.RotateTransform(-16)
$g.FillEllipse([System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(103,124,69)),0,-4,24,10)
$g.ResetTransform()
$pen=[System.Drawing.Pen]::new([System.Drawing.Color]::FloralWhite,6)
$pen.StartCap='Round'
$pen.EndCap='Round'
$pen.LineJoin='Round'
$g.DrawLines($pen,[System.Drawing.Point[]]@([Drawing.Point]::new(18,36),[Drawing.Point]::new(28,45),[Drawing.Point]::new(46,26)))
$g.Dispose()
$stream=[IO.File]::Create((Join-Path $PSScriptRoot 'orange.ico'))
[Drawing.Icon]::FromHandle($bitmap.GetHicon()).Save($stream)
$stream.Dispose()
$bitmap.Dispose()
$flags=@()
if ($Stage) { $target=Join-Path $PSScriptRoot 'staged.exe' }
if ($DesktopCheck) {
  $target=Join-Path $PSScriptRoot 'DesktopCheck.exe'
  $flags=@('/define:DESKTOP_CHECK')
}
& "$fw\csc.exe" /nologo @flags /target:winexe /optimize+ /codepage:65001 "/out:$target" /win32icon:orange.ico /win32manifest:app.manifest /resource:orange.ico /resource:morning.png /resource:main.xaml "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll *.cs
if($LASTEXITCODE){exit $LASTEXITCODE}
Get-Item -LiteralPath $target | Select-Object FullName,Length
