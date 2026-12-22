[CmdletBinding()]
param(
    [string]$RepoPath = (Split-Path -Parent $PSScriptRoot),
    [ValidateSet('Development','Production','Staging')][string]$Environment = 'Production'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $RepoPath).Path
$project = Join-Path $root 'src/JewelryStore.Web/JewelryStore.Web.csproj'
$assembly = Join-Path $root 'src/JewelryStore.Web/bin/Release/net10.0/JewelryStore.Web.dll'
if (-not (Test-Path -LiteralPath $project) -or -not (Test-Path -LiteralPath $assembly)) {
    throw 'Build the updated project in Release before running this command.'
}
Write-Host 'One-time setup for the FIRST manager in the configured database. No schema changes.'
Write-Host "Target environment: $Environment. Verify DefaultConnection and the target database before proceeding."
Write-Host 'Existing managers are never overwritten. Do not use this command for recovery or routine account creation.'
if ((Read-Host 'Type CREATE to confirm the configured target database') -cne 'CREATE') { Write-Host 'Cancelled.'; return }
$variables = @('JEWELRY_BOOTSTRAP_MANAGER_ID','JEWELRY_BOOTSTRAP_MANAGER_NAME','JEWELRY_BOOTSTRAP_MANAGER_USERNAME','JEWELRY_BOOTSTRAP_MANAGER_PASSWORD','ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT')
$old = @{}
foreach ($name in $variables) { $old[$name] = [Environment]::GetEnvironmentVariable($name, 'Process') }
$secret = $null
$pointer = [IntPtr]::Zero
Push-Location $root
try {
    $env:JEWELRY_BOOTSTRAP_MANAGER_ID = Read-Host 'Manager employee code (e.g. QL001)'
    $env:JEWELRY_BOOTSTRAP_MANAGER_NAME = Read-Host 'Manager full name'
    $env:JEWELRY_BOOTSTRAP_MANAGER_USERNAME = Read-Host 'Manager username'
    $secret = Read-Host 'Manager initial password (6-128 characters; recommend 12 or more)' -AsSecureString
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
    $env:JEWELRY_BOOTSTRAP_MANAGER_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    $pointer = [IntPtr]::Zero
    $secret.Dispose(); $secret = $null
    $env:ASPNETCORE_ENVIRONMENT = $Environment
    $env:DOTNET_ENVIRONMENT = $Environment
    & dotnet run --project $project -c Release --no-build --no-launch-profile -- --bootstrap-manager
    if ($LASTEXITCODE -ne 0) { throw 'Manager setup failed. Verify schema, database and existing accounts.' }
}
finally {
    if ($pointer -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
    if ($null -ne $secret) { $secret.Dispose() }
    foreach ($name in $variables) { [Environment]::SetEnvironmentVariable($name, $old[$name], 'Process') }
    Pop-Location
}
