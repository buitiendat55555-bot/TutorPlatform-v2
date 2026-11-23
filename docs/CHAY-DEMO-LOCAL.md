# Chạy toàn bộ hệ thống local để quay video demo

Một lệnh dựng đủ: PostgreSQL + pgvector, Mailpit (email), API (.NET, trong Docker), web (nginx, trong Docker), kiểm Ollama + model, dữ liệu demo. Chạy trong Docker nên **không cần .NET/Node trên máy** và không bị Smart App Control chặn DLL.

Stack demo là một compose project **riêng** (`tpdemo`, cổng và volume riêng) nên không đụng CSDL dev (`tutorplatform`, cổng 5432) và có thể chạy song song với nó.

## Chạy

```bash
# Git Bash, tại gốc repo. Docker Desktop phải đang chạy.
bash infra/scripts/demo-local.sh --pull-models   # lần đầu: tải model AI còn thiếu (vài GB)
bash infra/scripts/demo-local.sh                 # các lần sau
```

Lần đầu build image mất vài phút. Script tự: kiểm Docker → sinh bí mật ngẫu nhiên **một lần** và lưu ngoài repo ở `C:\DoAn\keys\demo-local.env` → kiểm/khởi động Ollama và model `qwen2.5:7b-instruct`, `nomic-embed-text` → dựng stack → chờ `/health` = 200 (API tự migrate và seed demo) → in địa chỉ và tài khoản.

| Thành phần | Địa chỉ |
|---|---|
| Web | http://localhost:5174 |
| API | http://localhost:5081 (`/health`; tài liệu API ở `/scalar`) |
| Email (Mailpit) | http://localhost:8126 |
| PostgreSQL | `127.0.0.1:5543` (user/mật khẩu mặc định dev của compose) |

Đổi cổng bằng biến `API_PORT`, `WEB_PORT`, `POSTGRES_PORT`, `MAILPIT_UI_PORT`, `MAILPIT_SMTP_PORT` trước khi chạy script.

## Tuỳ chọn

| Lệnh | Việc làm |
|---|---|
| `--show-passwords` | in mật khẩu admin và mật khẩu chung của tài khoản demo (mặc định không in; xem file `demo-local.env`) |
| `--reset` | **xoá dữ liệu của stack demo** (`down -v` project `tpdemo`) rồi seed lại. Dữ liệu demo dùng thời gian tương đối theo lúc seed nên nên `--reset` vào buổi sáng ngày quay |
| `--no-build` | không build lại image (nhanh khi mã không đổi) |
| `--pull-models` | tải model Ollama còn thiếu |
| `--down` | dừng stack demo, giữ dữ liệu |

## Tài khoản

- Admin: `admin@tutorplatform.local`.
- Học viên: `minhanh.nguyen@`, `giabao.tran@`, `khanhlinh.le@` + `demo.tutorplatform.local`.
- Gia sư: `lan.nguyen@` (Toán), `quan.tran@` (IELTS), `phuc.le@` (Lý/Hoá) … + `demo.tutorplatform.local` (danh sách đủ ở [README](../README.md) mục Seed).
- Mật khẩu: trong `C:\DoAn\keys\demo-local.env` hoặc chạy với `--show-passwords`. Mọi học viên/gia sư demo dùng chung một mật khẩu.
- Thanh toán dùng **cổng giả lập** (nút "Thành công"/"Thất bại"): tiền giả, không cần tài khoản VNPay.

## Gợi ý kịch bản quay

1. Khách: trang chủ → tìm gia sư → xem hồ sơ → blog.
2. Học viên Minh Anh: đặt lịch có mã giảm giá `CHAOBAN10` → thanh toán giả lập → thành tích (XP, huy hiệu) → bài tập → trợ giảng AI.
3. Gia sư Lan: xác nhận lịch → giao bài tập → chấm.
4. Admin: duyệt gia sư, mã giảm giá, blog, tổng quan AI.
5. Mobile: build APK trỏ về máy bạn (xem [HUONG-DAN-CHAY.md](HUONG-DAN-CHAY.md) mục 6, `API_BASE_URL=http://10.0.2.2:5081` cho emulator hoặc IP LAN của máy cho điện thoại thật).
Kịch bản chi tiết cho buổi bảo vệ: [bao-ve/kich-ban-demo.md](bao-ve/kich-ban-demo.md).

## Sự cố thường gặp

| Triệu chứng | Cách xử lý |
|---|---|
| "Docker chưa chạy" | mở Docker Desktop, đợi biểu tượng xanh, chạy lại |
| API không sẵn sàng sau 3 phút | `docker compose -p tpdemo -f infra/docker-compose.yml logs api`; thường do cổng bị chiếm hoặc thiếu RAM Docker |
| Trợ giảng AI báo ngoại tuyến | Ollama chưa chạy hoặc thiếu model: chạy lại với `--pull-models`; API gọi Ollama của máy qua `host.docker.internal:11434` |
| TTFT chậm | máy GPU 4 GB: dùng model 3B (`ai/scripts/pull-models.sh --small`) và đặt `APP_AI_ENDPOINT`/model theo [adr/0014](adr/0014-model-va-phan-cung.md) |
| Dữ liệu demo "cũ" (lịch quá khứ) | `--reset` |
