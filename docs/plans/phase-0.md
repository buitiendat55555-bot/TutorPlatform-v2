# Giai đoạn 0 — Khởi tạo: Kế hoạch triển khai

> **Cho agent thực thi:** dùng superpowers:subagent-driven-development (khuyến nghị) hoặc superpowers:executing-plans, làm lần lượt từng task. Các bước dùng checkbox (`- [ ]`) để theo dõi.

**Mục tiêu:** Dựng khung monorepo chạy được: hạ tầng Docker, solution .NET rỗng theo Clean Architecture, web Vite React, app Flutter, CI build+test cả 3 phần, README.

**Kiến trúc:** Mỗi phần (`backend/`, `web/`, `mobile/`, `ai/`, `infra/`) độc lập, có lệnh build/test riêng; CI chạy 3 job song song. Giai đoạn này **chưa có nghiệp vụ**: backend chỉ có `/health`, web và mobile chỉ có màn hình khung đã áp token thiết kế.

**Công nghệ:** .NET 10 (slnx, xUnit, CSharpier, NetArchTest), PostgreSQL 17 + pgvector, Ollama, Mailpit, React 19 + Vite + TypeScript + Tailwind v4 + Vitest, Flutter (Dart 3) + Riverpod + go_router, GitHub Actions.

**Đặc tả:** `docs/ROADMAP.md` (dòng giai đoạn 0), `docs/YEU-CAU.md` §3, `CLAUDE.md`, `backend/CLAUDE.md`, `web/CLAUDE.md`, `mobile/CLAUDE.md`, skill `ui-design-system`.

## Ràng buộc chung
- Tiêu chí xong: `docker compose -f infra/docker-compose.yml up -d` chạy, mọi service `healthy`; CI xanh.
- Không commit bí mật; chỉ `.env.example` với giá trị giả. Compose đọc biến từ `.env` có giá trị mặc định dev.
- Không tạo bảng/extension bằng script khởi động — `CREATE EXTENSION vector` để dành cho migration ở giai đoạn 1.
- Backend: `Directory.Build.props` (Nullable, ImplicitUsings, TreatWarningsAsErrors), `Directory.Packages.props` (quản lý version tập trung). Dependency rule Domain ← Application ← Infrastructure, Api.
- Không dùng MediatR thương mại, không AutoMapper (chưa cần ở giai đoạn 0, ghi vào ADR).
- Web: token trong `src/styles/tokens.css`, font Be Vietnam Pro + Lora qua `@fontsource`, icon Phosphor, không gradient tím.
- Mobile: package `vn.edu.tutorplatform`, minSdk 24, `very_good_analysis`, token trong `lib/core/theme/`, font bundle trong `assets/fonts`.
- Port mặc định: API 5080, Postgres 5432, Ollama 11434, Mailpit SMTP 1025 / UI 8025, Vite 5173. Port Docker chỉ bind `127.0.0.1`.
- Commit Conventional Commits, tiếng Việt.

## Điểm cần soi khi review
1. Máy chưa có `.env` → `docker compose up` vẫn phải chạy (mặc định trong compose) — kiểm bằng `docker compose config` khi không có `.env`.
2. Máy không có GPU NVIDIA → service ollama vẫn khởi động (không khai báo `deploy.resources.devices` bắt buộc; GPU để ở file override tuỳ chọn).
3. Windows (CRLF) → script `.sh` trong repo phải giữ LF (`.gitattributes`), không vỡ trên CI Linux.
4. Test integration backend không được phụ thuộc Docker ở giai đoạn 0 (CI runner vẫn có Docker, nhưng `/health` không đụng CSDL) — Testcontainers đưa vào giai đoạn 1.
5. Đường dẫn có dấu cách/Unicode trên Windows → lệnh trong README dùng đường dẫn tương đối từ gốc repo.

---

### Task 1: Hạ tầng Docker + vệ sinh repo
Giao: tự làm (không thuộc chuyên môn subagent nào).

**Files:**
- Create: `infra/docker-compose.yml`, `infra/docker-compose.gpu.yml`, `.gitattributes`, `.editorconfig`
- Modify: `.env.example` (thêm `OLLAMA_PORT`, `MAILPIT_*` nếu cần), `.gitignore` (thêm `mobile/.flutter-plugins-dependencies`, `web/coverage/`, `*.DotSettings.user`)

**Interfaces — Produces:** service `postgres` (image `pgvector/pgvector:pg17`, volume `pgdata`), `ollama` (`ollama/ollama`, volume `ollama`), `mailpit` (`axllent/mailpit`); connection string dev `Host=localhost;Port=5432;Database=tutorplatform;Username=postgres;Password=changeme`.

- [ ] Viết compose: `name: tutorplatform`; env `${POSTGRES_PASSWORD:-changeme}` v.v.; healthcheck: postgres `pg_isready`, ollama `ollama list`, mailpit `/livez`; `restart: unless-stopped`.
- [ ] `docker-compose.gpu.yml`: chỉ thêm `deploy.resources.reservations.devices` (nvidia) cho ollama.
- [ ] `.gitattributes`: `* text=auto`, `*.sh eol=lf`, `*.ps1 eol=crlf`, binary cho font/ảnh.
- [ ] Kiểm: `docker compose -f infra/docker-compose.yml config` (không có `.env`) → không lỗi; `up -d` → `docker compose ps` cả 3 `healthy`; `docker exec ... psql -U postgres -tc "select 1 from pg_available_extensions where name='vector'"` → `1`; `curl http://localhost:8025` → 200; `curl http://localhost:11434/api/version` → JSON.
- [ ] Commit `chore(infra): them docker compose postgres pgvector, ollama, mailpit`.

### Task 2: Solution .NET theo Clean Architecture
Giao: `backend-dotnet`.

**Files:**
- Create: `backend/TutorPlatform.slnx`, `backend/Directory.Build.props`, `backend/Directory.Packages.props`, `backend/global.json` (SDK 10.0.x, rollForward latestFeature), `.config/dotnet-tools.json` (csharpier)
- Create: `backend/src/TutorPlatform.{Domain,Application,Infrastructure,Api}/*.csproj`, mỗi project một `DependencyInjection.cs`/marker `AssemblyReference.cs`
- Create: `backend/src/TutorPlatform.Api/Program.cs`, `appsettings.json` (khoá rỗng: `ConnectionStrings:Default`, `AI:Provider`=`Ollama`), `Properties/launchSettings.json` (http 5080)
- Test: `backend/tests/TutorPlatform.UnitTests/ArchitectureTests.cs`, `backend/tests/TutorPlatform.IntegrationTests/HealthEndpointTests.cs` (+ `ApiFactory.cs`)

**Interfaces — Produces:**
- `public static IServiceCollection AddApplication(this IServiceCollection)` (Application), `AddInfrastructure(this IServiceCollection, IConfiguration)` (Infrastructure) — rỗng, để giai đoạn sau đăng ký.
- `GET /health` → 200, body `Healthy` (`AddHealthChecks()` + `MapHealthChecks("/health")`), cho phép ẩn danh.
- `public partial class Program;` để `WebApplicationFactory<Program>` dùng.

- [ ] Test trước: `ArchitectureTests` (NetArchTest.Rules) — `Domain_ShouldNotDependOn_OtherLayers` (Application, Infrastructure, Api, `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`), `Application_ShouldNotDependOn_InfrastructureOrApi` (+ EF Core, AspNetCore). `HealthEndpointTests.Get_Health_Returns200Healthy`.
- [ ] Chạy `dotnet test backend/TutorPlatform.slnx` → FAIL (chưa có project/endpoint).
- [ ] Tạo project, tham chiếu đúng chiều, Program tối thiểu; `dotnet tool restore`; `dotnet csharpier check backend`.
- [ ] `dotnet build backend/TutorPlatform.slnx -warnaserror` + `dotnet test ...` → PASS; `dotnet run --project backend/src/TutorPlatform.Api` → `curl localhost:5080/health` = `Healthy`.
- [ ] Commit `chore(backend): khoi tao solution Clean Architecture va health check`.

### Task 3: Web React + token thiết kế
Giao: `web-react` (đọc skill `ui-design-system` trước).

**Files:**
- Create bằng `npm create vite@latest web -- --template react-ts`, rồi: `web/src/styles/tokens.css` (bảng màu sáng/tối của skill, `prefers-color-scheme` + `[data-theme]`), `web/src/app/App.tsx`, `web/src/app/router.tsx` (React Router, 1 route `/`), `web/src/app/providers.tsx` (QueryClientProvider), `web/src/features/home/HomePage.tsx`, `web/src/lib/` (trống + `cn.ts`)
- Config: Tailwind v4 (`@tailwindcss/vite`) map token → theme, alias `@/` → `src/`, ESLint flat config + Prettier, Vitest + Testing Library + jsdom, `.nvmrc` (`24`)
- Test: `web/src/features/home/HomePage.test.tsx`

**Interfaces — Produces:** scripts `dev`, `build`, `lint`, `test` (vitest), `format`; `gen:api` khai báo sẵn (`openapi-typescript http://localhost:5080/openapi/v1.json -o src/api/generated/schema.ts`) — chạy được từ giai đoạn 1.

- [ ] Test trước: `HomePage` render heading chứa "TutorPlatform" và đoạn mô tả tiếng Việt; không có số liệu bịa.
- [ ] Trang khung: tiêu đề Lora, thân Be Vietnam Pro, căn trái, bố cục bất đối xứng 7/5, 1 nút primary; chuỗi hiển thị gom vào `src/lib/i18n/vi.ts`.
- [ ] `npm run lint && npx tsc --noEmit && npm run test -- --run && npm run build` → PASS.
- [ ] Chụp màn hình bằng MCP playwright 1440px + 390px, sáng + tối; tự soi theo checklist skill.
- [ ] Commit `chore(web): khoi tao Vite React TypeScript va token thiet ke`.

### Task 4: App Flutter + theme
Giao: `mobile-flutter` (đọc skill `ui-design-system` trước).

**Files:**
- Create bằng `flutter create --org vn.edu --project-name tutorplatform --platforms android,ios mobile` (applicationId sửa thành `vn.edu.tutorplatform`, minSdk 24)
- Create: `mobile/lib/main.dart`, `mobile/lib/app/app.dart` (`TutorPlatformApp`, `MaterialApp.router`), `mobile/lib/app/router.dart` (go_router, route `/`), `mobile/lib/core/theme/{app_colors,app_typography,app_theme}.dart` (`ColorScheme` đặt tay khớp web, sáng + tối), `mobile/lib/features/home/home_screen.dart`, `mobile/assets/fonts/` (Be Vietnam Pro, Lora — OFL, kèm `OFL.txt`)
- Config: `analysis_options.yaml` dùng `very_good_analysis`; deps `flutter_riverpod`, `go_router`, `phosphor_flutter`
- Test: `mobile/test/app_test.dart`

**Interfaces — Produces:** `const String apiBaseUrl = String.fromEnvironment('API_BASE_URL', defaultValue: 'http://10.0.2.2:5080')` ở `lib/core/config/env.dart`.

- [ ] Test trước: pump `ProviderScope(child: TutorPlatformApp())` → thấy text "TutorPlatform"; theme sáng có `colorScheme.primary == Color(0xFF0F5C4D)`, tối `Color(0xFF3FB59A)`.
- [ ] `flutter pub get && flutter analyze && flutter test` → 0 issue, PASS.
- [ ] Commit `chore(mobile): khoi tao ung dung Flutter va theme`.

### Task 5: Thư mục AI
Giao: `ai-local`.

**Files:** `ai/README.md`, `ai/scripts/pull-models.sh`, `ai/scripts/pull-models.ps1`, `ai/prompts/.gitkeep`, `ai/rag-samples/.gitkeep`

- [ ] Script gọi `docker compose -f infra/docker-compose.yml exec ollama ollama pull qwen2.5:7b-instruct` và `nomic-embed-text`; tham số tuỳ chọn để kéo bản 3B (`qwen2.5:3b-instruct`) cho máy yếu.
- [ ] Kiểm: `bash -n ai/scripts/pull-models.sh`; chạy thật kéo `nomic-embed-text` (nhỏ) → `ollama list` có model.
- [ ] Commit `chore(ai): them script tai model Ollama`.

### Task 6: GitHub Actions CI
Giao: tự làm.

**Files:** `.github/workflows/ci.yml`, `.github/dependabot.yml`

- [ ] Trigger: push `main`, pull_request; `paths-filter` không dùng (đơn giản, 3 job luôn chạy); `concurrency` huỷ run cũ.
- [ ] Job `backend` (ubuntu-latest, `actions/setup-dotnet` theo `global.json`): restore → `dotnet tool restore && dotnet csharpier check backend` → build `-warnaserror` → test `--filter "Category!=AI"`.
- [ ] Job `web` (Node 24, cache npm): `npm ci`, lint, `tsc --noEmit`, test, build.
- [ ] Job `mobile` (`subosito/flutter-action`, channel stable, cache): `flutter pub get`, `flutter analyze`, `flutter test`.
- [ ] Job `infra`: `docker compose -f infra/docker-compose.yml config -q`.
- [ ] Kiểm cục bộ: chạy đúng từng lệnh của các job trên máy → PASS. (CI xanh thật chỉ xác nhận được sau khi push — sẽ hỏi bạn.)
- [ ] Commit `ci: them workflow build va test backend, web, mobile`.

### Task 7: README, ADR, roadmap
Giao: tự làm.

**Files:** `README.md`, `docs/adr/0001-monorepo-clean-architecture.md`, `docs/ROADMAP.md`

- [ ] README: giới thiệu, yêu cầu cài đặt (phiên bản), chạy nhanh (compose → model → API → web → mobile), cấu trúc thư mục, lệnh test, badge CI.
- [ ] ADR 0001: monorepo; Clean Architecture 4 lớp; slnx + quản lý package tập trung; Minimal API; mediator miễn phí thay MediatR; Ollama cục bộ + compose override GPU.
- [ ] Sau review + `/check` xanh: đánh dấu ☑ giai đoạn 0 trong ROADMAP.
- [ ] Commit `docs: them README, ADR 0001 va cap nhat roadmap`.

### Sau các task
- `qa-tester` rà test còn thiếu; `code-reviewer` + `security-auditor` review toàn nhánh; sửa mục Nghiêm trọng/High.
- Chạy `/check`, báo kết quả thật. Hỏi trước khi push / mở PR.
