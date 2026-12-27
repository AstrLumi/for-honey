param(
    [switch]$Desactivar
)

$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $dir "ForHoney.exe"
$regPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
$appName = "ForHoney"

if ($Desactivar) {
    Remove-ItemProperty -Path $regPath -Name $appName -ErrorAction SilentlyContinue
    Remove-ItemProperty -Path $regPath -Name "MiAmorApp" -ErrorAction SilentlyContinue
    Write-Host "Inicio automatico DESACTIVADO."
} else {
    if (-not (Test-Path $exe)) {
        Write-Error "No se encontro $exe. Ejecuta build.ps1 primero."
        exit 1
    }
    Remove-ItemProperty -Path $regPath -Name "MiAmorApp" -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $regPath -Name $appName -Value "`"$exe`""
    Write-Host "Inicio automatico ACTIVADO! For honey se abrira cada vez que reinicies Windows."
}
