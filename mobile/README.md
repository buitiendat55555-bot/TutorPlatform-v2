# TutorPlatform — ứng dụng di động (Flutter)

```bash
flutter pub get
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5080
flutter analyze
flutter test
```

- Theme lấy từ token của skill `ui-design-system` (`lib/core/theme/`), khớp web.
- Font Be Vietnam Pro và Lora bundle offline trong `assets/fonts/` (giấy phép OFL kèm theo).
- Icon Phosphor qua `lib/core/theme/app_icons.dart` (xem chú thích trong file về lỗi tương thích của `phosphor_flutter` 2.1.0).
