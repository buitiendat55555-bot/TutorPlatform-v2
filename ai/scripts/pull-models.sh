#!/usr/bin/env bash
# Tải model Ollama cho trợ giảng AI của TutorPlatform.
# Dùng ollama CLI trên máy nếu có; nếu không thì dùng container `ollama` trong infra/docker-compose.yml
# (cần chạy trước: docker compose -f infra/docker-compose.yml --profile ollama up -d).
#
# Cách dùng: ai/scripts/pull-models.sh [--small] [--embed-only] [--docker] [--help]
# Ghi đè tên model: CHAT_MODEL=... EMBED_MODEL=... ai/scripts/pull-models.sh
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
COMPOSE_FILE="$REPO_ROOT/infra/docker-compose.yml"

small=false
embed_only=false
force_docker=false

usage() {
  cat <<'USAGE'
Tải model Ollama cho TutorPlatform.

Tuỳ chọn:
  --small        Kéo qwen2.5:3b-instruct thay cho qwen2.5:7b-instruct (máy yếu, chỉ có CPU)
  --embed-only   Chỉ kéo model embedding, bỏ qua model chat
  --docker       Bắt buộc dùng container ollama trong Docker Compose (profile ollama)
  -h, --help     Hiện hướng dẫn này

Biến môi trường:
  CHAT_MODEL     Ghi đè model chat (mặc định qwen2.5:7b-instruct)
  EMBED_MODEL    Ghi đè model embedding (mặc định nomic-embed-text)
USAGE
}

for arg in "$@"; do
  case "$arg" in
    --small) small=true ;;
    --embed-only) embed_only=true ;;
    --docker) force_docker=true ;;
    -h | --help) usage; exit 0 ;;
    *) echo "Lỗi: tuỳ chọn không hợp lệ '$arg'." >&2; usage >&2; exit 2 ;;
  esac
done

default_chat="qwen2.5:7b-instruct"
if [[ "$small" == true ]]; then
  default_chat="qwen2.5:3b-instruct"
fi
chat_model="${CHAT_MODEL:-$default_chat}"
embed_model="${EMBED_MODEL:-nomic-embed-text}"

models=()
if [[ "$embed_only" != true ]]; then
  models+=("$chat_model")
fi
models+=("$embed_model")

if [[ "$force_docker" != true ]] && command -v ollama >/dev/null 2>&1; then
  mode="local"
  echo "Dùng Ollama cài trên máy ($(command -v ollama))."
else
  mode="docker"
  if ! command -v docker >/dev/null 2>&1; then
    echo "Lỗi: không tìm thấy 'ollama' lẫn 'docker' trong PATH. Hãy cài Ollama hoặc Docker." >&2
    exit 1
  fi
  if [[ -z "$(docker compose -f "$COMPOSE_FILE" --profile ollama ps -q ollama 2>/dev/null)" ]]; then
    echo "Lỗi: container ollama chưa chạy. Hãy chạy trước:" >&2
    echo "  docker compose -f infra/docker-compose.yml --profile ollama up -d" >&2
    exit 1
  fi
  echo "Dùng Ollama trong Docker Compose (service ollama)."
fi

for model in "${models[@]}"; do
  echo "==> Đang tải model: $model"
  if [[ "$mode" == "local" ]]; then
    ollama pull "$model"
  else
    docker compose -f "$COMPOSE_FILE" --profile ollama exec ollama ollama pull "$model"
  fi
done

echo "Hoàn tất. Kiểm tra: curl http://localhost:11434/api/tags"
