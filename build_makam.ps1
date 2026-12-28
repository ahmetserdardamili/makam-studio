param([string]$OutputPath = 'Makam Studio.exe')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpf=Join-Path (Split-Path $csc) 'WPF'
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ "/out:$OutputPath" /win32icon:KomaStudioNext\assets\MakamStudio.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll "/reference:$wpf\PresentationCore.dll" "/reference:$wpf\WindowsBase.dll" /reference:Microsoft.Web.WebView2.Core.dll /reference:Microsoft.Web.WebView2.WinForms.dll KomaStudioNext\AppInfo.cs KomaStudioNext\StudioIntegrated.cs KomaStudioNext\ModernControls.cs KomaStudioNext\StudioTheme.cs KomaStudioNext\CleaningMethods.cs KomaStudioNext\BrandMark.cs KomaStudioNext\ModernShell.cs KomaStudioNext\KomaBridge.cs KomaStudioNext\RestorationLayout.cs KomaStudioNext\DownloadPage.cs KomaStudioNext\ResultArchive.cs KomaStudioNext\DesignTests.cs KomaStudioNext\Engine\StudioEngine.cs KomaStudioNext\Engine\SpectralAnalysis.cs KomaStudioNext\Engine\RestorationSettings.cs KomaStudioNext\Engine\MusicDsp.cs KomaStudioNext\Engine\OfflineTests.cs KomaStudioNext\Engine\ReviewWindows.cs KomaStudioNext\Engine\LocalAiAdapter.cs KomaStudioNext\MultiPreviewModern.cs
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

