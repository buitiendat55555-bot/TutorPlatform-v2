#!/usr/bin/env bash
# Kiểm thử migration Đợt 7 trên Postgres + pgvector cục bộ (container tạm, mạng riêng, không đụng Neon):
#  A. CSDL trống -> bundle nhánh (toàn bộ migration) -> chạy lại (không còn gì để áp)
#  B. CSDL ở trạng thái main (bundle main) + 1 dòng whiteboard_snapshots cũ -> bundle nhánh nâng cấp
#  C. Quay lại: bundle nhánh về 20261124130616_AddStoredFiles (Down của 3 migration mới), rồi áp lại
set -uo pipefail
REPO=$(git rev-parse --show-toplevel)
WT=$(mktemp -d)/main-wt
NET=tp-migtest
PG=tp-migtest-pg
SECRET=$(openssl rand -hex 12) # sinh mỗi lần chạy, chỉ sống trong container tạm
PWKEY=Password
CONN="Host=$PG;Port=5432;Database=tp;Username=postgres;${PWKEY}=${SECRET}"
psql() { docker exec -i "$PG" psql -U postgres -d tp -v ON_ERROR_STOP=1 -qAt "$@"; }
step() { echo; echo "=== $* ($(date -u +%H:%M:%S) UTC)"; }

step "Dựng bundle nhánh"
docker build -q -f "$REPO/infra/Dockerfile.api" --target migrate -t tp-migrate:branch "$REPO" || exit 1

step "Dựng bundle main (worktree origin/main)"
git -C "$REPO" fetch -q origin main
rm -rf "$WT"; git -C "$REPO" worktree add -f --detach "$WT" origin/main -q
docker build -q -f "$WT/infra/Dockerfile.api" --target migrate -t tp-migrate:main "$WT" || exit 1
git -C "$REPO" worktree remove --force "$WT"

fresh() {
  docker rm -f "$PG" >/dev/null 2>&1
  docker network inspect "$NET" >/dev/null 2>&1 || docker network create --internal "$NET" >/dev/null
  docker run -d --name "$PG" --network "$NET" -e POSTGRES_PASSWORD="$SECRET" -e POSTGRES_DB=tp pgvector/pgvector:0.8.7-pg17 >/dev/null
  until docker exec "$PG" pg_isready -U postgres -d tp >/dev/null 2>&1; do sleep 1; done
  sleep 2
}
bundle() { local tag=$1; shift; docker run --rm --network "$NET" "tp-migrate:$tag" "$@" --connection "$CONN"; }
history() { psql -c "SELECT count(*) || ' migration, cuối: ' || max(migration_id) FROM \"__EFMigrationsHistory\""; }

step "A1. CSDL trống -> bundle nhánh"
fresh
bundle branch --verbose 2>&1 | grep -E "Applying migration|Done|rror" | sed 's/^/  /'
history
psql -c "SELECT string_agg(table_name, ', ' ORDER BY table_name) FROM information_schema.tables WHERE table_name IN ('lecture_segments','group_classes','group_class_enrollments','focus_sessions')"
psql -c "SELECT string_agg(conname, ', ' ORDER BY conname) FROM pg_constraint WHERE conname LIKE 'ck_%_room'"
step "A2. Chạy lại bundle nhánh (phải không còn gì để áp)"
bundle branch --verbose 2>&1 | grep -E "Applying migration|No migrations|already up to date|Done|rror" | sed 's/^/  /'
history

step "B1. CSDL trống -> bundle main (giả lập Neon đang ở main)"
fresh
bundle main 2>&1 | grep -E "Done|rror" | sed 's/^/  /'
history
step "B2. Thêm 1 ảnh chụp bảng trắng của buổi 1-1 (dữ liệu cũ phải qua được CHECK mới)"
psql <<'SQL'
SET session_replication_role = replica;
INSERT INTO whiteboard_snapshots (id, booking_session_id, created_by, data, reason, stroke_count, created_at)
VALUES ('00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-0000000000b1',
        '00000000-0000-0000-0000-0000000000c1', '{"strokes":[]}', 'manual', 0, now());
SQL
psql -c "SELECT count(*) || ' dòng whiteboard_snapshots' FROM whiteboard_snapshots"
step "B3. Bundle nhánh nâng cấp từ main"
bundle branch --verbose 2>&1 | grep -E "Applying migration|Done|rror" | sed 's/^/  /'
history
psql -c "SELECT 'dòng cũ: booking_session_id=' || (booking_session_id IS NOT NULL) || ', group_class_id=' || coalesce(group_class_id::text,'null') FROM whiteboard_snapshots"

step "C1. Quay lại 20261124130616_AddStoredFiles (Down 3 migration mới)"
bundle branch 20261124130616_AddStoredFiles --verbose 2>&1 | grep -E "Reverting migration|Done|rror" | sed 's/^/  /'
history
psql -c "SELECT coalesce(string_agg(table_name, ', '), '(không còn bảng mới)') FROM information_schema.tables WHERE table_name IN ('lecture_segments','group_classes','group_class_enrollments','focus_sessions')"
psql -c "SELECT count(*) || ' dòng whiteboard_snapshots sau khi quay lại' FROM whiteboard_snapshots"
step "C2. Áp lại toàn bộ"
bundle branch --verbose 2>&1 | grep -E "Applying migration|Done|rror" | sed 's/^/  /'
history

docker rm -f "$PG" >/dev/null; docker network rm "$NET" >/dev/null
echo; echo "Đã dọn container/mạng tạm."
