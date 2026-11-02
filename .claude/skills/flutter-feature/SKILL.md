---
name: flutter-feature
description: Quy trình thêm một màn hình/tính năng vào app Flutter của TutorPlatform (data/domain/presentation, Riverpod, go_router, dio, widget test). Dùng khi làm việc trong mobile/.
---
# Thêm tính năng mobile

Cấu trúc: `lib/features/<feature>/`
```
data/        <feature>_api.dart (dio), dto (freezed), <feature>_repository_impl.dart
domain/      entity (freezed), <feature>_repository.dart (abstract)
presentation/ <name>_screen.dart, widgets/, <name>_controller.dart (@riverpod)
```
Bước làm:
1. Xem endpoint trong OpenAPI backend (`/openapi/v1.json`) để tạo DTO đúng tên trường.
2. Viết repository + provider; lỗi mạng chuyển thành `AppException` có thông báo tiếng Việt.
3. Màn hình dùng `ref.watch(...)` với `AsyncValue.when(data/loading/error)`; có pull-to-refresh cho danh sách; phân trang vô hạn.
4. Thêm route vào `lib/app/router.dart` (có guard đăng nhập theo vai trò).
5. `dart run build_runner build -d` → `flutter analyze` → `flutter test`.
6. Viết widget test với `ProviderScope(overrides: [...])` mock repository.
7. Nếu app đang chạy, dùng MCP Dart để hot reload và kiểm tra lỗi runtime.

Ghi nhớ: Android emulator gọi backend ở `http://10.0.2.2:5080`; bật cleartext chỉ trong build debug.
