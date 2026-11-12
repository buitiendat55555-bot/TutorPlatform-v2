# Bọc mỏng quanh offline-smoke.sh (cần Git Bash hoặc WSL bash; kịch bản dùng curl nên không viết lại bằng PowerShell).
#   $env:OFFLINE_DEMO_PASSWORD = '...'   # giá trị tạm trong shell, không ghi vào tệp
#   ./ai/scripts/offline-smoke.ps1 | Tee-Object docs/screenshots/phase-7/offline-smoke.txt
$sh = Join-Path $PSScriptRoot 'offline-smoke.sh'
$cmd = Get-Command bash -ErrorAction SilentlyContinue; $bash = if ($cmd) { $cmd.Source }
if (-not $bash) { throw 'Không tìm thấy bash (cài Git for Windows).' }
& $bash $sh
exit $LASTEXITCODE
