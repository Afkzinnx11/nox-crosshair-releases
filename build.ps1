$ErrorActionPreference = 'Stop'

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$SrcDir = Join-Path $Root 'src'
$ToolsDir = Join-Path $Root 'tools'
$AssetsDir = Join-Path $Root 'assets'
$IconPath = Join-Path $AssetsDir 'nox_icon.ico'
$ManifestPath = Join-Path $AssetsDir 'app.manifest'
$Csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path $Csc)) {
    throw "Compilador nao encontrado em $Csc"
}

if (-not (Test-Path $ManifestPath)) {
    throw "Manifesto nao encontrado em $ManifestPath"
}

if (-not (Test-Path $IconPath)) {
    Write-Host 'Gerando icone...'
    & (Join-Path $ToolsDir 'generate_icon.ps1')
}

$Sources = @(
    (Join-Path $SrcDir 'AppBranding.cs'),
    (Join-Path $SrcDir 'NativeMethods.cs'),
    (Join-Path $SrcDir 'Models.cs'),
    (Join-Path $SrcDir 'CrosshairRenderer.cs'),
    (Join-Path $SrcDir 'CustomControls.cs'),
    (Join-Path $SrcDir 'ToastForm.cs'),
    (Join-Path $SrcDir 'OverlayForm.cs'),
    (Join-Path $SrcDir 'ShareCodeDialog.cs'),
    (Join-Path $SrcDir 'EditorWallpaper.cs'),
    (Join-Path $SrcDir 'EditorForm.cs'),
    (Join-Path $SrcDir 'ReleaseUpdater.cs'),
    (Join-Path $SrcDir 'Program.cs')
)

$Refs = @(
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
)

$Resources = @(
    "/resource:$(Join-Path $AssetsDir 'preview_night.jpg'),NOXCrosshairPro.preview_night.jpg",
    "/resource:$(Join-Path $AssetsDir 'preview_sky.jpg'),NOXCrosshairPro.preview_sky.jpg",
    "/resource:$(Join-Path $AssetsDir 'preview_forest.jpg'),NOXCrosshairPro.preview_forest.jpg",
    "/resource:$(Join-Path $AssetsDir 'preview_urban.jpg'),NOXCrosshairPro.preview_urban.jpg",
    "/resource:$(Join-Path $AssetsDir 'nox_wallpaper.jpg'),NOXCrosshairPro.nox_wallpaper.jpg",
    "/resource:$(Join-Path $AssetsDir 'update-public.xml'),NOXCrosshairPro.update-public.xml"
)

$OutExe = Join-Path $Root 'NOXCrosshairPro.exe'
Write-Host "Compilando NOX Crosshair Pro -> $OutExe"
& $Csc /nologo /target:winexe /optimize+ /debug- "/win32manifest:$ManifestPath" "/win32icon:$IconPath" /out:$OutExe $Refs $Resources $Sources
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar NOXCrosshairPro.exe" }

Write-Host 'BUILD_SUCCESS'
Get-Item $OutExe | Select-Object FullName, Length | Format-Table -AutoSize
