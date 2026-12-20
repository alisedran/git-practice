#requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'

Import-Module WebAdministration

$applicationSource = Join-Path $PSScriptRoot 'Application'
$applicationPath = 'C:\inetpub\PlantNursery'
$siteName = 'PlantNursery'
$poolName = 'PlantNursery'

if (-not (Test-Path (Join-Path $applicationSource 'web.config'))) {
    throw "Application files were not found in $applicationSource"
}

if (Test-Path "IIS:\Sites\$siteName") {
    throw "An IIS site named $siteName already exists; refusing to replace it."
}

$portConflict = Get-WebBinding -Protocol http |
    Where-Object { $_.bindingInformation -match ':8080:' }
if ($portConflict) {
    throw 'Port 8080 is already bound in IIS. Resolve the conflict before installing.'
}

if (-not (Test-Path $applicationPath)) {
    New-Item -Path $applicationPath -ItemType Directory -Force | Out-Null
}

Get-ChildItem -LiteralPath $applicationSource -Force |
    Copy-Item -Destination $applicationPath -Recurse -Force

if (-not (Test-Path "IIS:\AppPools\$poolName")) {
    New-WebAppPool -Name $poolName | Out-Null
}

Set-ItemProperty "IIS:\AppPools\$poolName" -Name managedRuntimeVersion -Value ''
Set-ItemProperty "IIS:\AppPools\$poolName" -Name processModel.identityType -Value 4

$acl = Get-Acl -LiteralPath $applicationPath
$rule = New-Object System.Security.AccessControl.FileSystemAccessRule(
    "IIS AppPool\$poolName",
    [System.Security.AccessControl.FileSystemRights]::ReadAndExecute,
    [System.Security.AccessControl.InheritanceFlags]::ContainerInherit -bor
        [System.Security.AccessControl.InheritanceFlags]::ObjectInherit,
    [System.Security.AccessControl.PropagationFlags]::None,
    [System.Security.AccessControl.AccessControlType]::Allow)
$acl.SetAccessRule($rule)
Set-Acl -LiteralPath $applicationPath -AclObject $acl

New-Website -Name $siteName -PhysicalPath $applicationPath `
    -ApplicationPool $poolName -Port 8080 | Out-Null

Write-Host "The site was created. Configure the database, then open http://localhost:8080."
