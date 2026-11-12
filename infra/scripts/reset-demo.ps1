<#
.SYNOPSIS
  Đặt lại CSDL dev về dữ liệu demo sạch (xoá toàn bộ CSDL trong container postgres của compose, tạo lại rỗng).
.DESCRIPTION
  Lần chạy API kế tiếp tự migrate + seed demo. Dữ liệu demo dùng thời gian tương đối theo lúc seed nên chạy script này
  vào sáng ngày bảo vệ. Mật khẩu demo không nằm trong script: dùng user-secrets của project Api hoặc biến môi trường
  Seed__AdminPassword / Seed__DemoPassword. Script không đọc .env.
.PARAMETER Yes
  Bỏ qua bước hỏi xác nhận.
.PARAMETER Start
  Sau khi reset, chạy luôn API.
#>
param([switch]$Yes, [switch]$Start)
$ErrorActionPreference = 'Stop'

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$composeFile = Join-Path $repoRoot 'infra\docker-compose.yml'
$dbUser = if ($env:POSTGRES_USER) { $env:POSTGRES_USER } else { 'postgres' }
$dbName = if ($env:POSTGRES_DB) { $env:POSTGRES_DB } else { 'tutorplatform' }

Write-Host "CẢNH BÁO: sẽ XOÁ toàn bộ CSDL '$dbName' trong container postgres (compose) và tạo lại rỗng."
if (-not $Yes) {
  $answer = Read-Host 'Gõ "reset" để tiếp tục'
  if ($answer -ne 'reset') { Write-Host 'Đã huỷ.'; exit 1 }
}

function Invoke-Compose { & docker compose -f $composeFile @args; if ($LASTEXITCODE -ne 0) { throw "docker compose thất bại ($LASTEXITCODE)" } }

Invoke-Compose up -d postgres
Invoke-Compose exec -T postgres sh -c 'until pg_isready -U "$POSTGRES_USER" >/dev/null 2>&1; do sleep 1; done'
Invoke-Compose exec -T postgres psql -v ON_ERROR_STOP=1 -U $dbUser -d postgres `
  -c "DROP DATABASE IF EXISTS \`"$dbName\`" WITH (FORCE)" -c "CREATE DATABASE \`"$dbName\`""
Invoke-Compose exec -T postgres psql -v ON_ERROR_STOP=1 -U $dbUser -d $dbName `
  -c 'CREATE EXTENSION IF NOT EXISTS vector' -c 'CREATE EXTENSION IF NOT EXISTS btree_gist'

Write-Host "Đã tạo lại CSDL '$dbName'."
$api = Join-Path $repoRoot 'backend\src\TutorPlatform.Api'
if ($Start) {
  dotnet run --project $api --launch-profile http
} else {
  Write-Host 'Bước tiếp: dotnet run --project backend/src/TutorPlatform.Api --launch-profile http   (migrate + seed demo tự chạy)'
}
