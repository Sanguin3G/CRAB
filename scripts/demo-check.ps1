[CmdletBinding()]
param(
    [switch]$LiveAi
)

$ErrorActionPreference = 'Stop'
$script:Failures = 0

function Write-Result {
    param(
        [string]$Name,
        [bool]$Passed,
        [string]$Detail
    )

    $marker = if ($Passed) { '[PASS]' } else { '[FAIL]' }
    Write-Host "$marker $Name - $Detail"
    if (-not $Passed) {
        $script:Failures++
    }
}

function Test-HttpEndpoint {
    param([string]$Uri)

    try {
        $response = Invoke-WebRequest -Uri $Uri -TimeoutSec 5 -UseBasicParsing
        return $response.StatusCode -ge 200 -and $response.StatusCode -lt 300
    }
    catch {
        return $false
    }
}

function Get-JsonEndpoint {
    param([string]$Uri, [hashtable]$Headers = @{})

    try {
        return Invoke-RestMethod -Uri $Uri -Headers $Headers -TimeoutSec 5
    }
    catch {
        return $null
    }
}

Write-Host 'CRAB Demo Readiness'
Write-Host ''

$composeServices = @()
try {
    $composeServices = @(docker compose ps --format json | ConvertFrom-Json)
}
catch {
    Write-Result 'Docker Compose' $false 'Could not inspect local Docker services.'
}

foreach ($serviceName in @('postgres', 'mailpit')) {
    $service = $composeServices | Where-Object { $_.Service -eq $serviceName } | Select-Object -First 1
    $healthy = $null -ne $service -and $service.State -eq 'running' -and $service.Health -eq 'healthy'
    Write-Result "Docker $serviceName" $healthy $(if ($healthy) { 'healthy' } else { 'not healthy' })
}

$postgresReady = $false
try {
    $knowledgeCounts = docker compose exec -T postgres psql -U crab_app -d crab_ai -Atqc "SELECT (SELECT COUNT(*) FROM knowledge_documents), (SELECT COUNT(*) FROM knowledge_chunks), (SELECT COUNT(*) FROM pg_extension WHERE extname = 'vector');"
    $values = $knowledgeCounts.Trim().Split('|')
    $postgresReady = $values.Count -eq 3 -and [int]$values[0] -gt 0 -and [int]$values[1] -gt 0 -and [int]$values[2] -eq 1
    Write-Result 'Knowledge store' $postgresReady $(if ($postgresReady) { "documents=$($values[0]), chunks=$($values[1]), pgvector=enabled" } else { 'knowledge corpus or pgvector is unavailable' })
}
catch {
    Write-Result 'Knowledge store' $false 'Could not query the Docker PostgreSQL knowledge store.'
}

$mailpitSmtp = Test-NetConnection -ComputerName '127.0.0.1' -Port 1025 -InformationLevel Quiet -WarningAction SilentlyContinue
Write-Result 'Mailpit SMTP' $mailpitSmtp $(if ($mailpitSmtp) { '127.0.0.1:1025 reachable' } else { '127.0.0.1:1025 unavailable' })
$mailpitUi = Test-HttpEndpoint 'http://127.0.0.1:8025'
Write-Result 'Mailpit UI' $mailpitUi $(if ($mailpitUi) { 'reachable' } else { 'unavailable' })

$mockCrmHealthy = Test-HttpEndpoint 'http://localhost:5301/health'
Write-Result 'Mock CRM' $mockCrmHealthy $(if ($mockCrmHealthy) { 'healthy' } else { 'unavailable' })
$mcpServerHealthy = Test-HttpEndpoint 'http://localhost:7401/health'
Write-Result 'CRM MCP server' $mcpServerHealthy $(if ($mcpServerHealthy) { 'healthy' } else { 'unavailable' })
$apiHealthy = Test-HttpEndpoint 'http://localhost:5101/health'
Write-Result 'CRAB API' $apiHealthy $(if ($apiHealthy) { 'healthy' } else { 'unavailable' })

$apiBaseUri = 'https://localhost:7101'
$apiHeaders = @{}
try {
    $demoLogin = Invoke-RestMethod -Method Post -Uri "$apiBaseUri/api/auth/login" -ContentType 'application/json' -Body '{"username":"rm-demo","password":"crab-rm-2026"}' -TimeoutSec 5
    $apiHeaders = @{ Authorization = "Bearer $($demoLogin.token)" }
}
catch {
    Write-Result 'Demo API authentication' $false 'Relationship Manager demo sign-in is unavailable.'
}

$mcpStatus = Get-JsonEndpoint "$apiBaseUri/api/mcp/status" $apiHeaders
$mcpReady = $null -ne $mcpStatus -and $mcpStatus.available -eq $true -and $mcpStatus.discoveredToolCount -ge 5
Write-Result 'MCP CRM tool discovery' $mcpReady $(if ($mcpReady) { "$($mcpStatus.discoveredToolCount) tools discovered" } else { 'expected five CRM tools are not available through MCP' })

$customer = Get-JsonEndpoint "$apiBaseUri/api/customers/CUS-001" $apiHeaders
$customerReady = $null -ne $customer -and $customer.id -eq 'CUS-001'
Write-Result 'Demo customer CUS-001' $customerReady $(if ($customerReady) { 'available' } else { 'unavailable' })

$latestReportPath = Join-Path $PSScriptRoot '..\artifacts\evaluation\latest.json'
$latestReportPath = [IO.Path]::GetFullPath($latestReportPath)
$reportReady = $false
if (Test-Path -LiteralPath $latestReportPath) {
    try {
        $report = Get-Content -LiteralPath $latestReportPath -Raw | ConvertFrom-Json
        $criticalCases = @($report.cases | Where-Object { $_.demoCritical -eq $true })
        $reportReady = $report.evaluationSetVersion -eq 'CRAB-EVAL-v1' -and $criticalCases.Count -gt 0 -and @($criticalCases | Where-Object { $_.passed -ne $true }).Count -eq 0
    }
    catch {
        $reportReady = $false
    }
}

Write-Result 'Latest evaluation report' $reportReady $(if ($reportReady) { "CRAB-EVAL-v1, $($report.cases.Count) cases, DemoCritical PASS" } else { 'missing, incomplete, or DemoCritical cases failed' })

if ($LiveAi) {
    Write-Host ''
    Write-Host 'Running an explicit live-AI DemoCritical evaluation. No credential values are displayed.'
    & dotnet run --project tools/Crab.Evaluation -- --profile demo-critical
    if ($LASTEXITCODE -ne 0) {
        Write-Result 'Live AI DemoCritical evaluation' $false 'Evaluation runner returned a non-zero exit code.'
    }
}
else {
    Write-Host ''
    Write-Host '[INFO] Gemini configuration is not probed by default. Use -LiveAi for an explicit quota-consuming check.'
}

if ($script:Failures -gt 0) {
    exit 1
}

Write-Host ''
Write-Host 'CRAB demo readiness passed.'
