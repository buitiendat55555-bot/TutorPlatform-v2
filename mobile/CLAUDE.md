# mobile/ — Flutter
- Package id: `vn.edu.tutorplatform`. Android minSdk 24.
- Lệnh: `flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5080`, `flutter analyze`, `flutter test`, `dart run build_runner build -d`.
- State: Riverpod (riverpod_generator). Điều hướng: go_router. HTTP: dio. Lưu token: flutter_secure_storage.
- File sinh tự động (`*.g.dart`, `*.freezed.dart`) không sửa tay.
- Lint: `very_good_analysis` hoặc `flutter_lints` nghiêm ngặt; không để warning.
- Skill liên quan: flutter-feature, signalr-realtime, vnpay-payment (WebView), local-ai-ollama (màn hình trợ giảng).
- **Giao diện**: bắt buộc theo skill `ui-design-system` (token ở `lib/core/theme/`, `ColorScheme` đặt tay khớp web, font bundle offline, icon phosphor_flutter). Chụp màn hình emulator để tự kiểm tra.
