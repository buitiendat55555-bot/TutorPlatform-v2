#!/usr/bin/env bash
# Chạy bộ đánh giá AI (ai/eval, Category=AI) trong container .NET SDK, nối Ollama trên máy chủ qua host.docker.internal.
# Dùng khi máy dev chặn chạy exe test (Smart App Control). Ghi kết quả vào ai/eval/results/ (commit tệp .json).
#
#   backend/scripts/eval-in-docker.sh
#   AI__ChatModel=qwen2.5:3b-instruct EVAL_TAG=thu-nghiem backend/scripts/eval-in-docker.sh
#
# Biến môi trường được chuyển vào container: AI__Endpoint (mặc định http://host.docker.internal:11434), AI__ChatModel,
# AI__EmbeddingModel, AI__EmbeddingDimensions, AI__Temperature, AI__Rag__*, EVAL_TAG. Tiến độ ghi ở ai/eval/results/progress.log.
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
image="${DOTNET_SDK_IMAGE:-mcr.microsoft.com/dotnet/sdk:10.0}"
host_override="${TESTCONTAINERS_HOST_OVERRIDE:-host.docker.internal}"
mkdir -p "$repo_root/ai/eval/results"

env_args=(-e "AI__Endpoint=${AI__Endpoint:-http://host.docker.internal:11434}" -e RUN_AI_TESTS=1 -e EVAL_PROGRESS=/results/progress.log)
for name in AI__ChatModel AI__EmbeddingModel AI__EmbeddingDimensions AI__Temperature AI__Rag__MaxDistance AI__Rag__TopK \
  AI__Rag__Hybrid AI__Rag__MaxContextChars AI__Rag__ChunkChars AI__Rag__OverlapChars EVAL_TAG EVAL_ONLY EVAL_FILTER EVAL_CASES \
  AI__Speech__Threads EVAL_WER_CONFIGS QUIZ_QUALITY_MODE QUIZ_RUNS; do
  if [[ -n "${!name:-}" ]]; then
    env_args+=(-e "$name=${!name}")
  fi
done

# Model Whisper (ai/models, gitignore) mount chỉ đọc để SpeechEvalTests chạy được; không có thì test giọng nói báo thiếu model.
mount_args=()
if [[ -f "$repo_root/ai/models/ggml-base.bin" ]]; then
  mount_args=(-v "$repo_root/ai/models:/models:ro")
  env_args+=(-e "AI__Speech__ModelPath=${AI__Speech__ModelPath:-/models/ggml-base.bin}")
fi

export MSYS_NO_PATHCONV=1

docker run --rm \
  -v "$repo_root:/src:ro" \
  -v "$repo_root/ai/eval/results:/results" \
  -v /var/run/docker.sock:/var/run/docker.sock \
  -v tutorplatform-nuget:/root/.nuget/packages \
  ${mount_args[@]+"${mount_args[@]}"} \
  --add-host host.docker.internal:host-gateway \
  -e TESTCONTAINERS_HOST_OVERRIDE="$host_override" \
  -e DOTNET_NOLOGO=true \
  -e DOTNET_CLI_TELEMETRY_OPTOUT=true \
  "${env_args[@]}" \
  "$image" \
  bash -c "set -uo pipefail
    mkdir /w && cd /src
    tar --exclude='*/bin' --exclude='*/obj' --exclude='ai/models' --exclude='ai/eval/results' -cf - backend ai .config global.json .editorconfig | tar -xf - -C /w
    cd /w
    dotnet tool restore
    # Whisper.net (CPU) cần OpenMP (libgomp.so.1) mà image .NET SDK không có sẵn.
    (apt-get update -qq && apt-get install -y -qq libgomp1) >/dev/null 2>&1
    dotnet test backend/tests/TutorPlatform.AiEvalTests --filter \"\${EVAL_FILTER:-Category=AI}\" --logger 'console;verbosity=detailed'
    status=\$?
    cp -f /w/ai/eval/results/*.json /results/ 2>/dev/null || true
    exit \$status"
