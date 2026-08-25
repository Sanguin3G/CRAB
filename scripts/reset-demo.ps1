[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [switch]$ConfirmDemoReset,

    [Parameter(Mandatory)]
    [ValidateSet('Development')]
    [string]$EnvironmentName
)

$ErrorActionPreference = 'Stop'

if (-not $ConfirmDemoReset) {
    throw 'Pass -ConfirmDemoReset to remove mutable demo productivity state.'
}

if ($EnvironmentName -ne 'Development') {
    throw 'Demo reset is permitted only with -EnvironmentName Development.'
}

Write-Host 'CRAB demo reset'
Write-Host 'Removing mutable CRAB demo productivity state for rm-demo-01 only.'
Write-Host 'Knowledge documents, vectors, CRM seed data, audit history, and Mailpit inbox are preserved.'

$sql = @'
DELETE FROM rm_reminders WHERE "OwnerId" = 'rm-demo-01';
DELETE FROM approved_email_actions WHERE "CustomerId" = 'CUS-001';
'@

docker compose exec -T postgres psql -U crab_app -d crab_ai -v ON_ERROR_STOP=1 -c $sql
if ($LASTEXITCODE -ne 0) {
    throw 'Demo reset did not complete.'
}

Write-Host 'CRAB demo reset complete.'
