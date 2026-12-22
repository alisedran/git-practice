$ErrorActionPreference = "Stop"

$projectPath = Join-Path $PSScriptRoot "Plant_Nursery\Plant_Nursery.csproj"
$publishDir = Join-Path ([System.IO.Path]::GetTempPath()) ("Mashtal-Publish-" + [guid]::NewGuid().ToString("N"))
$zipFile = Join-Path ([Environment]::GetFolderPath("DesktopDirectory")) ("Mashtal_Nursery_Deploy_" + (Get-Date -Format "yyyyMMdd_HHmmss") + ".zip")

if (Test-Path -LiteralPath $zipFile) {
    throw "The deployment archive already exists: $zipFile"
}

New-Item -ItemType Directory -Path $publishDir -ErrorAction Stop | Out-Null
try {
    Write-Host "1. Publishing ASP.NET Core project (Release)..." -ForegroundColor Cyan
    dotnet publish $projectPath -c Release --no-restore -o $publishDir
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE."
    }

    Write-Host "2. Checking for server-sensitive files..." -ForegroundColor Cyan
    $sensitiveFiles = Get-ChildItem -LiteralPath $publishDir -Recurse -File |
        Where-Object { $_.Name -like "appsettings*.json" -or $_.Name -eq "web.config" -or $_.Name -like "*.publishsettings" }
    if ($sensitiveFiles) {
        throw "The publish output contains server-sensitive configuration files."
    }

    Write-Host "3. Creating nursery deployment archive..." -ForegroundColor Cyan
    Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zipFile
}
finally {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}

Write-Host "Done! Ready to upload: $zipFile" -ForegroundColor Green
