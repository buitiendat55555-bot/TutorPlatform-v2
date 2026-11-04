# Giai đoạn 1 — Nền backend: Kế hoạch triển khai

> **Cho agent thực thi:** dùng superpowers:subagent-driven-development (khuyến nghị) hoặc làm lần lượt từng task. Các bước dùng checkbox (`- [ ]`) để theo dõi. Mỗi task: test trước → code → test xanh → commit.

**Mục tiêu:** Backend có nền móng dùng chung cho mọi giai đoạn sau: mô hình miền cốt lõi + ERD, EF Core + PostgreSQL (migration), Identity + JWT + refresh token xoay vòng, phân quyền 3 vai trò, lỗi chuẩn ProblemDetails, OpenAPI/Scalar, log Serilog, seed demo.

**Tiêu chí xong (ROADMAP):** Đăng ký/đăng nhập qua API có test tích hợp (WebApplicationFactory + Testcontainers PostgreSQL).

**Kiến trúc:** Clean Architecture 4 lớp (ADR 0001). Application dùng CQRS nhẹ qua thư viện `Mediator` (martinothamar, MIT, source generator) — Command/Query + Handler trả `Result<T>`; validation bằng FluentValidation chạy trong pipeline behavior. Identity (`AppUser : IdentityUser<Guid>`) nằm ở Infrastructure vì phụ thuộc EF/ASP.NET; Application chỉ thấy interface `IIdentityService`, `ITokenService`, `ICurrentUser`, `IAppDbContext`, `IEmailSender`.

**Công nghệ (tra version mới nhất qua context7/microsoft-learn/NuGet khi thêm):** `Mediator.SourceGenerator` + `Mediator.Abstractions`, `FluentValidation` (+ `.DependencyInjectionExtensions`), `Npgsql.EntityFrameworkCore.PostgreSQL`, `EFCore.NamingConventions`, `Pgvector.EntityFrameworkCore`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore`, `Serilog.AspNetCore`, `MailKit`, `Google.Apis.Auth`; test: `Testcontainers.PostgreSql`, `FluentAssertions` (bản giấy phép miễn phí — nếu bản mới thương mại thì dùng `Shouldly`), `NSubstitute`.

**Đặc tả:** `docs/ROADMAP.md` (dòng 1), `docs/YEU-CAU.md` §2 (đăng ký/đăng nhập, Google, quên mật khẩu) và §3 (bảo mật), `CLAUDE.md`, `backend/CLAUDE.md`, skill `dotnet-api-feature`, `ef-core-migration`.

## Quyết định phạm vi
- **Entity giai đoạn 1** chỉ gồm phần cốt lõi: người dùng/vai trò (Identity), `RefreshToken`, `StudentProfile`, `TutorProfile`, `Subject`, `GradeLevel`, `TutorSubject`. Các entity sau (lịch rảnh, booking, ví, giao dịch, chat, review, tài liệu/`document_chunks`…) **vẽ trong ERD tổng** nhưng tạo bằng migration ở giai đoạn tương ứng — tránh schema "chết" chưa có test. Extension `vector` bật ngay trong migration đầu.
- **Đăng ký tự chọn vai trò** `Student` hoặc `Tutor`; `Admin` chỉ có từ seed. Đăng ký Tutor chỉ gán vai trò; `TutorProfile` (trạng thái `Pending`, học phí bắt buộc > 0) tạo khi gia sư hoàn thiện hồ sơ ở giai đoạn 2 — không dùng giá trị giả. Mã lỗi có tiền tố module (`auth.email_not_confirmed`, `auth.invalid_credentials`...).
- **Quên mật khẩu** qua email (`IEmailSender` → SMTP Mailpit) và **đăng nhập Google** (nhận Google ID token từ web/mobile, xác thực bằng `Google.Apis.Auth` sau interface `IGoogleTokenVerifier`; tắt khi chưa cấu hình `Auth:Google:ClientIds`) — thuộc nhóm "Must" về xác thực nên làm luôn.
- **Xác nhận email bắt buộc** (người dùng chốt 2026-11-03): đăng ký gửi mail xác nhận qua Mailpit, `register` trả 201 thông tin user **không kèm token**; chưa xác nhận thì login trả 403 ProblemDetails `code=email_not_confirmed` (chỉ sau khi mật khẩu đúng, để không lộ thêm thông tin); có endpoint gửi lại mail (luôn 202). Tài khoản seed demo và tài khoản Google (email đã xác minh) được đánh dấu đã xác nhận.

## Ràng buộc chung
- Không commit bí mật: `Jwt:SigningKey`, `Seed:AdminPassword`, `Seed:DemoPassword`, `Auth:Google:ClientIds` đặt qua user-secrets/biến môi trường; `appsettings.json` để rỗng; `appsettings.Development.json` không chứa khoá thật. Options validate lúc khởi động (`ValidateOnStart`): khoá JWT ≥ 32 byte, thiếu thì app không chạy (trừ khi môi trường Testing đặt khoá test).
- Schema chỉ đổi bằng migration. App tự `Database.MigrateAsync()` khi `Database:MigrateOnStartup=true` (mặc định true ở Development, false ở Production).
- Thời gian `DateTimeOffset` UTC, lấy qua `TimeProvider` (test dùng `FakeTimeProvider`). Tiền `decimal` → `numeric(18,2)`.
- Lỗi → `ProblemDetails` (400 có `errors`, 401, 403, 404, 409, 500 không lộ stack trace). Phân trang `?page=&pageSize=` → `PagedResult<T>` (pageSize tối đa 100).
- Bảo mật auth: mật khẩu theo Identity (≥ 8 ký tự, có chữ + số), lockout 5 lần sai/15 phút, thông báo lỗi đăng nhập chung chung, forgot-password luôn trả 202 (không lộ email tồn tại), rate limit nhóm `/api/auth` (fixed window theo IP), refresh token 256-bit ngẫu nhiên chỉ lưu **SHA-256 hash**, xoay vòng mỗi lần dùng, **dùng lại token đã xoay → thu hồi cả chuỗi** (token family). Không log mật khẩu/token.
- Test trên máy dev: Smart App Control chặn DLL → chạy test trong container `mcr.microsoft.com/dotnet/sdk:10.0` có mount `/var/run/docker.sock` để Testcontainers chạy được (thêm script `backend/scripts/test-in-docker.sh`). CI Linux chạy trực tiếp.

## Điểm cần soi khi review
1. Refresh token: hash ở DB, xoay vòng, phát hiện dùng lại, hết hạn 7 ngày, logout thu hồi; access token 15 phút, `ClockSkew` nhỏ (30 s).
2. IDOR: `/api/users/me` lấy id từ claim `sub`, không nhận id từ client.
3. Không lộ thông tin: login sai email và sai mật khẩu trả cùng một lỗi; forgot-password luôn 202.
4. Migration sinh ra: tên bảng snake_case, index khoá ngoại, unique (`subjects.slug`, `refresh_tokens.token_hash`), không có gì bị drop.
5. Kiến trúc: Application **không** tham chiếu EF Core / AspNetCore (giữ nguyên ArchitectureTests hiện có). `IAppDbContext` chỉ lộ `IQueryable<T>` + `Add/Remove` + `SaveChangesAsync`; các thao tác async như `ToListAsync`/`CountAsync`/`FirstOrDefaultAsync` đi qua `IQueryExecutor` (Infrastructure cài bằng EF). Ghi ADR 0003.
6. Seed idempotent; mật khẩu admin/demo không nằm trong repo.

---

### Task 1: Khung Application — Result, Mediator, validation, phân trang
Giao: `backend-dotnet`.

**Files:**
- Create: `Application/Common/Results/{Error,ErrorType,Result}.cs` (`ErrorType`: Validation, NotFound, Conflict, Unauthorized, Forbidden, Failure)
- Create: `Application/Common/Paging/{PagedResult,PageRequest}.cs`, `Application/Common/Behaviors/ValidationBehavior.cs`
- Create: `Application/Common/Abstractions/{IAppDbContext,IQueryExecutor,ICurrentUser}.cs`
- Modify: `Application/DependencyInjection.cs` (AddMediator, validators), `Directory.Packages.props`
- Test: `UnitTests/Application/Common/{ResultTests,PagedResultTests,ValidationBehaviorTests}.cs`

**Interfaces — Produces:** `Result` / `Result<T>` (`IsSuccess`, `Value`, `Error`, implicit từ `T` và `Error`); `Error.Validation(IDictionary<string,string[]>)`; `PagedResult<T>(Items, Page, PageSize, TotalCount, TotalPages)`; `PageRequest(Page=1, PageSize=20)` chuẩn hoá 1..100.

- [ ] Test trước: ValidationBehavior trả `Result` lỗi Validation (không ném exception) khi validator fail, gọi handler khi hợp lệ; PagedResult tính `TotalPages`; PageRequest kẹp giá trị.
- [ ] Cài đặt, `dotnet build -warnaserror`, test xanh (trong Docker), ArchitectureTests vẫn xanh.
- [ ] Commit `feat(backend): them Result, Mediator, validation pipeline va phan trang`.

### Task 2: Domain cốt lõi + ERD
Giao: `backend-dotnet`.

**Files:**
- Create: `Domain/Common/{Entity,IAuditable}.cs`, `Domain/Catalog/{Subject,GradeLevel}.cs`, `Domain/Students/StudentProfile.cs`, `Domain/Tutors/{TutorProfile,TutorSubject,TutorStatus,TeachingMode}.cs`, `Domain/Users/Roles.cs` (hằng `Student`, `Tutor`, `Admin`)
- Create: `docs/erd.md` (Mermaid `erDiagram` toàn hệ thống, đánh dấu bảng theo giai đoạn)
- Test: `UnitTests/Domain/{TutorProfileTests,SubjectTests}.cs`

**Interfaces — Produces:** `TutorProfile.Create(userId, ...)` → `Pending`; `Approve()`, `Reject(reason)` (chỉ từ `Pending`); `HourlyRate` decimal > 0 (VND nguyên); `Subject.Create(name, slug)`.

- [ ] Test trước bất biến (tạo hợp lệ, giá ≤ 0 bị từ chối, chuyển trạng thái sai bị từ chối).
- [ ] Cài đặt + ERD. Commit `feat(domain): them entity cot loi va so do ERD`.

### Task 3: Persistence — DbContext, cấu hình, migration đầu, hạ tầng test tích hợp
Giao: `backend-dotnet` (skill `ef-core-migration`).

**Files:**
- Create: `Infrastructure/Persistence/AppDbContext.cs` (`IdentityDbContext<AppUser, AppRole, Guid>`, cài `IAppDbContext`), `Persistence/Configurations/*.cs`, `Persistence/EfQueryExecutor.cs`, `Identity/{AppUser,AppRole,RefreshToken}.cs`
- Create: `Infrastructure/Persistence/Migrations/*_InitialSchema.cs` (sinh bằng `dotnet ef`, có `HasPostgresExtension("vector")`)
- Modify: `Infrastructure/DependencyInjection.cs`, `Api/appsettings.Development.json` (connection string dev mặc định của compose — mật khẩu dev `changeme`, không phải bí mật), `.config/dotnet-tools.json` (+ `dotnet-ef`)
- Create: `IntegrationTests/Infrastructure/{PostgresFixture,ApiFactory}.cs` (Testcontainers `pgvector/pgvector:0.8.7-pg17`, một container cho cả collection, reset DB bằng xoá dữ liệu giữa test), `backend/scripts/test-in-docker.sh`
- Test: `IntegrationTests/Persistence/MigrationTests.cs` (migrate xong, extension `vector` tồn tại, không còn pending model changes)

- [ ] Test trước → fail. Cài đặt, tạo migration, **đọc lại file migration**.
- [ ] Test xanh (Docker). Commit `feat(infra): them DbContext, cau hinh EF va migration InitialSchema`.

### Task 4: API xuyên suốt — ProblemDetails, OpenAPI/Scalar, Serilog, CORS, health DB
Giao: `backend-dotnet`.

**Files:**
- Create: `Api/Infrastructure/{GlobalExceptionHandler,ResultExtensions}.cs` (`Result` → `TypedResults`/`ProblemDetails`), `Api/Infrastructure/OpenApiBearerTransformer.cs`, `Api/Endpoints/IEndpointGroup` hoặc extension `MapApiEndpoints()`
- Modify: `Api/Program.cs`, `Api/appsettings.json` (`Serilog`, `Cors:AllowedOrigins` = `http://localhost:5173`)
- Test: `IntegrationTests/Api/{ProblemDetailsTests,OpenApiTests,HealthEndpointTests}.cs`

**Interfaces — Produces:** `result.ToHttpResult(onSuccess)`; `/openapi/v1.json` + `/scalar` (chỉ Development); `/health` kiểm cả Postgres; header `traceId` trong ProblemDetails.

- [ ] Test trước: route không tồn tại → 404 `application/problem+json`; endpoint test ném exception → 500 không có stack trace; `/openapi/v1.json` 200 có security scheme Bearer.
- [ ] Cài đặt, test xanh. Commit `feat(api): ProblemDetails, OpenAPI Scalar, Serilog va CORS`.

### Task 5: Identity + JWT + refresh token + phân quyền
Giao: `backend-dotnet`.

**Files:**
- Create: `Infrastructure/Identity/{IdentityService,JwtTokenService,JwtOptions,CurrentUser}.cs`, `Infrastructure/Authorization/Policies.cs`
- Create: `Application/Auth/{Register,Login,RefreshToken,Logout}/*` (Command + Handler + Validator), `Application/Auth/AuthResponse.cs` (`accessToken`, `accessTokenExpiresAt`, `refreshToken`, `refreshTokenExpiresAt`, `user{ id, email, fullName, roles }`), `Application/Users/GetMe/*`
- Create: `Application/Auth/{ConfirmEmail,ResendConfirmation}/*`, `Application/Common/Abstractions/IEmailSender.cs`, `Infrastructure/Email/{SmtpEmailSender,SmtpOptions,EmailTemplates}.cs` (MailKit → Mailpit `localhost:1025`; nội dung tiếng Việt trong file resource; link `App:WebBaseUrl/confirm-email?userId=&token=`, token Base64Url)
- Create: `Api/Endpoints/{AuthEndpoints,UserEndpoints}.cs`
- Test: `UnitTests/Application/Auth/*HandlerTests.cs`, `UnitTests/Infrastructure/JwtTokenServiceTests.cs`, `IntegrationTests/Auth/{RegisterLoginTests,EmailConfirmationTests,RefreshTokenTests,AuthorizationTests}.cs`; `IntegrationTests/Infrastructure/FakeEmailSender.cs` (bắt mail để lấy token)

**Endpoints:**
| Method | Route | Quyền |
|---|---|---|
| POST | `/api/auth/register` | ẩn danh, rate limit; 201, không trả token, gửi mail xác nhận |
| POST | `/api/auth/confirm-email` | ẩn danh (`{ userId, token }`), 204 / 400 |
| POST | `/api/auth/resend-confirmation` | ẩn danh, rate limit, luôn 202 |
| POST | `/api/auth/login` | ẩn danh, rate limit |
| POST | `/api/auth/refresh` | ẩn danh (token trong body), rate limit |
| POST | `/api/auth/logout` | đã đăng nhập; thu hồi refresh token gửi lên |
| GET | `/api/users/me` | đã đăng nhập |

Policies: `Student`, `Tutor`, `Admin` (role claim); mặc định `FallbackPolicy` yêu cầu đăng nhập — endpoint công khai phải `AllowAnonymous()` rõ ràng.

- [ ] Test tích hợp trước (tiêu chí xong): đăng ký Student → 201 (không token) + 1 mail xác nhận; login khi chưa xác nhận → 403 `email_not_confirmed`; confirm với token sai → 400; confirm đúng → 204 rồi login → 200 + token; resend cho email không tồn tại/đã xác nhận → 202 không gửi mail; đăng ký email trùng → 409; mật khẩu yếu/email sai → 400 có `errors`; đăng ký vai trò `Admin` → 400; login đúng → 200; sai → 401 cùng thông điệp cho email không tồn tại; `/api/users/me` không token → 401, có token → đúng user; refresh → cặp token mới, token cũ dùng lại → 401 và cả chuỗi bị thu hồi; logout → refresh sau đó 401; access token hết hạn (FakeTimeProvider) → 401; khoá tài khoản sau 5 lần sai.
- [ ] Unit test handler (happy path + từng lỗi), JwtTokenService (claim `sub`, `email`, `role`, hạn 15 phút).
- [ ] Cài đặt, test xanh. Commit `feat(auth): dang ky, dang nhap, JWT va refresh token xoay vong`.

### Task 6: Quên mật khẩu qua email
Giao: `backend-dotnet`.

**Files:** dùng lại `IEmailSender` từ task 5; `Application/Auth/{ForgotPassword,ResetPassword}/*`, mẫu email tiếng Việt; endpoint `POST /api/auth/forgot-password` (luôn 202), `POST /api/auth/reset-password` (204 / 400). Link reset dùng `App:WebBaseUrl`.
- [ ] Test trước: integration với `FakeEmailSender` bắt mail → lấy token → reset → login bằng mật khẩu mới; email không tồn tại vẫn 202 và không gửi mail; token sai → 400; reset xong thu hồi mọi refresh token.
- [ ] Commit `feat(auth): quen mat khau qua email`.

### Task 7: Đăng nhập Google
Giao: `backend-dotnet`.

**Files:** `Application/Abstractions/IGoogleTokenVerifier.cs`, `Infrastructure/Identity/GoogleTokenVerifier.cs` (`GoogleJsonWebSignature.ValidateAsync` với `Audience` = `Auth:Google:ClientIds`), `Application/Auth/GoogleLogin/*`, endpoint `POST /api/auth/google` (`{ idToken, role? }`).
- [ ] Test trước (fake verifier): user mới → tạo tài khoản Student (hoặc Tutor nếu chọn), `EmailConfirmed = true` + liên kết `AspNetUserLogins`; token có `email_verified=false` → 401; user cũ cùng email đã xác minh → đăng nhập; token không hợp lệ → 401; chưa cấu hình ClientIds → 404/501 ProblemDetails.
- [ ] Commit `feat(auth): dang nhap bang Google ID token`.

### Task 8: Quản trị người dùng (minh hoạ phân quyền Admin + phân trang)
Giao: `backend-dotnet`.

**Files:** `Application/Admin/Users/{ListUsers,SetUserLock}/*`, `Api/Endpoints/AdminUserEndpoints.cs`.
- `GET /api/admin/users?page=&pageSize=&search=&role=` → `PagedResult<UserSummaryDto>` (Admin).
- `POST /api/admin/users/{id}/lock` / `unlock` (Admin; không tự khoá chính mình).
- [ ] Test trước: Student/Tutor → 403; Admin → 200 đúng phân trang/lọc; khoá user → user đó login 403 `auth.locked_out` và refresh 401.
- [ ] Commit `feat(admin): danh sach va khoa nguoi dung`.

### Task 9: Seed dữ liệu
Giao: `backend-dotnet`.

**Files:** `Infrastructure/Persistence/Seeding/{ReferenceDataSeeder,DemoSeeder,SeedOptions}.cs`, gọi trong `Program.cs` sau migrate.
- Luôn seed (idempotent): 3 vai trò, danh mục môn học (Toán, Ngữ văn, Tiếng Anh, Vật lý, Hoá học, Sinh học, Tin học, Lịch sử, Địa lý, IELTS…), cấp học (Tiểu học, THCS, THPT, Luyện thi ĐH, Đại học, Người đi làm).
- Khi `Seed:Demo=true`: 1 admin (`Seed:AdminEmail`, `Seed:AdminPassword` bắt buộc), ~3 học viên, ~6 gia sư (một số Approved, một số Pending) với `Seed:DemoPassword`; mọi tài khoản seed có `EmailConfirmed = true`. Thiếu mật khẩu → log cảnh báo và bỏ qua, không dùng mật khẩu mặc định.
- [ ] Test trước: chạy seeder 2 lần không nhân đôi; admin seed đăng nhập được và gọi được `/api/admin/users`.
- [ ] Commit `feat(infra): seed vai tro, danh muc va du lieu demo`.

### Task 10: Kiểm tra end-to-end thủ công + client web
Giao: tự làm.
- [ ] `docker compose up -d` → `dotnet user-secrets set` khoá JWT/seed (hướng dẫn trong README) → `dotnet run` → mở `/scalar`, chụp màn hình vào `docs/screenshots/phase-1/`; gọi register → login → me → refresh bằng `curl`.
- [ ] `cd web && npm run gen:api` → commit `web/src/api/generated/schema.ts`; `npm run lint && npx tsc --noEmit` xanh.
- [ ] Commit `chore(web): sinh client API tu OpenAPI giai doan 1`.

### Task 11: Tài liệu
Giao: tự làm.
- [ ] ADR `0002-xac-thuc-jwt-refresh-token.md` (Identity + JWT 15 phút + refresh xoay vòng, hash, token family, lý do không dùng cookie cho mobile), ADR `0003-cqrs-mediator-result.md` (Mediator source-gen, Result thay exception, `IAppDbContext` + `IQueryExecutor` giữ Application sạch EF).
- [ ] README: cấu hình user-secrets, migrate, seed, Scalar, chạy test trong Docker có Testcontainers.
- [ ] Sau review + `/check`: ☑ giai đoạn 1 trong ROADMAP. Commit `docs: ADR xac thuc, ERD va cap nhat roadmap giai doan 1`.

### Sau các task
- `qa-tester` rà test còn thiếu; `code-reviewer` + `security-auditor` review toàn nhánh; sửa mục Nghiêm trọng/High.
- `/check`, báo kết quả thật. Hỏi trước khi push / mở PR.
