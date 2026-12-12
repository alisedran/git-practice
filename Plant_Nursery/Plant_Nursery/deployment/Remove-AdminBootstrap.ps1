#requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'

Import-Module WebAdministration

$webConfigPaths = @(
    'C:\inetpub\PlantNursery\web.config',
    (Join-Path $PSScriptRoot 'Application\web.config')
)

foreach ($webConfigPath in $webConfigPaths) {
    if (-not (Test-Path -LiteralPath $webConfigPath)) {
        throw "Could not find $webConfigPath"
    }

    $document = New-Object System.Xml.XmlDocument
    $document.PreserveWhitespace = $true
    $document.Load($webConfigPath)

    $environmentVariables = $document.SelectSingleNode(
        '/configuration/location/system.webServer/aspNetCore/environmentVariables')
    if ($null -ne $environmentVariables) {
        $bootstrapPassword = $environmentVariables.SelectSingleNode(
            "environmentVariable[@name='MASHTAL_ADMIN_PASSWORD']")
        if ($null -ne $bootstrapPassword) {
            $environmentVariables.RemoveChild($bootstrapPassword) | Out-Null
            if (-not $environmentVariables.HasChildNodes) {
                $environmentVariables.ParentNode.RemoveChild($environmentVariables) | Out-Null
            }
            $document.Save($webConfigPath)
        }
    }
}

Restart-WebAppPool -Name 'PlantNursery'

$credentialsPath = Join-Path $PSScriptRoot 'ADMIN-CREDENTIALS.txt'
if (Test-Path -LiteralPath $credentialsPath) {
    Remove-Item -LiteralPath $credentialsPath -Force
}

Write-Host 'The temporary bootstrap password was removed and the app pool restarted.'
