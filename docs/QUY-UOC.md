# Quy ước kỹ thuật của dự án TutorPlatform

Nội dung này trước đây nằm trong các tệp `CLAUDE.md`, là tệp hướng dẫn cho trợ lý lập trình AI (Claude Code) mà nhóm có dùng khi phát triển. Tài liệu cũ nhắc tới "CLAUDE.md" hay "quy tắc số N" là nói tới các quy tắc dưới đây.
Đọc thêm: [yêu cầu chức năng](YEU-CAU.md), [lộ trình](ROADMAP.md), [hệ thống thiết kế](design/HE-THONG-THIET-KE.md).

## Ngôn ngữ
- Trao đổi với người dùng, commit message, tài liệu trong `docs/`: **tiếng Việt**.
- Tên biến, hàm, class, bảng CSDL, endpoint: **tiếng Anh**. Chuỗi hiển thị cho người dùng cuối: tiếng Việt (qua file resource/i18n, không hard-code rải rác).

## Kiến trúc (monorepo)
```
backend/   ASP.NET Core 10 Web API — Clean Architecture
  src/TutorPlatform.Domain          entity, value object, enum, domain event (không phụ thuộc gì)
  src/TutorPlatform.Application     use case (CQRS nhẹ: Command/Query + Handler), DTO, validator (FluentValidation), interface
  src/TutorPlatform.Infrastructure  EF Core + Npgsql + pgvector, Identity, JWT, VNPay, email, lưu file, Ollama client
  src/TutorPlatform.Api             Minimal API endpoints theo nhóm, SignalR hubs, Program.cs, OpenAPI (Scalar)
  tests/                            *.UnitTests (xUnit), *.IntegrationTests (WebApplicationFactory + Testcontainers PostgreSQL)
web/       React 19 + TypeScript + Vite, TanStack Query, React Router, Tailwind + shadcn/ui, client sinh từ OpenAPI
mobile/    Flutter (Dart 3), Riverpod, go_router, dio, freezed/json_serializable, signalr_netcore
ai/        Modelfile, prompt, script tải model, dữ liệu mẫu cho RAG
infra/     docker-compose.yml (postgres+pgvector, ollama, mailpit), file cấu hình
docs/      yêu cầu, roadmap, ADR, sơ đồ, báo cáo đồ án
```
- **Trợ giảng AI chạy cục bộ**: Ollama (`qwen2.5:7b-instruct` mặc định, `nomic-embed-text` cho embedding), gọi qua `Microsoft.Extensions.AI` (`IChatClient`, `IEmbeddingGenerator`). Speech-to-text: Whisper.net (model ggml base/small). **Không gọi AI cloud** trừ khi có cờ cấu hình rõ ràng `AI:Provider`.
- RAG: tài liệu buổi học → chia đoạn → embedding → bảng `document_chunks` (pgvector, cosine) → truy xuất top-k → prompt có trích dẫn nguồn.
- Realtime: SignalR (chat, thông báo, bảng trắng). Mobile và web dùng chung hub.
- Xác thực: ASP.NET Identity + JWT access token (15 phút) + refresh token (xoay vòng, lưu DB). Vai trò: `Student`, `Tutor`, `Admin`.
- Thanh toán: VNPay sandbox, tiền giữ trong ví escrow tới khi buổi học hoàn thành.

## Hạ tầng (toàn bộ miễn phí)
| Thành phần | Dev (máy cá nhân) | Demo công khai |
|---|---|---|
| CSDL | PostgreSQL 17 + pgvector trong Docker | Neon Free (Postgres + pgvector, không cần thẻ) |
| Backend API + SignalR | `dotnet run` | Render Free Web Service (Docker); dự phòng: Azure for Students |
| Web React | Vite dev server | Cloudflare Pages |
| AI (Ollama, Whisper) | Ollama trên máy | Vẫn chạy trên máy, nối với backend cloud qua Cloudflare Tunnel |
| Lưu file | thư mục `uploads/` | Cloudinary Free |
| Email | Mailpit (Docker) | Brevo Free |
| Push mobile | — | Firebase Cloud Messaging |
| Thanh toán | VNPay sandbox | VNPay sandbox |
| CI/CD | — | GitHub Actions; APK phát hành qua GitHub Releases |
| Giám sát lỗi | log console | Sentry Developer (free) |
Mọi dịch vụ ngoài phải sau một interface (`IFileStorage`, `IEmailSender`, `IPushSender`...) có bản cài cục bộ, để `docker compose up` chạy được khi không có tài khoản cloud nào. Hướng dẫn triển khai: [DEPLOY-CHECKLIST.md](DEPLOY-CHECKLIST.md).

## Lệnh thường dùng
```bash
docker compose -f infra/docker-compose.yml up -d          # postgres, ollama, mailpit
dotnet build backend/TutorPlatform.slnx
dotnet test  backend/TutorPlatform.slnx
dotnet run --project backend/src/TutorPlatform.Api        # http://localhost:5080, docs tại /scalar
dotnet ef migrations add <Ten> -p backend/src/TutorPlatform.Infrastructure -s backend/src/TutorPlatform.Api
cd web && npm run dev | npm run lint | npm run test | npm run gen:api
cd mobile && flutter pub get && flutter analyze && flutter test && dart run build_runner build -d
```

## Quy tắc BẮT BUỘC
1. **Không bao giờ commit bí mật.** Cấu hình nhạy cảm qua `dotnet user-secrets`, biến môi trường hoặc `.env` (đã gitignore). Chỉ commit `.env.example` với giá trị giả. Không đọc/sửa `.env` thật.
2. **Schema CSDL chỉ thay đổi bằng EF Core migration.** Cấm `ExecuteSqlRaw` để ALTER TABLE lúc khởi động (lỗi của bản cũ).
3. **Mỗi tính năng phải có test**: handler → unit test; endpoint → integration test; widget/màn hình quan trọng → widget test. Không xoá/skip test để cho “xanh”.
4. Không để logic nghiệp vụ trong endpoint/controller hay widget. Endpoint chỉ: nhận request → gửi Command/Query → trả kết quả.
5. Mọi endpoint có phân quyền rõ (`RequireAuthorization` + policy), kiểm tra quyền sở hữu tài nguyên (chống IDOR).
6. Lỗi trả về dạng `ProblemDetails`. Phân trang dạng `?page=&pageSize=` trả `PagedResult<T>`.
7. Tiền tệ: kiểu `decimal` (C#) / số nguyên VND, không dùng `double`.
8. Thời gian lưu UTC (`DateTimeOffset`), hiển thị theo `Asia/Ho_Chi_Minh`.
9. Trước khi báo “xong”: chạy build + test + lint của phần đã sửa và báo kết quả thật.
10. Giao diện web và mobile phải theo `docs/design/HE-THONG-THIET-KE.md`; tự chụp màn hình kiểm tra trước khi báo xong.
11. Khi thêm thư viện: tra tài liệu chính thức mới nhất trước, không đoán API.

## Cách làm việc
- Việc lớn: lập kế hoạch trước, lưu ở `docs/plans/`, rồi mới code.
- Cập nhật trạng thái trong `docs/ROADMAP.md` sau mỗi giai đoạn.
- Commit nhỏ, theo Conventional Commits, tiếng Việt: `feat(booking): thêm API đặt lịch định kỳ`.
- Quyết định kiến trúc quan trọng → ghi ADR ngắn vào `docs/adr/NNNN-ten.md`.
- Thứ tự thêm một tính năng backend: Domain → Application (Command/Query, Handler, Validator, DTO) → Infrastructure (cấu hình EF, migration) → Api endpoint → unit test và integration test.

## Quy ước riêng từng phần

### Backend (ASP.NET Core 10)
- Solution: `TutorPlatform.slnx`. Package quản lý tập trung ở `Directory.Packages.props`; cấu hình chung ở `Directory.Build.props` (Nullable, TreatWarningsAsErrors, ImplicitUsings).
- Phụ thuộc: Domain ← Application ← Infrastructure, Api. Domain/Application không tham chiếu EF Core hay ASP.NET.
- Mediator: thư viện mã nguồn mở có giấy phép miễn phí hoặc tự viết; không dùng MediatR bản thương mại. Mapping thủ công hoặc Mapperly; không dùng AutoMapper.
- Cấu hình bí mật: `dotnet user-secrets` cho project Api. Mẫu khoá trong `appsettings.json` để trống.
- Integration test dùng Testcontainers, cần Docker đang chạy. Test AI gắn `[Trait("Category","AI")]`.

### Web (React 19 + TypeScript + Vite)
- Thư mục: `src/app` (router, providers), `src/features/<feature>`, `src/components/ui` (shadcn), `src/lib`. Không sửa tay tệp trong `src/api/generated/`.
- Access token trong bộ nhớ, refresh token trong `localStorage` (`tp.rt`) (ADR 0002, ADR 0010). Route bảo vệ theo vai trò.

### Mobile (Flutter)
- Package id: `vn.edu.tutorplatform`. Android minSdk 24.
- State: Riverpod (riverpod_generator). Điều hướng: go_router. HTTP: dio. Lưu token: flutter_secure_storage.
- Tệp sinh tự động (`*.g.dart`, `*.freezed.dart`) không sửa tay. Lint nghiêm ngặt, không để warning.
