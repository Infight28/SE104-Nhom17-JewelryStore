[CmdletBinding()]
param([string]$RepoPath = (Split-Path -Parent $PSScriptRoot))

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path -LiteralPath $RepoPath).Path
$project = Join-Path $repoRoot 'src/JewelryStore.Web/JewelryStore.Web.csproj'
$assembly = Join-Path $repoRoot 'src/JewelryStore.Web/bin/Release/net10.0/JewelryStore.Web.dll'
if (-not (Test-Path -LiteralPath $project) -or -not (Test-Path -LiteralPath $assembly)) {
    throw 'Run VERIFY_AUTH_FIX.ps1 successfully before creating the test accounts.'
}

$accounts = @(
    @{ Username = 'ql_demo'; Variable = 'JEWELRY_SETUP_MANAGER_PASSWORD' },
    @{ Username = 'ban_demo'; Variable = 'JEWELRY_SETUP_SALES_PASSWORD' },
    @{ Username = 'kho_demo'; Variable = 'JEWELRY_SETUP_WAREHOUSE_PASSWORD' }
)
$names = @($accounts | ForEach-Object { $_.Variable }) + @('ASPNETCORE_ENVIRONMENT', 'DOTNET_ENVIRONMENT')
$previous = @{}
foreach ($name in $names) { $previous[$name] = [Environment]::GetEnvironmentVariable($name, 'Process') }

Write-Host 'Create 3 Development accounts in the configured application database.'
Write-Host 'Existing matching accounts keep their current password, status and permissions.'
Write-Host 'Choose passwords of 6-128 characters. Passwords are not printed or saved in the script.'
Push-Location $repoRoot
try {
    foreach ($account in $accounts) {
        $secret = Read-Host -Prompt "Password for $($account.Username)" -AsSecureString
        $pointer = [IntPtr]::Zero
        try {
            $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
            [Environment]::SetEnvironmentVariable(
                $account.Variable, [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer), 'Process')
        }
        finally {
            if ($pointer -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
            if ($null -ne $secret) { $secret.Dispose() }
        }
    }
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:DOTNET_ENVIRONMENT = 'Development'
    & dotnet run --project $project --no-build -c Release --no-launch-profile -- --SetupAuthAccounts true
    if ($LASTEXITCODE -ne 0) { throw 'Account setup failed. Review the message above; do not change the schema.' }
}
finally {
    foreach ($name in $names) { [Environment]::SetEnvironmentVariable($name, $previous[$name], 'Process') }
    Pop-Location
}
