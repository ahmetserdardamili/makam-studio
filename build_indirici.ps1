param([string]$OutputPath = 'MakamStudioIndirici.exe')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /codepage:65001 /target:winexe /platform:anycpu /optimize+ "/out:$OutputPath" /win32icon:KomaStudioNext\assets\MakamStudio.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll Indirici\Indirici.cs KomaStudioNext\ModernControls.cs KomaStudioNext\StudioTheme.cs
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
