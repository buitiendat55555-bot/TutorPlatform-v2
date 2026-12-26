# ADR 0001 — Monorepo, Clean Architecture và nền tảng công cụ

- Trạng thái: Chấp nhận
- Ngày: 2026-11-03
- Giai đoạn: 0 (Khởi tạo)

## Bối cảnh
Bản cũ của đồ án là một dự án ASP.NET MVC đơn khối: logic nghiệp vụ nằm trong controller, schema bị sửa bằng `ExecuteSqlRaw` lúc khởi động, AI gọi Groq cloud, chưa có API cho mobile. Bản mới gồm ba ứng dụng (API, web, mobile) dùng chung một hợp đồng API, kèm trợ giảng AI chạy cục bộ, và do một nhóm nhỏ phát triển trong một học kỳ.

## Quyết định
1. **Monorepo** gồm `backend/`, `web/`, `mobile/`, `ai/`, `infra/`, `docs/`. Mỗi phần có lệnh build/test riêng. Một workflow CI chạy 4 job song song: backend, web, mobile, infra.
2. **Clean Architecture 4 lớp** cho backend, theo chiều phụ thuộc `Domain ← Application ← Infrastructure, Api`. Chiều phụ thuộc được giữ bằng test kiến trúc (NetArchTest kèm kiểm tra assembly tham chiếu) trong `TutorPlatform.UnitTests`.
3. **Công cụ .NET:**
   - Solution dạng `.slnx`.
   - `Directory.Build.props` bật Nullable và TreatWarningsAsErrors; version package khai báo tập trung trong `Directory.Packages.props`.
   - Định dạng code bằng CSharpier (local tool trong `.config/dotnet-tools.json`).
   - API dùng Minimal API.
   - Mediator: dùng thư viện mã nguồn mở có giấy phép miễn phí hoặc tự viết `ISender`, không dùng MediatR bản thương mại. Mapping viết tay hoặc dùng Mapperly, không dùng AutoMapper. Assert dùng xUnit, không dùng FluentAssertions (bản 8 đổi sang giấy phép thương mại).
4. **xUnit v3 chạy bằng VSTest** (gói `xunit.v3.mtp-off`). Microsoft Testing Platform chỉ bật được qua `global.json` ở thư mục đang chạy lệnh, nên `dotnet test backend/TutorPlatform.slnx` chạy từ gốc repo sẽ hỏng. Nếu sau này chuyển sang MTP: đưa `global.json` lên gốc repo và đổi cú pháp filter.
5. **Ollama chạy cục bộ.** Có hai cách, cả hai đều nghe ở cổng 11434 nên backend dùng một cấu hình duy nhất:
   - cài trực tiếp trên máy (khuyến nghị trên Windows vì dùng GPU dễ hơn);
   - service Docker sau profile `ollama`; dùng GPU thì thêm override `infra/docker-compose.gpu.yml`.
6. **Hạ tầng dev không cần `.env`.** Compose có giá trị mặc định cho dev, mọi cổng chỉ bind `127.0.0.1`. Extension `vector` sẽ được tạo bằng EF Core migration ở giai đoạn 1, không dùng script khởi tạo.
7. **Giao diện dùng chung token thiết kế** (`docs/design/HE-THONG-THIET-KE.md`) cho web (`web/src/styles/tokens.css` + Tailwind v4 `@theme`) và mobile (`mobile/lib/core/theme/`, `ColorScheme` đặt tay). Font được tự host hoặc đóng gói để chạy offline. Tên biến CSS trên web theo quy ước shadcn/ui, để ghi đè trực tiếp các component về sau:
   - màu chữ phụ là `--muted-foreground`, còn `--muted` là nền nhạt;
   - màu nhấn cam của thương hiệu là `--highlight`, còn `--accent` là nền hover.

   Mobile giữ tên ngữ nghĩa của skill (`muted`, `accent`).
8. **Phiên bản được ghim** để dựng lại được môi trường giống hệt:
   - SDK .NET trong `global.json` ở gốc repo;
   - Flutter trong CI;
   - image Docker theo tag cụ thể (Dependabot nâng hằng tháng, chờ 7 ngày sau khi phát hành).

## Hệ quả
- Mỗi lần thêm package phải sửa `Directory.Packages.props`. Đổi lại, phiên bản đồng nhất giữa các project.
- Test kiến trúc chỉ phát hiện phụ thuộc khi code thực sự dùng tới type bị cấm; một `PackageReference` thừa không gây lỗi. Reviewer cần để ý file `.csproj`.
- Thư viện ngoài không phải lúc nào cũng theo kịp SDK mới:
  - `phosphor_flutter` 2.1.0 không biên dịch trên Flutter 3.47 (`IconData` là `final class`). Mobile tạm dùng `AppIcons` (tự tạo `IconData` trỏ tới font của package) cho tới khi upstream sửa.
  - Web giữ TypeScript 5.9 vì `typescript-eslint` và `openapi-typescript` chưa hỗ trợ TypeScript 7.
