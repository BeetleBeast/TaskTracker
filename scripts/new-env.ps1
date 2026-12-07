#requires -Version 7
<#
Writes .env for docker-compose.yml. An existing .env is left alone: SQL Server keeps the password
it was first started with, so a new one would lock the app out of its own database.
#>
$ErrorActionPreference = 'Stop'

$envFile = Join-Path (Split-Path $PSScriptRoot) '.env'
if (Test-Path $envFile) {
    "Left $envFile as it is."
    return
}

# Letters and digits only: ';' would break the connection string and '$' Compose's substitution.
$classes = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz', '0123456789'
$all = -join $classes
do {
    $password = -join (1..32 | ForEach-Object { $all[[Security.Cryptography.RandomNumberGenerator]::GetInt32($all.Length)] })
} until ($password -cmatch '[A-Z]' -and $password -cmatch '[a-z]' -and $password -match '\d')

$suffix = (tailscale status --json | ConvertFrom-Json).MagicDNSSuffix
if (-not $suffix) { throw 'Tailscale gave no tailnet name. Is it signed in, with MagicDNS on?' }

# The container is Linux, so it gets the IANA name (Europe/Brussels) of this PC's time zone.
$zone = (Get-TimeZone).Id
$iana = $null
if ([TimeZoneInfo]::TryConvertWindowsIdToIanaId($zone, [ref]$iana)) { $zone = $iana }

Set-Content $envFile @(
    "MSSQL_SA_PASSWORD=$password"
    "APP_HOST=tasks.$suffix"
    "TIME_ZONE=$zone"
)
"Wrote $envFile."
