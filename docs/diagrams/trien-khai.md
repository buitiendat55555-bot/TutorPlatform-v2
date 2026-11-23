# Sơ đồ triển khai

Hai cách chạy: **buổi bảo vệ chạy hoàn toàn trên máy** bằng Docker Compose; **bản demo công khai** là phụ, dùng các gói miễn phí. Các tệp cấu hình: `infra/docker-compose.yml`, `infra/docker-compose.offline.yml`, `render.yaml`, `infra/tunnel/`, `infra/Dockerfile.api`, `infra/Dockerfile.web`, `.github/workflows/`. Từng bước tạo tài khoản: [../DEPLOY-CHECKLIST.md](../DEPLOY-CHECKLIST.md).

## 1. Chạy cục bộ (dev, bảo vệ)

```mermaid
flowchart TB
    subgraph PC["Máy cá nhân, Windows 11"]
        Browser["Trình duyệt<br/>localhost:5173"]
        Emu["Android emulator hoặc điện thoại<br/>API qua 10.0.2.2:5080"]
        subgraph Host["Chạy trực tiếp trên máy"]
            Vite["Vite dev server :5173"]
            Api["dotnet run API :5080"]
            Ol["Ollama native :11434<br/>GPU nếu có"]
        end
        subgraph Docker["Docker Compose, infra/docker-compose.yml"]
            Pg[("postgres pgvector<br/>127.0.0.1:5432")]
            Mp["Mailpit<br/>SMTP 1025, UI 8025"]
        end
    end
    Browser --> Vite
    Browser --> Api
    Emu --> Api
    Api --> Pg
    Api --> Mp
    Api --> Ol
```

Profile `app` của compose dựng thêm `api` và `web` (nginx) trong Docker; profile `ollama` dựng Ollama trong Docker khi máy chưa cài.

## 2. Mạng cô lập để chứng minh offline (lớp b)

```mermaid
flowchart LR
    subgraph Internal["Mạng Docker internal: true, không có đường ra Internet"]
        PgO[("postgres riêng")]
        OlO["Ollama CPU, model 3B mount chỉ đọc"]
        ApiO["API image infra/Dockerfile.api target offline"]
    end
    Edge["edge, chuyển tiếp TCP<br/>publish 127.0.0.1"]
    Edge --- ApiO
    ApiO --> PgO
    ApiO --> OlO
    Net(("Internet")) -. "bị chặn: curl example.com thất bại" .- ApiO
```

Kịch bản kiểm: `ai/scripts/offline-smoke.sh`, nhật ký ở `docs/screenshots/phase-7/offline-smoke.txt` ([ADR 0014](../adr/0014-model-va-phan-cung.md)). Lớp (c), tắt Wi-Fi thật, chưa làm.

## 3. Bản demo công khai (miễn phí)

```mermaid
flowchart TB
    User["Người xem"] --> CFP["Cloudflare Pages<br/>web/dist, _headers CSP, SPA fallback"]
    User --> APK["APK trên GitHub Releases"]
    CFP -->|"HTTPS REST, SSE, WSS SignalR"| Render["Render Free Web Service<br/>Docker infra/Dockerfile.api, cổng PORT"]
    APK -->|"HTTPS"| Render
    Render -->|"ConnectionStrings__Default pooled"| Neon[("Neon Free<br/>Postgres + pgvector")]
    Render -->|"SMTP 587"| Brevo["Brevo Free"]
    Render -->|"redirect, IPN"| VN["VNPay sandbox"]
    Render -->|"HTTPS + header X-Tunnel-Key"| CFT["Cloudflare Tunnel"]

    subgraph Home["Máy nhà"]
        CFD["cloudflared"] --> Caddy["Caddy<br/>401 nếu thiếu X-Tunnel-Key"]
        Caddy --> OlH["Ollama :11434"]
    end
    CFT --> CFD

    subgraph GH["GitHub Actions"]
        CI["ci.yml: build, test, lint, build image"]
        Dep["deploy.yml: migration bundle lên Neon, gọi Render deploy hook, kiểm /health"]
        Rel["release-apk.yml: tag v*, ký APK, tạo Release"]
    end
    Dep -->|"NEON_DIRECT_CONNECTION"| Neon
    Dep -->|"RENDER_DEPLOY_HOOK_URL"| Render
    Rel --> APK
```

Giới hạn bản cloud: Render Free ngủ sau 15 phút không có request và đĩa tạm (tệp tải lên mất khi khởi động lại, chưa có `IFileStorage` Cloudinary); trợ giảng AI chỉ hoạt động khi máy nhà bật Ollama và tunnel; thanh toán là sandbox hoặc cổng giả lập (khi giả lập công khai thì admin không duyệt được rút tiền); chưa có Sentry, FCM, Cloudinary trong mã. Chi tiết ở [DEPLOY-CHECKLIST.md](../DEPLOY-CHECKLIST.md).

## 4. Trạng thái triển khai thực tế (cập nhật 2026-11-23)

| Thành phần | Trạng thái | Ghi chú |
|---|---|---|
| Neon (Postgres + pgvector) | Đã chạy | Migration áp bằng bundle; **migration của đợt hoàn thiện chưa áp** (`AddGamification`, `AddAssignments`, `AddCoupons`, `AddBlogPosts`, `AddQuizBattle`) |
| Render (`tutorplatform-api`) | Đã chạy | Free, ngủ sau 15 phút; chưa redeploy bản có các chức năng mới |
| Cloudflare Pages (`tutorplatform`) | Đã chạy | Chưa deploy bản web mới |
| Cloudflare Tunnel cho Ollama | Chưa làm | Cấu hình có sẵn ở `infra/tunnel/`; AI trên cloud hiện ngoại tuyến (`/health` Degraded) |
| VNPay sandbox thật | Chưa làm | Chưa khai IPN, chưa chạy giao dịch; dùng cổng giả lập |
| Brevo, Cloudinary, FCM, Sentry | Chưa làm | Chạy bản cục bộ (SMTP/Mailpit, thư mục uploads, `NoOpPushSender`, log) |
| `deploy.yml` (GitHub secrets), APK trên GitHub Releases | Chưa làm | Script ký APK `mobile/scripts/build-release-apk.sh` có sẵn; chưa build bản mới |

Máy dev cho video demo: [../CHAY-DEMO-LOCAL.md](../CHAY-DEMO-LOCAL.md) (một script dựng toàn bộ hệ thống cục bộ). Thứ tự đưa bản mới lên cloud: merge, áp migration lên Neon, redeploy Render, deploy web, build APK ([../VIEC-CUA-TOI.md](../VIEC-CUA-TOI.md)).
