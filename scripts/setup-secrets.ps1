<#
.SYNOPSIS
    Populates the WebUI User Secrets store for local development.

.DESCRIPTION
    Reads the SQL Server SA password from .env and writes the four settings the
    app needs: the connection string, the JWT signing key, and the seed admin
    e-mail and password. Existing values are kept; only missing ones are filled,
    so re-running never rotates a password you are already using.

    Nothing written here goes into source control: .env is gitignored and User
    Secrets live outside the repository, under
    %APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json

.EXAMPLE
    ./scripts/setup-secrets.ps1
#>

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'WebUI'
$envFile = Join-Path $repoRoot '.env'

if (-not (Test-Path $envFile)) {
    Write-Error ".env not found. Copy .env.example to .env and set MSSQL_SA_PASSWORD first."
}

$saPassword = (Get-Content $envFile |
    Where-Object { $_ -match '^\s*MSSQL_SA_PASSWORD\s*=' } |
    Select-Object -First 1) -replace '^\s*MSSQL_SA_PASSWORD\s*=\s*', ''

if ([string]::IsNullOrWhiteSpace($saPassword)) {
    Write-Error "MSSQL_SA_PASSWORD is not set in .env."
}

# Read whatever is already stored so the script is idempotent.
$existing = @{}
$listed = & dotnet user-secrets list --project $project 2>&1

if ($LASTEXITCODE -eq 0) {
    foreach ($line in $listed) {
        if ("$line" -match '^(?<key>[^=]+?)\s*=\s*(?<value>.*)$') {
            $existing[$Matches.key.Trim()] = $Matches.value.Trim()
        }
    }
}

function Set-SecretIfMissing {
    param(
        [Parameter(Mandatory)][string] $Key,
        [Parameter(Mandatory)][string] $Value
    )

    if ($existing.ContainsKey($Key) -and -not [string]::IsNullOrWhiteSpace($existing[$Key])) {
        Write-Host "  kept    $Key" -ForegroundColor DarkGray
        return $existing[$Key]
    }

    & dotnet user-secrets set $Key $Value --project $project | Out-Null
    Write-Host "  set     $Key" -ForegroundColor Green

    return $Value
}

function New-RandomText {
    param([int] $ByteCount)

    # RandomNumberGenerator.Create() works on both Windows PowerShell 5.1
    # (.NET Framework) and PowerShell 7+; the static Fill() does not.
    $bytes = New-Object byte[] $ByteCount
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()

    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }

    # Base64 minus characters that are awkward to paste into a shell.
    return [Convert]::ToBase64String($bytes) -replace '[+/=]', ''
}

Write-Host "Configuring User Secrets for WebUI..." -ForegroundColor Cyan

$connectionString = "Server=localhost,1433;Database=MasaRezervasyon;User Id=sa;" +
    "Password=$saPassword;TrustServerCertificate=True;Encrypt=True"

Set-SecretIfMissing -Key 'ConnectionStrings:SqlServer' -Value $connectionString | Out-Null
Set-SecretIfMissing -Key 'Jwt:SigningKey' -Value (New-RandomText -ByteCount 48) | Out-Null
Set-SecretIfMissing -Key 'Seed:AdminEmail' -Value 'admin@masarezervasyon.local' | Out-Null

$adminEmail = (& dotnet user-secrets list --project $project |
    Where-Object { $_ -match '^Seed:AdminEmail\s*=' }) -replace '^Seed:AdminEmail\s*=\s*', ''
$adminPasswordExisted = $existing.ContainsKey('Seed:AdminPassword') `
    -and -not [string]::IsNullOrWhiteSpace($existing['Seed:AdminPassword'])

$adminPassword = Set-SecretIfMissing -Key 'Seed:AdminPassword' -Value ("Admin_" + (New-RandomText -ByteCount 9) + "!9")

Write-Host ""
Write-Host "Done. Stored keys:" -ForegroundColor Cyan
& dotnet user-secrets list --project $project |
    ForEach-Object { ($_ -split '=')[0].Trim() } |
    Where-Object { $_ } |
    Sort-Object |
    ForEach-Object { Write-Host "  $_" }

Write-Host ""
Write-Host "Administrator sign-in:" -ForegroundColor Cyan
Write-Host "  $adminEmail"
Write-Host "  $adminPassword"
if (-not $adminPasswordExisted) {
    Write-Host ""
    Write-Host "WARNING: a new administrator password was generated." -ForegroundColor Yellow
    Write-Host "The seeder only creates the administrator on an empty database, so if one" -ForegroundColor Yellow
    Write-Host "already exists it still has the OLD password and this new one will not work." -ForegroundColor Yellow
    Write-Host "Either set the password you used before:" -ForegroundColor Yellow
    Write-Host "  dotnet user-secrets set `"Seed:AdminPassword`" `"<old password>`" --project WebUI"
    Write-Host "or start from a clean database:" -ForegroundColor Yellow
    Write-Host "  docker compose down -v; docker compose up -d"
}

Write-Host ""
Write-Host "Now run from the repository root:  dotnet run --project WebUI" -ForegroundColor Yellow
Write-Host "(User Secrets only load when ASPNETCORE_ENVIRONMENT=Development, which" -ForegroundColor DarkGray
Write-Host " launchSettings.json sets when you run from the repository root.)" -ForegroundColor DarkGray
