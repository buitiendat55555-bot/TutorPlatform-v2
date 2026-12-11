# Kế hoạch gộp nhánh `feat/lop-hoc-tuong-tac` vào `main`

> Tài liệu chuẩn bị (Đợt 7, 2026-12-05). **Chưa gộp, chưa deploy.** Người gộp làm theo thứ tự dưới đây. Mọi lệnh đụng
> Neon/Render chạy tay bởi chủ dự án, không chạy tự động.

## 1. Hiện trạng nhánh

- Nhánh rẽ từ `main` ở `ecff33e`; `main` chưa có commit mới nào kể từ đó ⇒ gộp là **fast-forward**, không xung đột.
- Nội dung: Đợt 0–7 (lớp học tương tác: lời giảng Whisper, "Em chưa hiểu", tóm tắt tự động, lớp nhóm WebRTC mesh, kiểm tra
  nhanh, chụp bài tập + gợi ý hai lượt có máy giải và đối chiếu đề, học tập trung, thẻ ôn Leitner, bài ôn từ buổi học...).
- Kiểm tra trước khi gộp: `git fetch && git log --oneline origin/main..feat/lop-hoc-tuong-tac | wc -l` và
  `git merge-base --is-ancestor origin/main feat/lop-hoc-tuong-tac && echo ff-ok`.

## 2. Migration cần chạy trên Neon (theo thứ tự)

Migration cuối của `main`: `20261124130616_AddStoredFiles`. Nhánh thêm **4 migration**, áp đúng thứ tự (bundle tự làm):

| # | Migration | Thay đổi | Ảnh hưởng dữ liệu cũ |
|---|---|---|---|
| 1 | `20261128073750_AddLectureSegments` | Bảng `lecture_segments` (lời giảng đã chép theo đoạn) + 3 index, FK tới `booking_sessions`, `users` | Không — chỉ thêm bảng |
| 2 | `20261128160923_AddGroupClasses` | Bảng `group_classes`, `group_class_enrollments` (+ 8 index, CHECK); `whiteboard_snapshots.booking_session_id` và `lecture_segments.booking_session_id` thành **nullable**, thêm cột `group_class_id` (nullable, FK) và CHECK `num_nonnulls(booking_session_id, group_class_id) = 1` | Dòng `whiteboard_snapshots` cũ có `booking_session_id` ⇒ thoả CHECK (đã thử, mục 4) |
| 3 | `20261204164654_AddFocusSessions` | Bảng `focus_sessions` + index, unique một phiên đang chạy mỗi người | Không — chỉ thêm bảng |
| 4 | `20261211165026_AddMessageClientId` (Đợt 10) | Cột `messages.client_message_id` (varchar 64, nullable) + unique một phần `(conversation_id, sender_id, client_message_id) WHERE client_message_id IS NOT NULL` — chống gửi trùng khi gửi lại | Không — tin cũ để `NULL`, không vướng unique |

Cách áp (giống `deploy.yml`, bundle idempotent — migration đã có trong `__EFMigrationsHistory` thì bỏ qua):

```bash
# 1) Trước tiên: xem Neon đang ở đâu (chỉ đọc). Kỳ vọng dòng cuối 20261124130616_AddStoredFiles.
#    SELECT migration_id FROM "__EFMigrationsHistory" ORDER BY 1 DESC LIMIT 3;   (cột snake_case)
# 2) Sao lưu: tạo branch Neon (Neon Console → Branches → Create branch từ main) làm điểm quay lại.
# 3) Áp migration bằng chuỗi kết nối DIRECT (không qua pooler):
docker build -f infra/Dockerfile.api --target migrate -t tutorplatform-migrate .
docker run --rm tutorplatform-migrate --connection "<NEON_DIRECT_CONNECTION>"
# hoặc: infra/scripts/neon-migrate.sh --dry-run rồi chạy thật (script tự đọc bí mật, không in ra).
# 4) Kiểm: dòng cuối __EFMigrationsHistory = 20261211165026_AddMessageClientId.
```

Nếu Neon **chưa** ở `AddStoredFiles` (ví dụ còn thiếu migration của `main`), bundle sẽ áp luôn các migration thiếu theo thứ
tự — vẫn đúng, nhưng nên đọc lại `docs/DEPLOY-CHECKLIST.md` vì có thể Render cũng đang chạy bản cũ hơn `main`.

## 3. Cấu hình mới trên Render

Nhánh **không thêm biến bắt buộc nào**: mọi khoá mới có mặc định an toàn trong `appsettings.json` /
`appsettings.Production.json`. Bảng dưới để biết có gì, và cái gì **không được** bật trên Render.

| Khoá | Mặc định | Render (Production) | Ghi chú |
|---|---|---|---|
| `Focus__DemoMode` | `false` | **Không đặt** | Bật ở Production ⇒ API **từ chối khởi động** (cố ý, `FocusSettingsFactory`). Chỉ cho stack local `--short-focus` |
| `AI__Homework__FastDemo` | `false` | Không đặt | `true` ⇒ gợi ý bài tập dùng 3B (nhanh, kém đúng hơn) |
| `AI__Homework__FastModel` | `qwen2.5:3b-instruct` | Không đặt | Bắt buộc khác rỗng khi `FastDemo=true` |
| `AI__Vision__Model` | `qwen2.5vl:3b` | Tuỳ chọn | Model đọc ảnh đề bài; phải `ollama pull` trên máy chạy Ollama sau Cloudflare Tunnel, thiếu thì `POST /api/ai/homework/read` trả 503 |
| `AI__Vision__MaxBytes`, `AI__Vision__MaxOutputTokens` | 6 MiB, 600 | Không đặt | |
| `AI__Speech__Enabled` | `false` ở Production | Giữ `false` | Render free không có model Whisper ⇒ ghi lời giảng, hỏi bằng giọng nói, "Em chưa hiểu" theo lời giảng, tóm tắt/bài ôn từ lời giảng **không chạy trên cloud** (API trả 503/400 rõ ràng). Chỉ demo trên stack local |
| `Seed__SoonStartInMinutes` | trống | Không đặt | Chỉ cho seed demo local |
| `Classroom__IceServers` | STUN Google | Nên thêm TURN nếu demo lớp nhóm qua mạng di động | WebRTC mesh: hai máy sau NAT đối xứng không thấy nhau nếu chỉ có STUN |

Không cần đổi `render.yaml`. Docker image Render dựng từ `infra/Dockerfile.api` đã chép `ai/prompts` (có prompt mới
`homework-plan`, `homework-verify`); thiếu prompt bắt buộc ⇒ API dừng lúc khởi động (`PromptIds.Required`), nên bước
kiểm `/health` sau deploy sẽ bắt được.

Web (Cloudflare Pages): không có biến mới; `schema.ts` đã sinh lại theo API nhánh.

## 4. Kiểm thử migration trên CSDL local (đã chạy)

Script `infra/scripts/test-migrations-local.sh` (chạy lại được): dựng bundle của nhánh và của `origin/main` (worktree tạm),
chạy trên container `pgvector/pgvector:0.8.7-pg17` mới tinh trong mạng Docker `--internal` (không ra Internet, không đụng
Neon; mật khẩu Postgres sinh ngẫu nhiên mỗi lần). Chạy lúc 14:10 UTC 2026-12-05, mọi bước báo `Done.`:

| Bước | Kết quả |
|---|---|
| A1. CSDL trống → bundle nhánh | 29 migration, cuối `20261204164654_AddFocusSessions`; có đủ 4 bảng mới (`lecture_segments`, `group_classes`, `group_class_enrollments`, `focus_sessions`) và 2 CHECK `ck_*_room` |
| A2. Chạy lại bundle nhánh | vẫn 29 — không áp lại gì (idempotent) |
| B1. CSDL trống → bundle **main** | 26 migration, cuối `20261124130616_AddStoredFiles` (giả lập Neon hiện tại) |
| B2. Thêm 1 dòng `whiteboard_snapshots` kiểu cũ (buổi 1-1) | 1 dòng |
| B3. Bundle nhánh nâng cấp từ main | 29 migration; dòng cũ giữ nguyên `booking_session_id`, `group_class_id = null`, qua CHECK mới |
| C1. Quay lại `AddStoredFiles` (Down 3 migration) | 26 migration; 4 bảng mới bị xoá; dòng `whiteboard_snapshots` cũ vẫn còn |
| C2. Áp lại toàn bộ | 29 migration |
| D1–D2. Có 1 đoạn lời giảng **lớp nhóm** rồi Down (chạy tay, cùng cách dựng) | **Lỗi** ở Down của `AddGroupClasses` (`booking_session_id` trở lại NOT NULL); dừng ở 28 migration — `AddFocusSessions` đã gỡ; mỗi migration một transaction nên CSDL vẫn nhất quán |
| D3. Xoá dòng lớp nhóm như mục 6 rồi Down lại | 26 migration, cuối `AddStoredFiles` |

Ghi chú: mỗi lần chạy, bundle in `Error: libgssapi_krb5.so.2: cannot open shared object file` — Npgsql thử nạp thư viện
Kerberos không có trong image `runtime-deps`; không ảnh hưởng (đăng nhập bằng mật khẩu), bundle vẫn `Done.`. Chạy trên Neon
cũng sẽ thấy dòng này, đừng nhầm là migration lỗi.

## 5. Rủi ro

| Rủi ro | Mức | Giảm thiểu |
|---|---|---|
| Migration 2 khoá bảng `whiteboard_snapshots` khi đổi nullable + thêm CHECK | Thấp (bảng nhỏ, vài giây) | Chạy lúc không có lớp học; CHECK đã thử với dữ liệu cũ |
| Render chạy bản mới trước khi migration xong ⇒ lỗi 500 ở bảng mới | Trung bình | Đúng thứ tự `deploy.yml`: migrate → deploy hook; `Database__MigrateOnStartup=false` giữ nguyên |
| Tính năng AI mới (Whisper, model thị giác, 3 lượt gợi ý bài tập) chậm/không có trên cloud | Cao về trải nghiệm, không hỏng dữ liệu | Demo các tính năng này trên stack local (`infra/scripts/demo-local.sh --lan`); trên cloud API trả lỗi tiếng Việt rõ ràng |
| Gợi ý bài tập 7B chậm hơn (3 lượt, ~90–120 s trên GPU 4 GB); Render gọi Ollama qua Cloudflare Tunnel, mà Cloudflare thường cắt một yêu cầu HTTP chờ quá ~100 s (lỗi 524) | Trung bình | Mỗi lượt gọi Ollama là một yêu cầu riêng (thường 20–60 s) nên phần lớn dưới ngưỡng; app chờ tối đa 380 s. **Chưa thử thật**; nếu gặp 524 thì bật `AI__Homework__FastDemo=true` (3B) cho bản cloud |
| Lớp nhóm WebRTC mesh qua NAT di động | Trung bình | Thêm TURN (mục 3); 1-1 vẫn dùng cơ chế cũ |
| `Focus__DemoMode` bị bật nhầm trên Render | Thấp | API không khởi động ⇒ `/health` đỏ, phát hiện ngay; xoá biến là chạy lại |
| Quay lại sau khi đã có dữ liệu lớp nhóm | Trung bình | Xem mục 6: phải xoá dòng lớp nhóm trước khi Down migration 2 |

## 6. Cách quay lại

**Ưu tiên 1 — quay lại cả CSDL** (sạch nhất): dùng branch Neon đã tạo ở mục 2 bước 2 (Neon → Branches → *Reset from
parent* / đổi chuỗi kết nối Render sang branch sao lưu), rồi deploy lại commit `main` cũ (`ecff33e`) trên Render
(Manual Deploy → chọn commit). Mất dữ liệu phát sinh sau khi gộp.

**Ưu tiên 2 — giữ dữ liệu cũ, gỡ 3 migration** bằng chính bundle của nhánh:

```bash
# Nếu đã có lớp nhóm: các dòng chỉ có group_class_id sẽ làm Down của AddGroupClasses lỗi (booking_session_id NOT NULL).
#   DELETE FROM lecture_segments WHERE group_class_id IS NOT NULL;
#   DELETE FROM whiteboard_snapshots WHERE group_class_id IS NOT NULL;
docker run --rm tutorplatform-migrate 20261124130616_AddStoredFiles --connection "<NEON_DIRECT_CONNECTION>"
```

Sau đó deploy lại `main` cũ trên Render. Down xoá bảng `lecture_segments`, `group_classes`, `group_class_enrollments`,
`focus_sessions` (mất lời giảng, lớp nhóm, phiên tập trung) — dữ liệu khác giữ nguyên (đã thử ở mục 4, bước C).

**Quay lại code** (chưa deploy): `git revert -m 1 <merge>` hoặc, vì là fast-forward, `git reset --hard ecff33e` trên một
nhánh mới rồi mở PR — không force-push `main`.
