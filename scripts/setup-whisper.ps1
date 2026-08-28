param(
    [string]$ModelPath = "artifacts/models/whisper/ggml-small.bin"
)

$ErrorActionPreference = "Stop"
$target = Join-Path (Get-Location) $ModelPath
$directory = Split-Path -Parent $target
New-Item -ItemType Directory -Force -Path $directory | Out-Null
$uri = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small.bin?download=true"
Write-Host "Downloading the multilingual Whisper small model to $target"
Invoke-WebRequest -Uri $uri -OutFile $target
Write-Host "Whisper model ready. Keep this binary local; it is intentionally not tracked by Git."
