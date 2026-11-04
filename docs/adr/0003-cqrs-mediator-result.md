# ADR 0003 — CQRS nhẹ với Mediator, Result thay exception, Application không phụ thuộc EF Core

- Trạng thái: Chấp nhận
- Ngày: 2026-11-04
- Giai đoạn: 1 (Nền backend)

## Bối cảnh
CLAUDE.md yêu cầu endpoint không chứa logic nghiệp vụ (chỉ nhận request → gửi Command/Query → trả kết quả), lỗi trả `ProblemDetails`, và không dùng MediatR bản thương mại. Test kiến trúc từ giai đoạn 0 cấm Application tham chiếu EF Core và ASP.NET Core.

## Quyết định
1. **Thư viện `Mediator` (martinothamar, MIT, source generator) v3.** Mỗi use case là một `record` Command/Query + Handler + Validator (FluentValidation) trong `Application/<Module>/<UseCase>/`. Handler đăng ký Scoped để dùng chung `DbContext` theo request. Không reflection lúc chạy, an toàn AOT.
2. **`Result` / `Result<T>` + `Error`** cho lỗi nghiệp vụ, không ném exception. `ErrorType` (Validation, NotFound, Conflict, Unauthorized, Forbidden, Failure) ánh xạ sang 400/404/409/401/403/500 trong `ResultExtensions.ToHttpResult`; ProblemDetails luôn có `code` (tiếng Anh, ổn định cho client) và `detail` (tiếng Việt).
3. **Validation trong pipeline:** `ValidationBehavior` chạy validator trước handler và trả `Result` lỗi Validation. Để tạo kết quả lỗi cho `TResponse` generic không cần reflection, `Result`/`Result<T>` cài `IFailureFactory<TSelf>` với `static abstract TSelf Failure(Error)`; behavior ràng buộc `where TResponse : IFailureFactory<TResponse>`.
4. **`DomainException`** chỉ là chốt chặn cuối cho bất biến của entity (lỗi lập trình hoặc dữ liệu đã lọt qua validator) và được `GlobalExceptionHandler` chuyển thành 400. Exception khác → 500 không lộ chi tiết (trừ Development).
5. **Application không tham chiếu EF Core.** `IAppDbContext` chỉ lộ `IQueryable<T>`, `Add/Remove`, `SaveChangesAsync`; thao tác async (`ToListAsync`, `CountAsync`, `FirstOrDefaultAsync`, `AnyAsync`) đi qua `IQueryExecutor` do Infrastructure cài bằng EF. Bảng Identity được đọc qua interface riêng (`IUserReadService`). Giao dịch nhiều bước qua `IUnitOfWork.ExecuteInTransactionAsync`.
6. **Phân trang chuẩn:** `PageRequest` (page ≥ 1, pageSize 1..100, mặc định 20) → `PagedResult<T>(Items, Page, PageSize, TotalCount, TotalPages)` qua `ToPagedResultAsync`.

## Phương án đã cân nhắc
- **MediatR:** bản mới đổi sang giấy phép thương mại.
- **Application tham chiếu EF Core trực tiếp** (phổ biến trong template Clean Architecture): code ngắn hơn, nhưng phá test kiến trúc và khoá Application vào EF. Chọn giữ luật, chấp nhận thêm lớp `IQueryExecutor`.
- **Exception cho lỗi nghiệp vụ:** dễ viết nhưng luồng điều khiển ẩn, khó test và tốn chi phí; chỉ giữ cho bất biến domain.

## Hệ quả
- Unit test handler dùng danh sách trong bộ nhớ (`EfQueryExecutor` chạy đồng bộ với `IQueryable` không phải EF) và NSubstitute cho interface.
- Mỗi use case mới tốn thêm vài file nhỏ; skill `dotnet-api-feature` mô tả thứ tự thực hiện.
- Truy vấn phức tạp cần `Include`/hàm riêng của EF phải đưa vào interface đọc ở Infrastructure.
