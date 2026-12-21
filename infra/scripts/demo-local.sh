#!/usr/bin/env bash
# Dựng TOÀN BỘ hệ thống chạy local để quay video demo: PostgreSQL + pgvector, Mailpit, API (.NET trong Docker),
# web (nginx trong Docker), kiểm Ollama + model, dữ liệu demo (seed tự chạy lúc API khởi động).
#
#   infra/scripts/demo-local.sh                 # dựng (build lại image nếu mã đổi) rồi chờ sẵn sàng
#   infra/scripts/demo-local.sh --reset         # XOÁ dữ liệu của stack demo (project tpdemo), seed lại dữ liệu mới;
#                                               # Đợt 17: mặc định lớp nhóm + buổi 1-1 bắt đầu sau 5 phút (đổi bằng --start-in)
#   infra/scripts/demo-local.sh --pull-models   # tải model Ollama còn thiếu (qwen2.5:7b-instruct, nomic-embed-text; kèm 3B nếu --fast-hints)
#   infra/scripts/demo-local.sh --show-passwords# in thông tin đăng nhập admin/demo (mặc định KHÔNG in)
#   infra/scripts/demo-local.sh --no-build      # dùng image cũ, không build lại
#   infra/scripts/demo-local.sh --down          # dừng và gỡ container app (giữ dữ liệu)
#   infra/scripts/demo-local.sh --start-in 16   # (kèm --reset) lớp nhóm demo và buổi 1-1 bắt đầu đúng 16 phút nữa
#                                               # (Đợt 17: buổi 1-1 không còn làm tròn lên mốc :00/:30)
#   infra/scripts/demo-local.sh --lan           # mở API + web cho điện thoại cùng Wi-Fi (0.0.0.0:5081, :5174 cho khách quét QR), in IP LAN
#   infra/scripts/demo-local.sh --fast-hints    # gợi ý bài tập chụp ảnh dùng qwen2.5:3b-instruct (nhanh, dễ sai bước hơn)
#   infra/scripts/demo-local.sh --fast-review   # "Tạo bài ôn từ buổi này" dùng qwen2.5:3b-instruct (nhanh hơn, thẻ/câu hỏi kém hơn)
#   infra/scripts/demo-local.sh --fast-quiz     # kiểm tra nhanh trong lớp soạn câu bằng qwen2.5:3b-instruct (7B mất 98–150 s trên GPU 4 GB)
#   infra/scripts/demo-local.sh --short-focus   # chế độ tập trung 60 giây thay vì 25 phút (chỉ để quay demo)
#   infra/scripts/demo-local.sh --fast-speech   # lời giảng/giọng nói dùng Whisper base (nhanh, sai từ nhiều hơn) dù đã có model lớn
#   infra/scripts/demo-local.sh --fast          # bật cả --fast-hints, --fast-review, --fast-quiz, --short-focus (KHÔNG gồm --fast-speech:
#                                               # giọng nói vẫn dùng large-v3-turbo nếu đã tải — Đợt 16)
#   infra/scripts/demo-local.sh --fast --print-speech # chỉ in model Whisper sẽ dùng rồi thoát (không cần Docker)
#   infra/scripts/demo-local.sh --whisper-volume # chép model Whisper vào volume có tên thay vì gắn thư mục máy
#                                               # (khi Docker Desktop báo "mkdir /run/desktop/mnt/host/c: file exists")
#
# Whisper: gắn thư mục model WHISPER_MODELS_DIR (mặc định thư mục có large-v3-turbo: ai/models của repo rồi
# C:/DoAn/TutorPlatform/ai/models; không có thì thư mục có ggml-base.bin). Đợt 15/16: không --fast-speech mà thư mục có ggml-large-v3-turbo-q5_0.bin
# (ai/scripts/pull-whisper.sh --large-v3-turbo --vad) thì dùng model đó (chính xác hơn, chậm hơn — docs/BAO-CAO-DOT-15.md);
# đặt APP_WHISPER_MODEL_FILE để chọn tay. Chat AI dùng AI_CHAT_MODEL (mặc định qwen2.5:7b-instruct).
#
# Bí mật sinh ngẫu nhiên MỘT LẦN và lưu NGOÀI repo ở DEMO_ENV_FILE (mặc định C:/DoAn/keys/demo-local.env; tự tạo
# thư mục). Script không đọc .env của repo và không ghi gì vào repo.
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && { pwd -W 2>/dev/null || pwd; })"
# Chạy trong compose project RIÊNG (tpdemo) với cổng và volume riêng: không đụng CSDL dev (tutorplatform, 5432) đang có.
project="${DEMO_PROJECT:-tpdemo}"
export API_PORT="${API_PORT:-5081}" WEB_PORT="${WEB_PORT:-5174}" POSTGRES_PORT="${POSTGRES_PORT:-5543}"
export MAILPIT_SMTP_PORT="${MAILPIT_SMTP_PORT:-1126}" MAILPIT_UI_PORT="${MAILPIT_UI_PORT:-8126}"
compose=(docker compose -p "$project" -f "$repo_root/infra/docker-compose.yml")
env_file="${DEMO_ENV_FILE:-C:/DoAn/keys/demo-local.env}"
api_port="$API_PORT"
web_port="$WEB_PORT"
ollama_url="${OLLAMA_URL:-http://localhost:11434}"
tags_file="$(mktemp)"

do_reset=false; do_pull=false; show_secrets=false; do_build=true; do_down=false; do_lan=false; start_in=""; fast_hints=false; fast_review=false; fast_quiz=false; short_focus=false; whisper_volume=false; fast_speech=false; print_speech=false
while [[ $# -gt 0 ]]; do
  arg="$1"; shift
  case "$arg" in
    --start-in)
      start_in="${1:-}"; shift || true
      if ! [[ "$start_in" =~ ^[0-9]+$ ]] || (( start_in < 1 || start_in > 1440 )); then
        echo "--start-in cần số phút 1-1440 (ví dụ --start-in 16)." >&2; exit 2
      fi
      do_reset=true ;;
    --lan) do_lan=true ;;
    --fast-hints) fast_hints=true ;;
    --fast-review) fast_review=true ;;
    --fast-quiz) fast_quiz=true ;;
    --short-focus) short_focus=true ;;
    --fast-speech) fast_speech=true ;;
    --fast) fast_hints=true; fast_review=true; fast_quiz=true; short_focus=true ;;  # Đợt 16: KHÔNG kèm --fast-speech
    --whisper-volume) whisper_volume=true ;;
    --print-speech) print_speech=true ;;
    --reset) do_reset=true ;;
    --pull-models) do_pull=true ;;
    --show-passwords) show_secrets=true ;;
    --no-build) do_build=false ;;
    --down) do_down=true ;;
    -h|--help) awk 'NR == 1 { next } /^#/ { print; next } { exit }' "${BASH_SOURCE[0]}"; exit 0 ;;
    *) echo "Tham số không hợp lệ: $arg" >&2; exit 2 ;;
  esac
done
export MSYS_NO_PATHCONV=1

say() { printf '\n== %s\n' "$*"; }

# Chọn thư mục + model Whisper (tách hàm để --print-speech kiểm được không cần Docker — Đợt 16).
# Thư mục ứng viên: DEMO_WHISPER_CANDIDATES (cách nhau bởi dấu cách) hoặc repo rồi bản checkout chính.
chon_whisper() {
  local main_models="C:/DoAn/TutorPlatform/ai/models"
  local candidates="${DEMO_WHISPER_CANDIDATES:-$repo_root/ai/models $main_models}"
  # Whisper: ưu tiên thư mục đã có model lớn large-v3-turbo (repo này trước, rồi bản checkout chính
  # C:/DoAn/TutorPlatform), sau đó thư mục có ggml-base.bin. Đợt 16: trước đây worktree luôn lấy bản checkout chính
  # (chỉ có base) nên demo âm thầm chạy base dù repo đã tải turbo.
  if [[ -z "${WHISPER_MODELS_DIR:-}" ]]; then
    WHISPER_MODELS_DIR="${candidates%% *}"
    for d in $candidates; do
      if [[ -f "$d/ggml-large-v3-turbo-q5_0.bin" && -f "$d/ggml-base.bin" ]]; then WHISPER_MODELS_DIR="$d"; break; fi
    done
    if [[ ! -f "$WHISPER_MODELS_DIR/ggml-large-v3-turbo-q5_0.bin" && ! -f "$WHISPER_MODELS_DIR/ggml-base.bin" \
          && -z "${DEMO_WHISPER_CANDIDATES:-}" && -f "$main_models/ggml-base.bin" ]]; then
      WHISPER_MODELS_DIR="$main_models"
    fi
  fi
  export APP_WHISPER_MODELS_DIR="$WHISPER_MODELS_DIR"
  # Đợt 15: chọn model Whisper — lớn (large-v3-turbo q5_0) khi không chạy nhanh và đã tải, ngược lại base.
  if [[ -z "${APP_WHISPER_MODEL_FILE:-}" ]]; then
    if [[ "$fast_speech" != true && -f "$WHISPER_MODELS_DIR/ggml-large-v3-turbo-q5_0.bin" ]]; then
      export APP_WHISPER_MODEL_FILE="ggml-large-v3-turbo-q5_0.bin"
      export APP_WHISPER_THREADS="${APP_WHISPER_THREADS:-8}"
      echo "Whisper: large-v3-turbo (chính xác hơn, chậm hơn base). Nhanh hơn: chạy lại với --fast-speech."
    else
      export APP_WHISPER_MODEL_FILE="ggml-base.bin"
      if [[ "$fast_speech" == true ]]; then
        echo "Whisper: base (DEMO NHANH, sai từ nhiều hơn). Tắt: chạy lại không có --fast-speech."
      else
        echo "Whisper: base vì chưa có ggml-large-v3-turbo-q5_0.bin trong $WHISPER_MODELS_DIR (sai ~43% số từ thay vì ~7%)."
        echo "         Tải: ai/scripts/pull-whisper.sh --large-v3-turbo --vad (khoảng 550 MB), rồi chạy lại."
      fi
    fi
  fi
  if [[ -f "$WHISPER_MODELS_DIR/ggml-silero-v6.2.0.bin" ]]; then
    echo "Whisper: có model VAD Silero (lọc tiếng ồn/khoảng lặng)."
  else
    echo "Whisper: chưa có model VAD — chạy ai/scripts/pull-whisper.sh --vad để lọc tiếng ồn."
  fi
}

if [[ "$print_speech" == true ]]; then
  chon_whisper
  echo "APP_WHISPER_MODELS_DIR=$APP_WHISPER_MODELS_DIR"
  echo "APP_WHISPER_MODEL_FILE=$APP_WHISPER_MODEL_FILE"
  exit 0
fi

if [[ "$do_down" == true ]]; then
  "${compose[@]}" --profile app down
  echo "Đã dừng stack demo (dữ liệu giữ trong volume; xoá hẳn bằng --reset)."
  exit 0
fi

say "1. Docker"
if ! docker info >/dev/null 2>&1; then
  echo "Docker chưa chạy. Mở Docker Desktop rồi chạy lại." >&2
  exit 1
fi
echo "Docker sẵn sàng."

say "2. Bí mật (ngoài repo)"
# Từ chối đặt tệp bí mật bên trong repo (dễ bị commit nhầm).
case "$(cd "$(dirname "$env_file")" 2>/dev/null && pwd -W 2>/dev/null || dirname "$env_file")/" in
  "$repo_root"/*) echo "DEMO_ENV_FILE không được nằm trong repo ($repo_root)." >&2; exit 1 ;;
esac
umask 077
mkdir -p "$(dirname "$env_file")"
if [[ ! -f "$env_file" ]]; then
  {
    printf '%s=%s\n' APP_JWT_KEY "$(openssl rand -base64 48 | tr -d '\n')"
    printf '%s=%s\n' APP_ADMIN_PASSWORD "$(openssl rand -hex 9)Aa1"
    printf '%s=%s\n' APP_DEMO_PASSWORD "$(openssl rand -hex 9)Aa1"
  } > "$env_file"
  echo "Đã tạo $env_file (giá trị ngẫu nhiên)."
else
  echo "Dùng lại $env_file."
fi
set -a
# shellcheck disable=SC1090
source "$env_file"
set +a

say "3. Ollama và model AI"
if ! curl -fsS -m 5 "$ollama_url/api/tags" >"$tags_file" 2>/dev/null; then
  echo "Ollama chưa trả lời ở $ollama_url, thử khởi động..."
  if command -v ollama >/dev/null 2>&1; then
    (nohup ollama serve >/dev/null 2>&1 &) || true
    for _ in $(seq 1 20); do
      curl -fsS -m 3 "$ollama_url/api/tags" >"$tags_file" 2>/dev/null && break
      sleep 2
    done
  fi
fi
ai_ok=true
if [[ -s "$tags_file" ]]; then
  echo "Ollama đang chạy ở $ollama_url."
  models=(qwen2.5:7b-instruct nomic-embed-text)
  [[ "$fast_hints" == true || "$fast_review" == true || "$fast_quiz" == true ]] && models+=(qwen2.5:3b-instruct)
  for model in "${models[@]}"; do
    if grep -q "\"$model" "$tags_file"; then
      echo "Model $model: có."
    elif [[ "$do_pull" == true ]]; then
      echo "Tải model $model..."; ollama pull "$model"
    else
      echo "Model $model: THIẾU (chạy lại với --pull-models). Trợ giảng AI sẽ lỗi cho tới khi có."
      ai_ok=false
    fi
  done
else
  echo "Không kết nối được Ollama: trợ giảng AI sẽ báo ngoại tuyến (phần còn lại vẫn chạy)."
  ai_ok=false
fi
rm -f "$tags_file"

if [[ "$do_reset" == true ]]; then
  say "4. Đặt lại dữ liệu demo"
  "${compose[@]}" --profile app down -v
  echo "Đã xoá volume của project $project (CSDL dev tutorplatform ở cổng 5432 KHÔNG bị đụng)."
fi

say "4b. Cấu hình buổi thử"
chon_whisper
export APP_AI_CHAT_MODEL="${AI_CHAT_MODEL:-qwen2.5:7b-instruct}"
if [[ -f "$WHISPER_MODELS_DIR/${APP_WHISPER_MODEL_FILE:-ggml-base.bin}" ]]; then
  echo "Whisper: có model ở $WHISPER_MODELS_DIR (ghi lời giảng, hỏi bằng giọng nói)."
else
  echo "Whisper: KHÔNG thấy $WHISPER_MODELS_DIR/${APP_WHISPER_MODEL_FILE:-ggml-base.bin} — ghi lời giảng sẽ báo chưa sẵn sàng."
fi
echo "Model chat: $APP_AI_CHAT_MODEL."
export APP_AI_HOMEWORK_FAST="$fast_hints" APP_AI_REVIEW_FAST="$fast_review" APP_AI_LIVEQUIZ_FAST="$fast_quiz" APP_FOCUS_DEMO="$short_focus"
if [[ "$fast_quiz" == true ]]; then
  echo "Kiểm tra nhanh trong lớp: DEMO NHANH (qwen2.5:3b-instruct). Tắt: chạy lại không có --fast-quiz."
else
  echo "Kiểm tra nhanh trong lớp: qwen2.5:7b-instruct (mặc định, ~100-150 s trên GPU 4 GB)."
fi
if [[ "$fast_review" == true ]]; then
  echo "Bài ôn từ buổi học: DEMO NHANH (qwen2.5:3b-instruct). Tắt: chạy lại không có --fast-review."
else
  echo "Bài ôn từ buổi học: qwen2.5:7b-instruct (mặc định, ~2-3 phút trên GPU 4 GB, chạy nền có tiến trình)."
fi
if [[ "$fast_hints" == true ]]; then
  echo "Gợi ý bài tập: DEMO NHANH (qwen2.5:3b-instruct). Tắt: chạy lại không có --fast-hints."
else
  echo "Gợi ý bài tập: qwen2.5:7b-instruct (mặc định, chậm trên GPU 4 GB)."
fi
if [[ "$short_focus" == true ]]; then
  echo "Chế độ tập trung: DEMO 60 giây (app ghi \"Bắt đầu 1 phút\"). Tắt: chạy lại không có --short-focus."
fi

# Đợt 17: --reset không kèm --start-in => cả lớp nhóm lẫn buổi 1-1 bắt đầu sau 5 phút (phòng mở ngay vì mở trước 15 phút).
if [[ "$do_reset" == true && -z "$start_in" ]]; then start_in=5; fi
export APP_SEED_SOON_MINUTES="$start_in"
if [[ -n "$start_in" ]]; then
  echo "Lớp nhóm demo và buổi 1-1 (thầy Huy - Minh Anh) bắt đầu sau $start_in phút."
  echo "Phòng học mở 15 phút trước giờ bắt đầu."
fi

lan_ip=""
if [[ "$do_lan" == true ]]; then
  lan_ip="${LAN_IP:-}"
  if [[ -z "$lan_ip" ]] && command -v ipconfig >/dev/null 2>&1; then
    # IPv4 của card Wi-Fi (bỏ các card ảo "Local Area Connection*").
    lan_ip="$(ipconfig | tr -d '\r' | awk '/adapter Wi-Fi:/{w=1;next} /adapter/{w=0} w && /IPv4/{sub(/.*: /,"");print;exit}')"
  fi
  if [[ -z "$lan_ip" ]]; then
    echo "Không tự tìm được IP LAN; đặt LAN_IP=192.168.x.y rồi chạy lại." >&2; exit 1
  fi
  export API_BIND=0.0.0.0 WEB_BIND=0.0.0.0 APP_PUBLIC_HOST="$lan_ip"
  echo "API mở cho mạng LAN: http://$lan_ip:$api_port (cần mở cổng $api_port trên Windows Firewall, mạng Private)."
  echo "Web mở cho mạng LAN: http://$lan_ip:$web_port — khách quét mã QR \"Mời khách\" vào /khach/<mã> (mở cổng $web_port trên Firewall)."
  # #16 Kiểm tra toàn bộ (Đợt 9): stack demo có tài khoản mẫu + cổng thanh toán giả lập.
  echo "CẢNH BÁO: mọi máy cùng mạng gọi được API demo (tài khoản mẫu, thanh toán giả lập). Chỉ dùng --lan ở mạng tin cậy (Wi-Fi nhà/điểm phát của bạn), tắt bằng --down sau buổi demo." >&2
fi

if [[ "$whisper_volume" == true ]]; then
  compose+=(-f "$repo_root/infra/docker-compose.whisper-volume.yml")
  model_file="${APP_WHISPER_MODEL_FILE:-ggml-base.bin}"
  if [[ -f "$WHISPER_MODELS_DIR/$model_file" ]]; then
    # Đưa model qua stdin (tar) vào volume: không cần Docker gắn ổ đĩa máy.
    docker volume create "${project}_whisper_models" >/dev/null
    vad_file=()
    [[ -f "$WHISPER_MODELS_DIR/ggml-silero-v6.2.0.bin" ]] && vad_file=(ggml-silero-v6.2.0.bin)
    tar -C "$WHISPER_MODELS_DIR" -cf - "$model_file" ${vad_file[@]+"${vad_file[@]}"} |
      docker run --rm -i -v "${project}_whisper_models:/m" pgvector/pgvector:0.8.7-pg17 \
        sh -c 'tar -xf - -C /m && chmod -R a+rX /m' # API chạy bằng user app, không phải root
    echo "Whisper: đã chép $model_file vào volume ${project}_whisper_models."
  fi
fi

say "5. Dựng postgres, mailpit, api, web"
build_args=()
[[ "$do_build" == true ]] && build_args+=(--build)
"${compose[@]}" --profile app up -d "${build_args[@]}"

say "6. Chờ API sẵn sàng (migrate + seed demo có thể mất 1-2 phút lần đầu)"
for i in $(seq 1 90); do
  code="$(curl -s -o /dev/null -m 3 -w '%{http_code}' "http://localhost:$api_port/health" || true)"
  if [[ "$code" == "200" ]]; then echo "API /health = 200."; break; fi
  if [[ "$i" == 90 ]]; then
    echo "API chưa sẵn sàng sau 3 phút (health=$code). Xem: docker compose -p $project -f infra/docker-compose.yml logs api" >&2
    exit 1
  fi
  sleep 2
done
web_code="$(curl -s -o /dev/null -m 5 -w '%{http_code}' "http://localhost:$web_port/" || true)"
echo "Web / = $web_code."

say "SẴN SÀNG"
echo "Web:      http://localhost:$web_port"
echo "API:      http://localhost:$api_port   (health: /health)"
echo "Mailpit:  http://localhost:$MAILPIT_UI_PORT        (email xác nhận/quên mật khẩu)"
if [[ -n "$lan_ip" ]]; then
  echo "Điện thoại: APK trỏ http://$lan_ip:$api_port (cùng Wi-Fi với máy này)"
  echo "Khách (QR): http://$lan_ip:$web_port/khach/<mã 6 số>"
fi
echo "Admin:    admin@tutorplatform.local"
echo "Học viên: minhanh.nguyen@demo.tutorplatform.local, giabao.tran@demo.tutorplatform.local, khanhlinh.le@demo.tutorplatform.local"
echo "Gia sư:   lan.nguyen@demo.tutorplatform.local, quan.tran@demo.tutorplatform.local, phuc.le@demo.tutorplatform.local ..."
if [[ "$show_secrets" == true ]]; then
  echo "Đăng nhập admin: $APP_ADMIN_PASSWORD"
  echo "Đăng nhập học viên/gia sư demo (cùng một chuỗi): $APP_DEMO_PASSWORD"
else
  echo "Mật khẩu đăng nhập: nằm ở $env_file (chạy lại với --show-passwords để in)."
fi
[[ "$ai_ok" == true ]] || echo "LƯU Ý: AI chưa đủ điều kiện (xem mục 3)."
echo "Thanh toán dùng cổng giả lập (tiền giả). Dữ liệu demo dùng thời gian tương đối: nên --reset vào ngày quay."
