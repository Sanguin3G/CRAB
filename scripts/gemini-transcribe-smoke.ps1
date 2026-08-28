[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$AudioPath
)

$ErrorActionPreference = 'Stop'
$resolvedAudioPath = (Resolve-Path -LiteralPath $AudioPath).Path

dotnet run --project backend/Crab.Api --no-restore -- --verify-gemini-transcribe $resolvedAudioPath
if ($LASTEXITCODE -ne 0) {
    throw "Gemini Transcribe smoke test failed with exit code $LASTEXITCODE."
}
