<#
.SYNOPSIS
    Tải model Whisper (ggml) cho chuyển giọng nói thành chữ cục bộ vào ai/models/ (đã gitignore).
.DESCRIPTION
    Nguồn chính thức: kho whisper.cpp trên Hugging Face (ggerganov/whisper.cpp). Kiểm SHA-256 trước khi đổi tên thành tệp dùng
    được; sai mã băm thì xoá tệp tạm và thoát lỗi.
.PARAMETER Small
    Tải ggml-small.bin (~465 MiB, chính xác hơn, chậm hơn) thay cho ggml-base.bin (~142 MiB, mặc định).
.EXAMPLE
    ./ai/scripts/pull-whisper.ps1 -Small
#>
[CmdletBinding()]
param(
    [switch]$Small
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$name = 'ggml-base.bin'
$sha256 = '60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe'
$size = 147951465
if ($Small) {
    $name = 'ggml-small.bin'
    $sha256 = '1be3a9b2063867b937e64e2ec7483364a79917e157fa98c5d94b5c1fffea987b'
    $size = 487601967
}

$modelsDir = Join-Path $PSScriptRoot '..\models'
New-Item -ItemType Directory -Force -Path $modelsDir | Out-Null
$modelsDir = (Resolve-Path $modelsDir).Path
$target = Join-Path $modelsDir $name
$part = "$target.part"
$url = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/$name"

if ((Test-Path $target) -and ((Get-FileHash -Algorithm SHA256 $target).Hash.ToLowerInvariant() -eq $sha256)) {
    Write-Host "$name đã có và đúng mã băm, bỏ qua."
    exit 0
}

Write-Host ("Đang tải {0} (~{1} MiB) từ Hugging Face vào {2} ..." -f $name, [int]($size / 1MB), $modelsDir)
$ProgressPreference = 'SilentlyContinue'
Invoke-WebRequest -Uri $url -OutFile $part

$actual = (Get-FileHash -Algorithm SHA256 $part).Hash.ToLowerInvariant()
if ($actual -ne $sha256) {
    Remove-Item -Force $part
    Write-Error "SAI mã SHA-256 cho ${name}: nhận $actual, cần $sha256. Đã xoá tệp tạm."
    exit 1
}

Move-Item -Force $part $target
Write-Host "Xong: $target (SHA-256 khớp). Đặt AI__Speech__ModelPath nếu để ở nơi khác."
