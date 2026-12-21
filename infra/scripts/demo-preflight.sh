#!/usr/bin/env bash
# Kiểm tra trước giờ demo (Đợt 17) rồi "làm nóng" AI để lần bấm đầu tiên trước hội đồng không phải chờ nạp model.
# Chạy SAU infra/scripts/demo-local.sh (stack tpdemo đang chạy). Không sửa gì trên máy, chỉ đọc + gọi thử.
#
#   infra/scripts/demo-preflight.sh              # kiểm tra + làm nóng (gợi ý bài tập + chép lời 1 lần)
#   infra/scripts/demo-preflight.sh --no-warmup  # chỉ kiểm tra, không gọi AI
#   infra/scripts/demo-preflight.sh --lan        # bắt buộc có IP LAN + luật tường lửa (khi demo với điện thoại thật)
#
# Kiểm: Docker, cổng API 5081 / web 5174 (đang do stack demo mở), luật Windows Firewall cho hai cổng, IP LAN Wi-Fi,
# Ollama + model (qwen2.5:7b-instruct, nomic-embed-text; 3B nếu stack chạy --fast), model Whisper large-v3-turbo.
# Làm nóng: nạp model chat + embedding vào GPU qua Ollama, rồi đăng nhập học viên demo (đọc mật khẩu từ
# DEMO_ENV_FILE trong subshell, KHÔNG in ra) để gọi 1 lần gợi ý bài tập và 1 lần chép lời (1 giây âm thanh).
# Thoát 0 khi mọi mục bắt buộc đạt, 1 khi có mục LỖI (có in cách sửa). Mục CẢNH BÁO không làm thoát 1.
set -uo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && { pwd -W 2>/dev/null || pwd; })"
api_port="${API_PORT:-5081}"
web_port="${WEB_PORT:-5174}"
ollama_url="${OLLAMA_URL:-http://localhost:11434}"
env_file="${DEMO_ENV_FILE:-C:/DoAn/keys/demo-local.env}"
student_email="${DEMO_STUDENT_EMAIL:-minhanh.nguyen@demo.tutorplatform.local}"
project="${DEMO_PROJECT:-tpdemo}"
warmup=true; need_lan=false
for arg in "$@"; do
  case "$arg" in
    --no-warmup) warmup=false ;;
    --lan) need_lan=true ;;
    -h|--help) awk 'NR == 1 { next } /^#/ { print; next } { exit }' "${BASH_SOURCE[0]}"; exit 0 ;;
    *) echo "Tham số không hợp lệ: $arg" >&2; exit 2 ;;
  esac
done
export MSYS_NO_PATHCONV=1

fails=0; warns=0
ok()   { printf '  [ OK ] %s\n' "$*"; }
warn() { printf '  [CẢNH BÁO] %s\n' "$*"; warns=$((warns + 1)); }
fail() { printf '  [LỖI] %s\n' "$*"; fails=$((fails + 1)); }
say()  { printf '\n== %s\n' "$*"; }
tmp="$(mktemp -d)"; command -v cygpath >/dev/null 2>&1 && tmp="$(cygpath -m "$tmp")"  # node/curl Windows cần đường dẫn C:/...
trap 'rm -rf "$tmp"' EXIT

say "1. Docker và stack demo"
if docker info >/dev/null 2>&1; then
  ok "Docker đang chạy."
  running="$(docker ps --format '{{.Names}}' 2>/dev/null | grep -c "^${project}-" || true)"
  if (( running >= 3 )); then ok "Stack $project có $running container đang chạy."
  else fail "Stack $project chưa chạy đủ ($running container). Chạy: infra/scripts/demo-local.sh --reset --lan --fast --start-in 5"; fi
else
  fail "Docker chưa chạy — mở Docker Desktop."
fi

say "2. Cổng API $api_port và web $web_port"
api_health="$(curl -s -o /dev/null -m 5 -w '%{http_code}' "http://localhost:$api_port/health" || true)"
[[ "$api_health" == 200 ]] && ok "API http://localhost:$api_port/health = 200." \
  || fail "API không trả lời ở cổng $api_port (mã '$api_health'). Cổng bị chương trình khác chiếm? Xem: netstat -ano | findstr :$api_port"
web_code="$(curl -s -o /dev/null -m 5 -w '%{http_code}' "http://localhost:$web_port/" || true)"
[[ "$web_code" == 200 ]] && ok "Web http://localhost:$web_port = 200." \
  || fail "Web không trả lời ở cổng $web_port (mã '$web_code')."
for port in "$api_port" "$web_port"; do
  owner="$(docker ps --format '{{.Names}} {{.Ports}}' 2>/dev/null | grep -E ":$port->" | awk '{print $1}' | head -1)"
  if [[ -n "$owner" ]]; then ok "Cổng $port do container $owner mở."
  else warn "Cổng $port không do container nào của Docker mở — có thể là tiến trình khác (dotnet run/vite)."; fi
done

say "3. IP LAN và tường lửa (điện thoại thật / khách quét QR)"
lan_ip="${LAN_IP:-}"
if [[ -z "$lan_ip" ]] && command -v ipconfig >/dev/null 2>&1; then
  lan_ip="$(ipconfig | tr -d '\r' | awk '/adapter Wi-Fi:/{w=1;next} /adapter/{w=0} w && /IPv4/{sub(/.*: /,"");print;exit}')"
fi
if [[ -n "$lan_ip" ]]; then
  ok "IP LAN Wi-Fi: $lan_ip"
  lan_api="$(curl -s -o /dev/null -m 5 -w '%{http_code}' "http://$lan_ip:$api_port/health" || true)"
  if [[ "$lan_api" == 200 ]]; then ok "API mở trên LAN: http://$lan_ip:$api_port"
  elif [[ "$need_lan" == true ]]; then fail "API không mở trên $lan_ip:$api_port — chạy demo-local.sh với --lan."
  else warn "API chưa mở trên LAN (stack chạy không --lan): điện thoại thật/khách quét QR sẽ không vào được."; fi
  apk_ip_file="${APK_IP_FILE:-C:/DoAn/GiaSuViet-test.ip.txt}"  # build-apk-demo.sh ghi IP khi build (Đợt 17)
  if [[ -f "$apk_ip_file" ]] && [[ "$(tr -d '\r\n' < "$apk_ip_file")" != "$lan_ip" ]]; then
    warn "APK build cho IP $(tr -d '\r\n' < "$apk_ip_file") nhưng IP hiện tại là $lan_ip — build lại APK (mục 5 kịch bản demo)."
  fi
else
  if [[ "$need_lan" == true ]]; then fail "Không tìm được IP Wi-Fi (chưa nối Wi-Fi?). Đặt LAN_IP=192.168.x.y nếu dùng card khác."
  else warn "Không tìm được IP Wi-Fi — chỉ demo được bằng máy ảo trên laptop."; fi
fi
if command -v powershell.exe >/dev/null 2>&1; then
  # Lưu ý: curl tới IP LAN của chính máy này KHÔNG đi qua tường lửa, nên mục trên đạt chưa chứng minh điện thoại vào
  # được. Docker Desktop thường tự thêm luật theo chương trình com.docker.backend.exe (mọi cổng container đã publish).
  docker_profiles="$(powershell.exe -NoProfile -Command "(Get-NetFirewallApplicationFilter -ErrorAction SilentlyContinue | Where-Object { \$_.Program -like '*com.docker.backend.exe' } | Get-NetFirewallRule -ErrorAction SilentlyContinue | Where-Object { \$_.Enabled -eq 'True' -and \$_.Direction -eq 'Inbound' -and \$_.Action -eq 'Allow' } | ForEach-Object { \$_.Profile.ToString() } | Sort-Object -Unique) -join ','" 2>/dev/null | tr -d '\r ')"
  [[ -n "$docker_profiles" ]] && ok "Tường lửa: Docker Desktop được phép nhận kết nối vào (hồ sơ $docker_profiles) — cổng container mở cho LAN."
  for port in "$api_port" "$web_port"; do
    [[ -n "$docker_profiles" ]] && continue
    # Đọc luật Inbound Allow đang bật có LocalPort = cổng (không cần quyền admin để đọc).
    n="$(powershell.exe -NoProfile -Command "(Get-NetFirewallPortFilter -Protocol TCP -ErrorAction SilentlyContinue | Where-Object { \$_.LocalPort -contains '$port' } | Get-NetFirewallRule -ErrorAction SilentlyContinue | Where-Object { \$_.Enabled -eq 'True' -and \$_.Direction -eq 'Inbound' -and \$_.Action -eq 'Allow' } | Measure-Object).Count" 2>/dev/null | tr -d '\r ')"
    if [[ "$n" =~ ^[1-9][0-9]*$ ]]; then ok "Tường lửa: có $n luật cho phép TCP $port chiều vào."
    else
      msg="Tường lửa: chưa thấy luật cho phép TCP $port. Mở PowerShell (Admin): New-NetFirewallRule -DisplayName 'GiaSuViet $port' -Direction Inbound -Protocol TCP -LocalPort $port -Action Allow -Profile Private"
      if [[ "$need_lan" == true ]]; then fail "$msg"; else warn "$msg"; fi
    fi
  done
  profile="$(powershell.exe -NoProfile -Command "(Get-NetConnectionProfile -InterfaceAlias 'Wi-Fi' -ErrorAction SilentlyContinue).NetworkCategory" 2>/dev/null | tr -d '\r ')"
  if [[ "$profile" == "Public" && "$docker_profiles" != *Public* ]]; then
    warn "Mạng Wi-Fi đang là Public — luật -Profile Private không có hiệu lực. Đổi sang Private trong Settings → Network."
  elif [[ -n "$profile" ]]; then ok "Mạng Wi-Fi: $profile."; fi
else
  warn "Không có powershell.exe — bỏ qua kiểm tra tường lửa."
fi

say "4. Ollama và model"
fast=false
if docker inspect "${project}-api-1" >/dev/null 2>&1; then
  docker inspect "${project}-api-1" --format '{{range .Config.Env}}{{println .}}{{end}}' 2>/dev/null \
    | grep -Eqi '^AI__(Homework|Review|LiveQuiz)__FastDemo=true$' && fast=true  # mọi chế độ demo nhanh đều cần 3B
fi
if curl -fsS -m 5 "$ollama_url/api/tags" >"$tmp/tags" 2>/dev/null; then
  ok "Ollama trả lời ở $ollama_url."
  models=(qwen2.5:7b-instruct nomic-embed-text)
  [[ "$fast" == true ]] && models+=(qwen2.5:3b-instruct)
  for m in "${models[@]}"; do
    grep -q "\"$m" "$tmp/tags" && ok "Model $m: có." || fail "Thiếu model $m — chạy: ollama pull $m"
  done
else
  fail "Ollama không trả lời ở $ollama_url — mở Ollama (bản cài trên Windows để dùng GPU)."
fi

say "5. Whisper (ghi lời giảng, hỏi bằng giọng nói)"
whisper_dir="${WHISPER_MODELS_DIR:-}"
if [[ -z "$whisper_dir" ]]; then
  for d in "$repo_root/ai/models" "C:/DoAn/TutorPlatform/ai/models"; do
    [[ -f "$d/ggml-large-v3-turbo-q5_0.bin" ]] && { whisper_dir="$d"; break; }
  done
fi
if [[ -n "$whisper_dir" && -f "$whisper_dir/ggml-large-v3-turbo-q5_0.bin" ]]; then
  ok "large-v3-turbo có ở $whisper_dir."
  [[ -f "$whisper_dir/ggml-silero-v6.2.0.bin" ]] && ok "Model VAD Silero: có." \
    || warn "Chưa có model VAD — ai/scripts/pull-whisper.sh --vad (lọc tiếng ồn)."
else
  fail "Chưa có ggml-large-v3-turbo-q5_0.bin — ai/scripts/pull-whisper.sh --large-v3-turbo --vad (~550 MB)."
fi
api_model="$(docker inspect "${project}-api-1" --format '{{range .Config.Env}}{{println .}}{{end}}' 2>/dev/null | grep -i '^AI__Speech__ModelPath=' | head -1 | sed 's/.*=//')"
if [[ -n "$api_model" ]]; then
  [[ "$api_model" == *large-v3-turbo* ]] && ok "API đang dùng $api_model." \
    || warn "API đang dùng $api_model (không phải large-v3-turbo; stack chạy --fast-speech?)."
fi

if [[ "$warmup" == true ]]; then
  say "6. Làm nóng AI"
  # 6a. Nạp model vào GPU qua Ollama (giữ 60 phút) — lần gọi đầu 7B mất 20–40 s.
  for m in qwen2.5:7b-instruct $([[ "$fast" == true ]] && echo qwen2.5:3b-instruct); do
    start=$(date +%s)
    if curl -fsS -m 180 "$ollama_url/api/generate" -H 'Content-Type: application/json' \
         -d "{\"model\":\"$m\",\"prompt\":\"Xin chào\",\"stream\":false,\"keep_alive\":\"60m\",\"options\":{\"num_predict\":4}}" >/dev/null 2>&1; then
      ok "Đã nạp $m ($(( $(date +%s) - start )) s)."
    else warn "Không nạp được $m qua Ollama."; fi
  done
  curl -fsS -m 60 "$ollama_url/api/embed" -H 'Content-Type: application/json' \
    -d '{"model":"nomic-embed-text","input":"phương trình bậc hai","keep_alive":"60m"}' >/dev/null 2>&1 \
    && ok "Đã nạp nomic-embed-text." || warn "Không nạp được nomic-embed-text."

  # 6b. Đăng nhập học viên demo: mật khẩu đọc trong subshell, chỉ đi qua stdin của curl, không in, không ghi file.
  if [[ ! -f "$env_file" ]]; then
    warn "Không thấy $env_file — bỏ qua gọi thử qua API (chạy demo-local.sh trước)."
  elif [[ "$api_health" != 200 ]]; then
    warn "API chưa chạy — bỏ qua gọi thử qua API."
  else
    token="$(
      set -a; . "$env_file" >/dev/null 2>&1; set +a
      node -e 'process.stdout.write(JSON.stringify({email:process.argv[1],password:process.env.APP_DEMO_PASSWORD||""}))' "$student_email" |
        curl -s -m 20 "http://localhost:$api_port/api/auth/login" -H 'Content-Type: application/json' --data-binary @- |
        node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{try{process.stdout.write(JSON.parse(s).accessToken||"")}catch{}})'
    )"
    if [[ -z "$token" ]]; then
      fail "Không đăng nhập được $student_email (sai mật khẩu demo hoặc chưa seed — chạy demo-local.sh --reset)."
    else
      ok "Đăng nhập học viên demo."
      start=$(date +%s)
      # Thân JSON ghi bằng node (UTF-8): tham số dòng lệnh có dấu tiếng Việt bị đổi mã trang trên Windows ⇒ 400.
      node -e 'require("fs").writeFileSync(process.argv[1],JSON.stringify({problem:"Giải phương trình x^2 - 5x + 6 = 0"}))' "$tmp/hint-body.json"
      code="$(curl -s -o "$tmp/hint.json" -m 300 -w '%{http_code}' "http://localhost:$api_port/api/ai/homework/hints" \
        -H "Authorization: Bearer $token" -H 'Content-Type: application/json' \
        --data-binary @"$tmp/hint-body.json" || true)"
      secs=$(( $(date +%s) - start ))
      if [[ "$code" == 200 ]]; then ok "Gợi ý bài tập chạy được (${secs} s) — lần bấm sau trước hội đồng sẽ nhanh hơn."
      else warn "Gợi ý bài tập trả $code sau ${secs} s ($(head -c 200 "$tmp/hint.json" 2>/dev/null))."; fi

      # 1 giây âm thanh 16 kHz mono 16-bit (tiếng "bíp" nhỏ) — chỉ để nạp model Whisper vào bộ nhớ API.
      node -e '
        const n=16000,b=Buffer.alloc(44+n*2);b.write("RIFF",0);b.writeUInt32LE(36+n*2,4);b.write("WAVEfmt ",8);
        b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(1,22);b.writeUInt32LE(16000,24);
        b.writeUInt32LE(32000,28);b.writeUInt16LE(2,32);b.writeUInt16LE(16,34);b.write("data",36);b.writeUInt32LE(n*2,40);
        for(let i=0;i<n;i++)b.writeInt16LE(Math.round(800*Math.sin(2*Math.PI*440*i/16000)),44+i*2);
        require("fs").writeFileSync(process.argv[1],b);' "$tmp/warm.wav"
      start=$(date +%s)
      code="$(curl -s -o "$tmp/stt.json" -m 300 -w '%{http_code}' "http://localhost:$api_port/api/ai/transcriptions" \
        -H "Authorization: Bearer $token" -F "file=@$tmp/warm.wav;type=audio/wav" || true)"
      secs=$(( $(date +%s) - start ))
      if [[ "$code" == 200 ]]; then ok "Chép lời (Whisper) chạy được (${secs} s)."
      else warn "Chép lời trả $code sau ${secs} s ($(head -c 200 "$tmp/stt.json" 2>/dev/null))."; fi
    fi
  fi
fi

say "KẾT QUẢ"
echo "Lỗi: $fails · Cảnh báo: $warns"
if (( fails > 0 )); then echo "CHƯA SẴN SÀNG — sửa các mục [LỖI] ở trên rồi chạy lại."; exit 1; fi
echo "SẴN SÀNG DEMO."
