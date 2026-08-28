[CmdletBinding()]
param(
    [ValidateLength(32, 512)]
    [string]$SigningKey
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($SigningKey)) {
    $bytes = New-Object byte[] 48
    $randomNumberGenerator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $randomNumberGenerator.GetBytes($bytes)
        $SigningKey = -join ($bytes | ForEach-Object { $_.ToString('x2') })
    }
    finally {
        $randomNumberGenerator.Dispose()
    }
}

$projects = @(
    'backend/Crab.Api/Crab.Api.csproj',
    'backend/Crab.McpServer/Crab.McpServer.csproj'
)

foreach ($project in $projects) {
    & dotnet user-secrets set 'DemoAuth:SigningKey' $SigningKey --project $project
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to configure the local demo-auth secret for $project."
    }
}

Write-Host 'A shared local DemoAuth signing key is configured for Crab.Api and Crab.McpServer.'
Write-Host 'The key is stored only in .NET user-secrets and was not printed or written into the repository.'
