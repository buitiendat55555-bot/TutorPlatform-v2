<#
.SYNOPSIS
    Tải model Whisper (ggml) cho chuyển giọng nói thành chữ cục bộ vào ai/models/ (đã gitignore).
.DESCRIPTION
    Nguồn: kho whisper.cpp trên Hugging Face (ggerganov/whisper.cpp); model VAD Silero từ ggml-org/whisper-vad. Kiểm SHA-256
    trước khi đổi tên thành tệp dùng được; sai mã băm thì xoá tệp tạm và thoát lỗi. Đánh đổi tốc độ/chất lượng giữa các model
    đo ở docs/BAO-CAO-DOT-15.md.
.PARAMETER Small
    Tải ggml-small.bin (~465 MiB) thay cho ggml-base.bin (~141 MiB, mặc định, nhanh).
.PARAMETER Medium
    Tải ggml-medium-q5_0.bin (~514 MiB).
.PARAMETER LargeV3Turbo
    Tải ggml-large-v3-turbo-q5_0.bin (~547 MiB): chính xác nhất cho tiếng Việt, chậm nhất (Đợt 15).
.PARAMETER Vad
    Tải thêm ggml-silero-v6.2.0.bin (~0,8 MiB) để lọc đoạn không có tiếng người trước khi chép (Đợt 15).
.EXAMPLE
    ./ai/scripts/pull-whisper.ps1 -LargeV3Turbo -Vad
#>
[CmdletBinding()]
param(
    [switch]$Small,
    [switch]$Medium,
    [switch]$LargeV3Turbo,
    [switch]$Vad
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$whisperUrl = 'https://huggingface.co/ggerganov/whisper.cpp/resolve/main'
$vadUrl = 'https://huggingface.co/ggml-org/whisper-vad/resolve/main'
$modelsDir = Join-Path $PSScriptRoot '..\models'
New-Item -ItemType Directory -Force -Path $modelsDir | Out-Null
$modelsDir = (Resolve-Path $modelsDir).Path

function Get-Model([string]$name, [string]$sha256, [long]$size, [string]$baseUrl) {
    $target = Join-Path $modelsDir $name
    $part = "$target.part"
    if ((Test-Path $target) -and ((Get-FileHash -Algorithm SHA256 $target).Hash.ToLowerInvariant() -eq $sha256)) {
        Write-Host "$name đã có và đúng mã băm, bỏ qua."
        return
    }

    Write-Host ("Đang tải {0} (~{1} MiB) từ Hugging Face vào {2} ..." -f $name, [int]($size / 1MB), $modelsDir)
    $ProgressPreference = 'SilentlyContinue'
    Invoke-WebRequest -Uri "$baseUrl/$name" -OutFile $part

    $actual = (Get-FileHash -Algorithm SHA256 $part).Hash.ToLowerInvariant()
    if ($actual -ne $sha256) {
        Remove-Item -Force $part
        Write-Error "SAI mã SHA-256 cho ${name}: nhận $actual, cần $sha256. Đã xoá tệp tạm."
        exit 1
    }

    Move-Item -Force $part $target
    Write-Host "Xong: $target (SHA-256 khớp)."
}

if ($LargeV3Turbo) {
    Get-Model 'ggml-large-v3-turbo-q5_0.bin' '394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2' 574041195 $whisperUrl
} elseif ($Medium) {
    Get-Model 'ggml-medium-q5_0.bin' '19fea4b380c3a618ec4723c3eef2eb785ffba0d0538cf43f8f235e7b3b34220f' 539212467 $whisperUrl
} elseif ($Small) {
    Get-Model 'ggml-small.bin' '1be3a9b2063867b937e64e2ec7483364a79917e157fa98c5d94b5c1fffea987b' 487601967 $whisperUrl
} else {
    Get-Model 'ggml-base.bin' '60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe' 147951465 $whisperUrl
}
if ($Vad) {
    Get-Model 'ggml-silero-v6.2.0.bin' '2aa269b785eeb53a82983a20501ddf7c1d9c48e33ab63a41391ac6c9f7fb6987' 885098 $vadUrl
}
Write-Host 'Đặt AI__Speech__ModelPath (và AI__Speech__VadModelPath) nếu để model ở nơi khác.'
