$ErrorActionPreference = "Stop"

$projectPath = "Plant_Nursery/Plant_Nursery/Plant_Nursery.csproj"
$publishDir  = "./publish"
$zipFile     = "./Mashtal_Deploy.zip"

Write-Host "1. Cleaning previous publish folder and zip..." -ForegroundColor Cyan
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
if (Test-Path $zipFile)    { Remove-Item $zipFile -Force }

Write-Host "2. Publishing ASP.NET Core project (Release)..." -ForegroundColor Cyan
dotnet publish $projectPath -c Release -o $publishDir

Write-Host "3. Removing server-sensitive config files..." -ForegroundColor Cyan
Get-ChildItem -Path $publishDir -Filter "appsettings*.json" | Remove-Item -Force
if (Test-Path "$publishDir/web.config") { Remove-Item "$publishDir/web.config" -Force }
if (Test-Path "$publishDir/logs")       { Remove-Item "$publishDir/logs" -Recurse -Force }

Write-Host "4. Creating Mashtal_Deploy.zip..." -ForegroundColor Cyan
Compress-Archive -Path "$publishDir/*" -DestinationPath $zipFile -Force

Write-Host "5. Cleaning temporary publish folder..." -ForegroundColor Cyan
Remove-Item $publishDir -Recurse -Force

Write-Host "Done! Ready to upload: $zipFile" -ForegroundColor Green
