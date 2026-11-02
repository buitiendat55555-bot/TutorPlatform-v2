<#
.SYNOPSIS
    Tải model Ollama cho trợ giảng AI của TutorPlatform.
.DESCRIPTION
    Dùng ollama CLI trên máy nếu có; nếu không thì dùng container `ollama` trong infra/docker-compose.yml
    (cần chạy trước: docker compose -f infra/docker-compose.yml --profile ollama up -d).
    Ghi đè tên model qua biến môi trường CHAT_MODEL / EMBED_MODEL.
.PARAMETER Small
    Kéo qwen2.5:3b-instruct thay cho qwen2.5:7b-instruct (máy yếu, chỉ có CPU).
.PARAMETER EmbedOnly
    Chỉ kéo model embedding, bỏ qua model chat.
.PARAMETER Docker
    Bắt buộc dùng container ollama trong Docker Compose (profile ollama).
.EXAMPLE
    ./ai/scripts/pull-models.ps1 -Small
#>
[CmdletBinding()]
param(
    [switch]$Small,
    [switch]$EmbedOnly,
    [switch]$Docker
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$ComposeFile = Join-Path $RepoRoot 'infra\docker-compose.yml'

$defaultChat = if ($Small) { 'qwen2.5:3b-instruct' } else { 'qwen2.5:7b-instruct' }
$chatModel = if ($env:CHAT_MODEL) { $env:CHAT_MODEL } else { $defaultChat }
$embedModel = if ($env:EMBED_MODEL) { $env:EMBED_MODEL } else { 'nomic-embed-text' }

$models = @()
if (-not $EmbedOnly) { $models += $chatModel }
$models += $embedModel

$ollamaCmd = Get-Command ollama -ErrorAction SilentlyContinue
if (-not $Docker -and $ollamaCmd) {
    $mode = 'local'
    Write-Host "Dùng Ollama cài trên máy ($($ollamaCmd.Source))."
}
else {
    $mode = 'docker'
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
        Write-Error "Không tìm thấy 'ollama' lẫn 'docker' trong PATH. Hãy cài Ollama hoặc Docker."
    }
    $running = docker compose -f $ComposeFile --profile ollama ps -q ollama 2>$null
    if (-not $running) {
        Write-Host 'Container ollama chưa chạy. Hãy chạy trước:' -ForegroundColor Red
        Write-Host '  docker compose -f infra/docker-compose.yml --profile ollama up -d' -ForegroundColor Red
        exit 1
    }
    Write-Host 'Dùng Ollama trong Docker Compose (service ollama).'
}

foreach ($model in $models) {
    Write-Host "==> Đang tải model: $model"
    if ($mode -eq 'local') {
        & ollama pull $model
    }
    else {
        & docker compose -f $ComposeFile --profile ollama exec ollama ollama pull $model
    }
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Lỗi khi tải model $model (mã thoát $LASTEXITCODE)." -ForegroundColor Red
        exit $LASTEXITCODE
    }
}

Write-Host 'Hoàn tất. Kiểm tra: curl http://localhost:11434/api/tags'
