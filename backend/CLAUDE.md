# backend/ — ASP.NET Core 10 Web API
- Solution: `TutorPlatform.slnx`. Packages quản lý tập trung ở `Directory.Packages.props`; cấu hình chung ở `Directory.Build.props` (Nullable enable, TreatWarningsAsErrors, ImplicitUsings).
- Dependency rule: Domain ← Application ← Infrastructure, Api. Domain/Application không tham chiếu EF Core hay ASP.NET.
- Mediator: dùng thư viện mediator mã nguồn mở có giấy phép miễn phí (vd. `Mediator` source-generator) hoặc tự viết `ISender` đơn giản; KHÔNG dùng MediatR bản thương mại.
- Mapping thủ công hoặc Mapperly (source-generator); không dùng AutoMapper.
- Cấu hình bí mật: `dotnet user-secrets` cho project Api. Mẫu khóa trong `appsettings.json` để trống.
- Test: `tests/TutorPlatform.UnitTests`, `tests/TutorPlatform.IntegrationTests` (Testcontainers cần Docker đang chạy). Test AI gắn `[Trait("Category","AI")]`.
- Skill liên quan: dotnet-api-feature, ef-core-migration, vnpay-payment, signalr-realtime, local-ai-ollama.
