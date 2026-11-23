# Đưa nhánh `hoan-thien-do-an` lên cloud tối nay (từng lệnh, theo thứ tự)

Chạy trong **Git Bash** tại gốc repo `C:\DoAn\TutorPlatform`. Mọi khoá lấy từ `C:\DoAn\deploy-secrets.txt` (ngoài repo); các lệnh dưới **không in khoá**. Thứ tự quan trọng: **migration trước, API sau, web sau cùng** (API mới cần cột/bảng mới; web mới cần API mới).

## Trạng thái kiểm chứng (nói thẳng)

- Test toàn nhánh (lần chạy cuối): backend 2863 đạt (unit 1773 + integration 1064 + AiEval 26), web vitest 630/630, mobile 778 đạt (20 bỏ qua là golden gắn tag `screenshots`), E2E Playwright 110/110 (+ `playwright.pages.config.ts` 5/5).
- **Thử áp migration trên bản sao giống Neon (2026-11-23): ĐẠT.** Postgres pgvector 0.8.7 (db `neondb`, role `neondb_owner`), áp bundle `main` (19 migration, 18 người dùng, 10 lịch), rồi áp bundle nhánh này: 19 → 25 migration trong 3 giây, chạy lại lần hai không lỗi (idempotent), dữ liệu cũ nguyên vẹn (18 người dùng, 10 lịch, 0 lịch có `discount_amount` khác 0), có đủ 11 bảng mới. **Chưa kiểm được:** bước smoke API trên bản sao không chạy vì script thử không khai báo cấu hình VNPay (API ở chế độ Production từ chối khởi động); đây là lỗi của script thử, không phải của migration. Bản thân API đã được kiểm bằng test tích hợp và `demo-local.sh`.
- Chưa kiểm trên cloud thật: cookie refresh, Cloudinary/FCM/TURN/Brevo (mặc định tắt), nút Google với Client ID thật.

## 0. Trước khi bắt đầu

```bash
git status --short | grep -v worktrees        # phải rỗng
git log --oneline main..hoan-thien-do-an | wc -l   # số commit sẽ merge
```
Đóng các ứng dụng nặng (Ollama/Docker không cần) — máy từng hết RAM khi build nhiều image.

## 1. Sao lưu Neon (30 giây, miễn phí)

Neon Console → project → **Branches → Create branch** từ `main` (tên `truoc-hoan-thien-2026-11`). Đây là bản sao tức thời để quay lại nếu cần. (Hoặc `pg_dump` bằng chuỗi direct.)

## 2. Merge vào `main` (việc của bạn, tôi không làm)

```bash
git checkout main
git merge --no-ff hoan-thien-do-an -m "Gộp đợt hoàn thiện: Google, gamification, bài tập, mã giảm giá, blog, Quiz Battle, bảo mật, dịch vụ ngoài"
git push origin main        # CI chạy; deploy.yml tự bỏ qua vì chưa đặt secret
```
Hoặc mở PR (`gh pr create`) và merge khi CI xanh. Nhớ: CI trước đó đỏ một lần do test PDF chập chờn, đã sửa ở `35d7ee0`.

## 3. Áp 6 migration lên Neon

Migration mới: `AddGamification`, `AddAssignments`, `AddCoupons`, `AddBlogPosts`, `AddQuizBattle`, `AddDeviceTokens`.

```bash
bash infra/scripts/neon-migrate.sh --dry-run   # đọc chuỗi DIRECT, dựng bundle, KHÔNG áp
bash infra/scripts/neon-migrate.sh             # hỏi xác nhận (gõ "neon"), rồi áp
```
Script đọc `NEON_DIRECT` từ `deploy-secrets.txt`, từ chối chuỗi `-pooler`, dựng bundle từ `infra/Dockerfile.api --target migrate`, chạy với `SSL Mode=Require;Channel Binding=Require`. Chạy lại không hại (idempotent). Kiểm: Neon Console → SQL Editor:

```sql
SELECT count(*) FROM "__EFMigrationsHistory";   -- 19 + 6 = 25
SELECT count(*) FROM bookings WHERE discount_amount <> 0;   -- 0
```

## 4. Redeploy API trên Render

Render Dashboard → service `tutorplatform-api` → **Manual Deploy → Deploy latest commit** (service đã nối repo/Docker thủ công từ trước; nếu chưa trỏ `main` mới, chọn "Clear build cache & deploy"). Chờ `Live` (3–6 phút), rồi:

```bash
curl -s -o /dev/null -w "%{http_code}\n" https://tutorplatform-api.onrender.com/health   # 200 (hoặc Degraded vì AI offline)
curl -s https://tutorplatform-api.onrender.com/api/blog | head -c 200                      # có bài seed
```
Seed demo tự thêm XP/huy hiệu, 3 bài tập mẫu, mã `CHAOBAN10`/`GIAM50K`/`HETHAN`, 3 bài blog, 60 câu Quiz Battle (idempotent, không đổi mật khẩu).

Biến mới **không bắt buộc** (mặc định tắt): xem `docs/VIEC-CUA-TOI.md` mục 6. Đừng đặt `Auth__RefreshCookie__Enabled=true` trước khi có domain cùng site (mục 4 trong tệp đó).

## 5. Build và deploy web lên Cloudflare Pages

```bash
cd web
npm ci
VITE_API_BASE_URL=https://tutorplatform-api.onrender.com npm run build
# token + account id đọc từ tệp bí mật, không in:
get() { awk -v L="$1" 'index($0,L){f=1} f && match($0,/[A-Za-z0-9_\-]{20,}/){print substr($0,RSTART,RLENGTH); exit}' /c/DoAn/deploy-secrets.txt; }
CLOUDFLARE_API_TOKEN="$(get CLOUDFLARE_API_TOKEN)" CLOUDFLARE_ACCOUNT_ID="$(get CLOUDFLARE_ACCOUNT_ID)" \
  npx --yes wrangler@4 pages deploy dist --project-name tutorplatform --branch main
cd ..
```
Nếu hàm `get` lấy nhầm giá trị (định dạng tệp khác), dán token/ID vào biến môi trường tay trong cửa sổ terminal (không lưu lịch sử). Thêm `VITE_GOOGLE_CLIENT_ID=<Client ID loại Web>` vào lệnh build nếu muốn hiện nút Google (cần thêm origin vào Google Console trước, xem `VIEC-CUA-TOI.md` mục 1). Kiểm: mở https://tutorplatform-1ex.pages.dev, đăng nhập, vào `/thanh-tich`, `/blog`, `/dau-tri`.

## 6. Build APK ký bằng keystore release

```bash
API_BASE_URL=https://tutorplatform-api.onrender.com \
  bash mobile/scripts/build-release-apk.sh C:/DoAn/TutorPlatform.apk
```
(thêm `GOOGLE_SERVER_CLIENT_ID=<Client ID loại Web>` nếu dùng Google). Script từ chối `API_BASE_URL` không phải https, obfuscate + lưu symbols ở `C:/DoAn/keys/symbols`. Kiểm chữ ký: `apksigner verify --print-certs C:/DoAn/TutorPlatform.apk` (SHA-1 phải là `F0:96:A3:10:...:FE:C6`). Cài lên điện thoại, mở `/health` trước cho API dậy (Render Free ngủ sau 15 phút).

## 7. Kiểm nhanh sau deploy (5 phút)

| Kiểm | Kỳ vọng |
|---|---|
| Đăng nhập admin + 1 học viên demo | 200 |
| Học viên: đặt lịch với mã `CHAOBAN10` → thanh toán (VNPay sandbox: **chỉ khi đã khai IPN**; không thì dùng ví) | giảm 10% (tối đa 50.000), tối thiểu trả 10.000 |
| `/thanh-tich`, `/bai-tap`, `/blog`, `/dau-tri` | tải được, không lỗi console |
| Admin: `/quan-tri/ma-giam-gia`, `/quan-tri/blog`, `/quan-tri/dau-tri` | tải được |
| `/health` | 200/Degraded (AI offline là bình thường khi chưa có Tunnel) |

## 8. Nếu hỏng

- API không lên sau deploy: Render → Logs. Lỗi bảng/cột thiếu ⇒ migration chưa áp (làm lại bước 3). Quay lại: Render → **Rollback** về deploy trước (schema mới tương thích ngược vì chỉ thêm).
- Migration lỗi giữa chừng: mỗi migration chạy trong giao dịch; sửa nguyên nhân rồi chạy lại script. Cần quay hẳn: khôi phục từ nhánh Neon tạo ở bước 1.
- Web lỗi: deploy lại bản cũ từ Cloudflare Pages → **Deployments → Rollback**.
