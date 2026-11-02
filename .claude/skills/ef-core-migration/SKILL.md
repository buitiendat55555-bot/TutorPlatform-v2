---
name: ef-core-migration
description: Cách thay đổi schema PostgreSQL bằng EF Core migration an toàn (thêm bảng/cột/index, pgvector, seed). Dùng mỗi khi sửa entity hoặc cấu hình EF.
---
# EF Core migration

1. Sửa entity + `IEntityTypeConfiguration<T>` (tên bảng snake_case qua `UseSnakeCaseNamingConvention()`).
2. Tạo migration với tên mô tả, PascalCase:
   `dotnet ef migrations add AddTutorAvailability -p backend/src/TutorPlatform.Infrastructure -s backend/src/TutorPlatform.Api`
3. **Đọc lại file migration sinh ra**: kiểm tra không drop cột/bảng ngoài ý muốn, có index cho khóa ngoại và cột lọc thường dùng, cột tiền `numeric(18,2)`.
4. pgvector: `modelBuilder.HasPostgresExtension("vector")`, cột `Vector` kích thước khớp model embedding (nomic-embed-text = 768), index `HasMethod("hnsw").HasOperators("vector_cosine_ops")`.
5. Áp dụng lên DB dev: `dotnet ef database update ...` (lệnh này cần người dùng xác nhận).
6. Dữ liệu demo nằm ở `DemoSeeder` chạy khi `Seed:Demo=true`, idempotent (kiểm tra tồn tại trước khi thêm). Không seed bằng migration.

Cấm: `ExecuteSqlRaw("ALTER TABLE ...")` lúc khởi động; sửa migration đã được commit lên main (tạo migration mới thay thế).
