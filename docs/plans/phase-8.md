# Kế hoạch giai đoạn 8 — Hoàn thiện + triển khai miễn phí

Lập bởi agent Plan (Opus), chỉnh nhẹ khi lưu. Làm tuần tự theo phụ thuộc. Mỗi task: test trước → code → build + test + lint phần đã sửa → (UI) chụp ảnh soi lại → commit nhỏ, Conventional Commits tiếng Việt. Test backend chạy bằng `backend/scripts/test-in-docker.sh` (Smart App Control chặn DLL và `flutter_tester` trên máy); Flutter chạy trong container Flutter 3.47.9. Không đọc `.env` thật. Thêm thư viện thì tra context7 / microsoft-learn trước.

**Mục tiêu:** repo ở trạng thái "chỉ còn điền khoá là deploy được": đủ tệp cấu hình, workflow chỉ chạy khi có secrets, dữ liệu demo đẹp, mục hoãn của GĐ7 đáng làm đã làm, có tài liệu bảo vệ + báo cáo + số đo hiệu năng/bảo mật thật.

**Tiêu chí xong:** checklist `security-auditor` không còn Nghiêm trọng/Cao; báo cáo đủ chương; CI hiện tại vẫn xanh; `docs/DEPLOY-CHECKLIST.md` liệt kê đủ việc cần tài khoản.

## Hiện trạng đã kiểm
- `infra/Dockerfile.api` có `libgomp1`; thiếu user không root, HEALTHCHECK, cổng theo `PORT`; CI chưa build image.
- `Program.cs` chưa có `UseForwardedHeaders` (ghi chú để dành ở `RateLimiting.cs`). Thiếu nó thì rate limit theo IP và `vnp_IpAddr` sai khi sau proxy Render.
- Khoá chuỗi kết nối là `ConnectionStrings:Default`; skill `deploy-mien-phi` ghi nhầm `DefaultConnection` và `backend/Dockerfile`.
- Chưa có `appsettings.Production.json`, `render.yaml`, `web/public/_headers`, `_redirects`, `deploy.yml`, workflow APK, `docs/diagrams/`, `docs/bao-cao/`; chưa có biểu mẫu của trường.
- T4/L3: chống trùng tài liệu tìm-rồi-chèn, index `(OwnerId, Sha256)` không unique; hạn mức dung lượng SUM-rồi-chèn ⇒ race. Hạn mức lượt AI đã upsert nguyên tử.
- Admin AI overview không cần migration (`AiMessage.TtftMs`, `AiUsageDaily` có sẵn).
- Seed demo: 3 học viên, 6 gia sư, ~8 booking; chưa có dữ liệu AI; URL video giả; thời gian tính theo lúc seed.
- `docker compose up` chưa dựng api + web.

## Task 1 — Backend sẵn sàng production (backend-dotnet)
`UseForwardedHeaders` đầu pipeline khi `ForwardedHeaders:Enabled=true` (ForwardLimit=1; ghi rủi ro giả mạo header). `appsettings.Production.json` không bí mật (MigrateOnStartup=false, Seed:Demo=false, Whisper tắt mềm, log hợp lý). Dockerfile: non-root, thư mục uploads ghi được, cổng theo `PORT`, HEALTHCHECK `/health`; tách `curl` sang target `offline`; stage bundle migration (`dotnet ef migrations bundle`). **Xong khi:** integration test X-Forwarded-For; test xanh trong Docker; `docker build` thành công; `PORT=10000` thì `/health` 200; `whoami` ≠ root; compose offline + `offline-smoke.sh` vẫn đạt.

## Task 2 — Sửa race T4/L3 (backend-dotnet)
Unique `(OwnerId, BookingId, Sha256)` `NULLS NOT DISTINCT`; migration gộp bản trùng trước (giữ bản cũ nhất, dời chunk); bắt `23505` ⇒ trả bản đã có và xoá tệp mới lưu; hạn mức dung lượng trong transaction với `pg_advisory_xact_lock`. **Xong khi:** integration test song song (5 upload cùng file ⇒ 1 bản ghi; N upload sát hạn mức không vượt), chạy lặp 3 lần xanh. **Không tự `database update` lên DB dev** — cần người dùng xác nhận.

## Task 3 — Admin AI overview (backend-dotnet → web-react)
`GET /api/admin/ai/overview?days=7` (Admin): trạng thái Ollama/model, số yêu cầu theo ngày, TTFT p50/p95, số Moderated/Failed/Cancelled, tài liệu theo trạng thái; **không trả nội dung**. Trang web admin (thẻ số liệu, bảng ngày) 1440/390 sáng/tối. **Xong khi:** unit + integration (Admin 200, Student/Tutor 403, chưa đăng nhập 401, payload không có nội dung), vitest, ảnh `docs/screenshots/phase-8/`.

## Task 4 — Ngăn trợ giảng trong phòng học, web (web-react)
Nút "Trợ giảng" mở Sheet bên phải (bottom sheet ở 390); hội thoại riêng tư gắn `bookingId`, không phát qua hub; dừng stream khi đóng/rời phòng. **Xong khi:** vitest, 1 Playwright với `AI__Provider=Fake`, ảnh, axe sạch. Mobile để backlog (không kiểm được UI).

## Task 5 — Dữ liệu demo đẹp + script reset (backend-dotnet, ai-local)
12–15 gia sư phủ môn/cấp, giá 150k–500k, 1–2 hồ sơ chờ duyệt, video `null`; booking tương đối theo thời điểm seed (sắp tới trong 1 giờ, chờ xác nhận, đã hoàn thành có đánh giá, khiếu nại, rút tiền chờ duyệt); AI: 1–2 tài liệu ghi chú + 1 quiz + 1 bộ flashcard mỗi học viên demo; `infra/scripts/reset-demo.{sh,ps1}` (hỏi xác nhận). **Xong khi:** seed idempotent, sổ cái cân, E2E hiện có xanh, bảng tài khoản demo trong README (mật khẩu từ user-secrets/env).

## Task 6 — Hardening web cho Cloudflare Pages (web-react, security-auditor)
`_headers` sinh lúc build theo `VITE_API_BASE_URL` (CSP có `connect-src` API + `wss://`, Referrer-Policy, nosniff, Permissions-Policy, frame-ancestors, form-action VNPay), `_redirects` SPA, `.env.production.example`. **Xong khi:** `dist/_headers` đúng origin; Playwright qua proxy áp header không có lỗi CSP ở trang chính, phòng học, trợ giảng (SSE), giả lập thanh toán.

## Task 7 — Tệp triển khai + workflow (backend-dotnet, mobile-flutter, security-auditor)
`render.yaml`; `infra/.env.production.example`; `infra/tunnel/` (Caddy kiểm header bí mật + cloudflared); profile `app` trong compose (api + web nginx); job build image trong CI (không push); `deploy.yml` (mẫu preflight, skip khi thiếu secrets); `release-apk.yml` (tag `v*`, skip khi thiếu keystore); ghim action theo SHA, permissions tối thiểu. **Xong khi:** `actionlint` sạch, `docker compose config -q`, `--profile app up` đăng nhập demo được, Caddy 401/200 đúng, CI PR xanh với deploy/release skip.

## Task 8 — Đo hiệu năng thật (qa-tester)
k6 qua Docker, 20 VU × 2 phút trên các endpoint đọc chính (login đo riêng); có kịch bản song song AI. Vượt ngưỡng ⇒ EXPLAIN + index qua migration. **Xong khi:** bảng p50/p95/p99 thật + cấu hình máy trong `perf/README.md` và PROGRESS; không đạt thì ghi rõ, không chỉnh số.

## Task 9 — Security audit + dọn code (security-auditor, code-reviewer)
OWASP Top 10 + checklist GĐ5/GĐ6; quét `dotnet list package --vulnerable`, `npm audit --omit=dev`, osv-scanner `pubspec.lock`, gitleaks, trivy image (đều bằng Docker). **Xong khi:** `docs/security-audit-phase-8.md` không còn Nghiêm trọng/Cao; build `-warnaserror`, csharpier, eslint, dart format/analyze sạch; test xanh.

## Task 10 — Tài liệu chạy, triển khai, sơ đồ, bảo vệ
`README.md`, `docs/HUONG-DAN-CHAY.md`, `docs/DEPLOY-CHECKLIST.md`, `docs/diagrams/*` (Mermaid: use case, ERD, kiến trúc, triển khai, sequence đặt lịch/IPN/RAG/SignalR, state booking), `docs/bao-ve/{kich-ban-demo,cau-hoi-du-kien}.md`. **Xong khi:** Mermaid render được, link nội bộ tồn tại, lệnh README chạy thật. Skill `deploy-mien-phi` nằm trong `.claude/` nên **không tự sửa**; ghi các chỗ sai vào checklist cho người dùng.

## Task 11 — Báo cáo đồ án + outline slide
`docs/bao-cao/` (5 chương + phụ lục) và `slide-outline.md` (15–20 slide). Mọi số liệu trích từ PROGRESS/ADR 0014/`perf/results`; TTFT chưa đạt nói thẳng. Chưa xuất Word vì chưa có biểu mẫu trường.

## Task 12 — Kiểm tra tổng + chốt
`/check` toàn bộ (Docker), compose app + offline smoke, test đồng thời lặp 3 lần. ROADMAP ◐ cho tới khi người dùng deploy thật; PROGRESS số thật; ADR `0015-trien-khai-mien-phi.md`. PR → CI xanh → merge. Dừng, báo danh sách DEPLOY-CHECKLIST.

**Thứ tự:** 1 → 2 → 3 → 4 → 5 → 6 → 7 → (8 ∥ 10) → 9 → 11 → 12.

## Rủi ro chung
Thời gian tương đối trong seed làm demo cũ đi ⇒ chạy `reset-demo` sáng ngày bảo vệ. RAM 16 GB: đo k6 cùng Ollama 7B có thể swap ⇒ dùng 3B/Fake và ghi rõ. Render free ngủ: job nền chỉ chạy khi thức (dựa trên trạng thái DB). Đĩa Render tạm: tệp tải lên mất khi khởi động lại tới khi có Cloudinary. SSE qua proxy có thể bị đệm: kiểm khi deploy thật.

## Việc cần người dùng (chi tiết trong `docs/DEPLOY-CHECKLIST.md`)
Neon (pooled + direct, pgvector ≥ 0.8, btree_gist), Render (từ `render.yaml`, deploy hook), Cloudflare Pages, Cloudflare Tunnel, VNPay sandbox (TmnCode/HashSecret/IPN), Brevo/Google ClientId/Cloudinary/FCM/Sentry (tuỳ chọn), keystore Android, biểu mẫu báo cáo của trường, mẫu giọng nói thật, xác nhận áp migration Task 2 lên DB dev, sửa skill `deploy-mien-phi`.

## Cố ý không làm
Viewer tài liệu trong app (rủi ro XSS/sniffing, pdf.js nặng, DOCX không hiển thị được; trích dẫn + tải về đủ cho demo). Trợ giảng phòng học trên mobile (không kiểm được UI). Cài đặt Cloudinary/FCM/Sentry/Google login (không kiểm chứng được khi chưa có tài khoản; ghi backlog). Redis backplane, cron giữ Render thức. Tự deploy, tự tạo tài khoản, đọc `.env` thật, tắt mạng hay bảo mật máy.
