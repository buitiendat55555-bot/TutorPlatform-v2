<#
.SYNOPSIS
    Tạo model tuỳ biến "tutorplatform-qwen" từ ai/Modelfile (tuỳ chọn).
.PARAMETER BaseModel
    Đổi model nền (vd. qwen2.5:3b-instruct cho máy yếu). Mặc định dùng FROM trong Modelfile.
.PARAMETER Name
    Tên model tạo ra (mặc định tutorplatform-qwen).
.EXAMPLE
    ./ai/scripts/create-model.ps1 -BaseModel qwen2.5:3b-instruct
#>
[CmdletBinding()]
param(
    [string]$BaseModel,
    [string]$Name = 'tutorplatform-qwen'
)

$ErrorActionPreference = 'Stop'
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$Modelfile = Join-Path $RepoRoot 'ai\Modelfile'

if (-not (Get-Command ollama -ErrorAction SilentlyContinue)) {
    Write-Error "Không tìm thấy 'ollama' trong PATH."
}

$temp = $null
if ($BaseModel) {
    $temp = New-TemporaryFile
    (Get-Content $Modelfile) -replace '^FROM .*', "FROM $BaseModel" | Set-Content -Path $temp -Encoding utf8
    $Modelfile = $temp.FullName
}

try {
    Write-Host "==> Tạo model $Name từ $Modelfile"
    & ollama create $Name -f $Modelfile
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Write-Host "Xong. Dùng: AI__ChatModel=$Name"
}
finally {
    if ($temp) { Remove-Item $temp -Force -ErrorAction SilentlyContinue }
}
