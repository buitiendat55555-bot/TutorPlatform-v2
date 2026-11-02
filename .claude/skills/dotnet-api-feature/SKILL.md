---
name: dotnet-api-feature
description: Quy trình thêm một tính năng/endpoint mới vào backend ASP.NET Core theo Clean Architecture của TutorPlatform (entity, command/query, handler, validator, endpoint, test). Dùng khi được yêu cầu thêm hoặc sửa API.
---
# Thêm tính năng backend

## Thứ tự thực hiện
1. **Domain** (`src/TutorPlatform.Domain/<Module>/`): entity có constructor/factory đảm bảo bất biến, không setter public tùy tiện. Enum, domain error.
2. **Application** (`src/TutorPlatform.Application/<Module>/<UseCase>/`):
   - `XxxCommand.cs` / `XxxQuery.cs` (record) + `XxxHandler.cs` + `XxxValidator.cs` (FluentValidation) + DTO trả về.
   - Handler trả `Result<T>` (thành công/lỗi nghiệp vụ), không ném exception cho lỗi nghiệp vụ.
   - Truy cập dữ liệu qua `IAppDbContext` (interface), dùng `AsNoTracking()` + projection `Select` cho query.
3. **Infrastructure**: cấu hình EF (`IEntityTypeConfiguration<T>`), dịch vụ ngoài. Đổi schema → skill `ef-core-migration`.
4. **Api** (`src/TutorPlatform.Api/Endpoints/<Module>Endpoints.cs`): `MapGroup("/api/<module>")`, `.RequireAuthorization(policy)`, `.WithName()`, `.Produces<T>()`, chuyển `Result` → `TypedResults` / `ProblemDetails`.
5. **Test**: unit test cho handler (happy path + từng lỗi validate + lỗi quyền); integration test gọi HTTP thật qua `WebApplicationFactory` với PostgreSQL Testcontainers.

## Mẫu endpoint
```csharp
public static class BookingEndpoints
{
    public static RouteGroupBuilder MapBookings(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/bookings").WithTags("Bookings").RequireAuthorization();
        g.MapPost("/", async (CreateBookingCommand cmd, ISender sender, CancellationToken ct) =>
            (await sender.Send(cmd, ct)).ToHttpResult(id => TypedResults.Created($"/api/bookings/{id}", new { id })))
         .RequireAuthorization(Policies.Student);
        return g;
    }
}
```

## Checklist trước khi xong
- [ ] Kiểm tra quyền sở hữu (user hiện tại có được thao tác bản ghi này?)
- [ ] Validator đủ; lỗi trả 400 ProblemDetails có `errors`
- [ ] Phân trang cho danh sách
- [ ] `dotnet build` + `dotnet test` xanh
- [ ] OpenAPI hiển thị đúng ở /scalar; nếu web/mobile dùng → nhắc chạy `npm run gen:api`
