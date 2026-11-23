<#
Đo TTFT (thời gian tới token đầu), token/giây và RAM của trợ giảng trên Ollama THẬT (không qua backend).
Mỗi lượt có mã ngẫu nhiên ở đầu tin nhắn người dùng (tránh Ollama tái dùng KV-cache của cả ngữ cảnh; phần prompt hệ thống vẫn được dùng lại như thật). Mỗi model: 1 lượt lạnh (dỡ model khỏi bộ nhớ trước) + N lượt nóng. Câu hỏi <= 200 ký tự, kèm 5 đoạn tài liệu (RAG) trong tin nhắn người dùng,
prompt hệ thống thật (ai/prompts/system-tutor.md), num_ctx 4096, temperature 0.3, num_predict 160. Ghi ai/eval/results/ttft-<ngày>-<model>.json.
  ./ai/scripts/bench-ttft.ps1 -Models qwen2.5:7b-instruct,qwen2.5:3b-instruct -Warm 10
Đóng bớt ứng dụng nặng trước khi đo; số RAM trống lúc đo được ghi vào kết quả. Không tải model: model thiếu thì bỏ qua.
#>
param(
  [string[]]$Models = @('qwen2.5:7b-instruct'),
  [int]$Warm = 10,
  [string]$Endpoint = 'http://localhost:11434',
  [int]$NumCtx = 4096,       # num_ctx gửi kèm mỗi yêu cầu (backend: AI:ContextTokens)
  [int]$RagChunks = 5,          # số đoạn RAG đưa vào prompt
  [int]$ChunkChars = 1200,   # số ký tự tối đa mỗi đoạn
  [int]$NumBatch = 0,        # > 0: đặt num_batch (lô prefill)
  [string]$Tag = '',         # hậu tố tên tệp kết quả (vd. truoc, sau)
  [switch]$Prewarm          # mô phỏng AiWarmupService (ADR 0020): sau khi dỡ model, nạp + mồi prompt hệ thống + nạp embedding rồi mới đo lượt "lạnh"
)
$ErrorActionPreference = 'Stop'
$Models = @($Models | ForEach-Object { $_ -split ',' })
$repo = Resolve-Path (Join-Path $PSScriptRoot '../..')
$system = [string](Get-Content -Raw -Encoding UTF8 (Join-Path $repo 'ai/prompts/system-tutor.md'))
$notes = (Get-ChildItem (Join-Path $repo 'ai/rag-samples/*.md') | ForEach-Object { [string](Get-Content -Raw -Encoding UTF8 $_) }) -join "`n"
$chunks = @(); for ($i = 0; $i -lt $RagChunks; $i++) { $sz = [Math]::Min($ChunkChars, [Math]::Floor($notes.Length / $RagChunks)); $chunks += $notes.Substring($i * $sz, $sz) }
$ctx = ($chunks | ForEach-Object -Begin { $n = 0 } -Process { $n++; "<tai_lieu so=`"$n`" nguon=`"ghi-chu-buoi-hoc-vat-ly.md`">`n$_`n</tai_lieu>" }) -join "`n"
$question = 'Trong ghi chú buổi học, xe đạp đi 150 m trong 30 s thì có vận tốc bao nhiêu? Giải thích ngắn.'
$script:seq = 0
Add-Type -AssemblyName System.Net.Http
$http = [System.Net.Http.HttpClient]::new(); $http.Timeout = [TimeSpan]::FromMinutes(10)
$have = (Invoke-RestMethod "$Endpoint/api/tags").models.name

function Invoke-One($model) {
  $script:seq++
  $opts = @{ num_ctx = $NumCtx; temperature = 0.3; num_predict = 160 }; if ($NumBatch -gt 0) { $opts.num_batch = $NumBatch }
  $body = @{ model = $model; stream = $true; keep_alive = '30m'
    options = $opts
    messages = @(@{ role = 'system'; content = $system }, @{ role = 'user'; content = [string]"[Lượt $($script:seq) - $([guid]::NewGuid().ToString("N").Substring(0,8))]`n$ctx`n`nCâu hỏi: $question" }) } | ConvertTo-Json -Depth 6
  $req = [System.Net.Http.HttpRequestMessage]::new('POST', "$Endpoint/api/chat")
  $req.Content = [System.Net.Http.StringContent]::new($body, [Text.Encoding]::UTF8, 'application/json')
  $sw = [Diagnostics.Stopwatch]::StartNew()
  $resp = $http.SendAsync($req, [System.Net.Http.HttpCompletionOption]::ResponseHeadersRead).GetAwaiter().GetResult()
  $reader = [IO.StreamReader]::new($resp.Content.ReadAsStreamAsync().GetAwaiter().GetResult())
  $ttft = $null; $final = $null
  while (($line = $reader.ReadLine()) -ne $null) {
    if (-not $line) { continue }
    $j = $line | ConvertFrom-Json; if ($j.error) { throw "Ollama lỗi: $($j.error)" }
    if ($null -eq $ttft -and $j.message.content) { $ttft = $sw.Elapsed.TotalMilliseconds }
    if ($j.done) { $final = $j }
  }
  $total = $sw.Elapsed.TotalMilliseconds
  [pscustomobject]@{
    ttftMs = [Math]::Round($ttft); totalMs = [Math]::Round($total)
    promptTokens = $final.prompt_eval_count; outputTokens = $final.eval_count
    promptEvalMs = [Math]::Round($final.prompt_eval_duration / 1e6); loadMs = [Math]::Round($final.load_duration / 1e6)
    tokensPerSec = if ($final.eval_duration) { [Math]::Round($final.eval_count / ($final.eval_duration / 1e9), 2) } else { $null }
  }
}
function Get-Pct($values, $p) { $s = @($values | Sort-Object); if ($s.Count -eq 0) { return $null }; $s[[Math]::Min($s.Count - 1, [Math]::Ceiling($p * $s.Count) - 1)] }

foreach ($model in $Models) {
  if ($have -notcontains $model) { Write-Host "BỎ QUA $model (chưa có trên máy, script không tải model)"; continue }
  # Lạnh: dỡ model.
  foreach ($m in @((Invoke-RestMethod "$Endpoint/api/ps").models.name)) { if ($m) { Invoke-RestMethod "$Endpoint/api/generate" -Method Post -ContentType 'application/json' -Body (@{ model = $m; keep_alive = 0 } | ConvertTo-Json) | Out-Null } }  # dỡ mọi model khác (tránh tranh VRAM làm sai số)
  Start-Sleep -Seconds 3
  $freeMb = [int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1024)
  $gpu = (& nvidia-smi --query-gpu=name,memory.total --format=csv,noheader 2>$null)
  Write-Host "== $model : RAM trống $freeMb MB; GPU $gpu"
  if ($Prewarm) {
    $pre = @{ model = $model; stream = $false; keep_alive = '30m'; options = @{ num_ctx = $NumCtx; num_predict = 1 }; messages = @(@{ role = 'system'; content = $system }, @{ role = 'user'; content = 'Xin chào' }) } | ConvertTo-Json -Depth 6
    Invoke-RestMethod "$Endpoint/api/chat" -Method Post -ContentType 'application/json; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($pre)) | Out-Null
    Invoke-RestMethod "$Endpoint/api/embed" -Method Post -ContentType 'application/json' -Body (@{ model = 'nomic-embed-text'; input = 'search_query: khởi động'; keep_alive = '30m' } | ConvertTo-Json) | Out-Null
  }
  $cold = Invoke-One $model; Write-Host "lạnh: TTFT $($cold.ttftMs) ms"
  $ps = & ollama ps 2>$null | Out-String
  $runs = @(); for ($i = 1; $i -le $Warm; $i++) { $r = Invoke-One $model; $runs += $r; Write-Host "nóng $i : TTFT $($r.ttftMs) ms, $($r.tokensPerSec) tok/s" }
  $ttfts = $runs.ttftMs
  $out = [ordered]@{
    date = (Get-Date).ToString('o'); model = $model; endpoint = $Endpoint; numCtx = $NumCtx; numPredict = 160; ragChunks = $RagChunks; chunkChars = $ChunkChars; numBatch = $NumBatch
    hardware = [ordered]@{ cpu = (Get-CimInstance Win32_Processor).Name; gpu = "$gpu"; ramFreeMbAtStart = $freeMb; ramTotalMb = [int]((Get-CimInstance Win32_OperatingSystem).TotalVisibleMemorySize / 1024) }
    ollamaPs = $ps.Trim()
    cold = $cold; warm = $runs
    summary = [ordered]@{ warmN = $Warm; ttftP50Ms = (Get-Pct $ttfts 0.5); ttftP95Ms = (Get-Pct $ttfts 0.95); ttftMinMs = ($ttfts | Measure-Object -Minimum).Minimum; ttftMaxMs = ($ttfts | Measure-Object -Maximum).Maximum
      tokensPerSecMedian = (Get-Pct $runs.tokensPerSec 0.5); under3sWarm = @($ttfts | Where-Object { $_ -lt 3000 }).Count }
  }
  $file = Join-Path $repo ("ai/eval/results/ttft-{0}-{1}{2}.json" -f (Get-Date -Format 'yyyy-MM-dd'), ($model -replace '[:/]', '-'), $(if ($Tag) { "-$Tag" } else { '' }))
  $out | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 $file
  Write-Host "p50 $($out.summary.ttftP50Ms) ms, p95 $($out.summary.ttftP95Ms) ms, $($out.summary.tokensPerSecMedian) tok/s -> $file"
}
