param([string]$OutName = "ForHoney.exe")
$ErrorActionPreference = "Stop"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$fx  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"

$outExe = Join-Path $dir $OutName
$iconFile = Join-Path $dir "ForHoney.ico"
$catAsset = Join-Path $dir "loader_cat.png"
$petDir = Join-Path $dir "pet_sprites"

if (-not (Test-Path $iconFile)) {
    & powershell -ExecutionPolicy Bypass -File (Join-Path $dir "make_icon.ps1")
}

$sources = @(
    (Join-Path $dir "Models.cs"),
    (Join-Path $dir "EnvLoader.cs"),
    (Join-Path $dir "StorageService.cs"),
    (Join-Path $dir "WindowBlurHelper.cs"),
    (Join-Path $dir "CalendarService.cs"),
    (Join-Path $dir "GoogleService.cs"),
    (Join-Path $dir "NotionService.cs"),
    (Join-Path $dir "KnowledgeBase.cs"),
    (Join-Path $dir "AiChatService.cs"),
    (Join-Path $dir "LolService.cs"),
    (Join-Path $dir "UiHelpers.cs"),
    (Join-Path $dir "CareToastWindow.cs"),
    (Join-Path $dir "NoteItService.cs"),
    (Join-Path $dir "NoteItWidgetWindow.cs"),
    (Join-Path $dir "PetWindow.cs"),
    (Join-Path $dir "UpdateService.cs"),
    (Join-Path $dir "UpdateWindow.cs"),
    (Join-Path $dir "MainWindow.cs"),
    (Join-Path $dir "MainWindow.Calendar.cs"),
    (Join-Path $dir "MainWindow.NoteIt.cs"),
    (Join-Path $dir "MainWindow.Pet.cs"),
    (Join-Path $dir "MainWindow.Chat.cs"),
    (Join-Path $dir "MainWindow.Lol.cs"),
    (Join-Path $dir "MainWindow.Notes.cs"),
    (Join-Path $dir "MainWindow.Settings.cs"),
    (Join-Path $dir "App.cs")
)

$petResources = @()
if (Test-Path $petDir) {
    Get-ChildItem $petDir -Filter "*.png" | ForEach-Object {
        $petResources += "/resource:$($_.FullName),pet_$($_.Name)"
    }
}

$args = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/codepage:65001",
    "/utf8output",
    "/win32icon:$iconFile",
    "/resource:$catAsset,loader_cat.png",
    "/out:$outExe",
    "/r:$wpf\PresentationFramework.dll",
    "/r:$wpf\PresentationCore.dll",
    "/r:$wpf\WindowsBase.dll",
    "/r:$fx\System.Xaml.dll",
    "/r:$fx\System.Net.Http.dll",
    "/r:$fx\System.Security.dll",
    "/r:$fx\System.Web.Extensions.dll",
    "/r:$fx\System.Windows.Forms.dll",
    "/r:$fx\System.Drawing.dll"
) + $petResources + $sources

Write-Host "Compilando $OutName..."
& $csc @args
if ($LASTEXITCODE -ne 0) {
    throw "Error de compilacion (codigo $LASTEXITCODE)"
}
$sha = (Get-FileHash -Algorithm SHA256 -Path $outExe).Hash.ToLowerInvariant()
Write-Host "Listo! Compilado exitosamente en: $outExe"
Write-Host "SHA-256: $sha"
