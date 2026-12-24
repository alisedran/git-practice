param(
    [string]$DestinationPath
)

$ErrorActionPreference = "Stop"

$projectPath = Join-Path $PSScriptRoot "FleetRental\FleetRental.csproj"
$desktop = [Environment]::GetFolderPath("Desktop")
$zipFile = if ($DestinationPath) { $DestinationPath } else { Join-Path $desktop "FleetRental_Deploy.zip" }
$publishDir = Join-Path ([System.IO.Path]::GetTempPath()) ("FleetRental-publish-" + [guid]::NewGuid().ToString("N"))

if (Test-Path -LiteralPath $zipFile) {
    throw "The deployment archive already exists: $zipFile"
}

try {
    New-Item -ItemType Directory -Path $publishDir | Out-Null
    $assetsFile = Join-Path $PSScriptRoot "FleetRental\obj\project.assets.json"
    if (-not (Test-Path -LiteralPath $assetsFile)) {
        Write-Host "Restoring missing project dependencies..." -ForegroundColor Cyan
        dotnet restore $projectPath
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet restore failed with exit code $LASTEXITCODE."
        }
    }
    Write-Host "Publishing ASP.NET Core project (Release)..." -ForegroundColor Cyan
    dotnet publish $projectPath -c Release --no-restore -o $publishDir
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE."
    }

    Get-ChildItem -LiteralPath $publishDir -Filter "appsettings*.json" -File | Remove-Item -Force
    $webConfig = Join-Path $publishDir "web.config"
    if (Test-Path -LiteralPath $webConfig) { Remove-Item -LiteralPath $webConfig -Force }
    $logs = Join-Path $publishDir "logs"
    if (Test-Path -LiteralPath $logs) { Remove-Item -LiteralPath $logs -Recurse -Force }

    Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zipFile
    Write-Host "Deployment archive created: $zipFile" -ForegroundColor Green
}
finally {
    if (Test-Path -LiteralPath $publishDir) {
        Remove-Item -LiteralPath $publishDir -Recurse -Force
    }
}
