# TutorPlatform — ứng dụng di động (Flutter)

```bash
flutter pub get
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5080
flutter analyze
flutter test
```

- Theme lấy từ token của `docs/design/HE-THONG-THIET-KE.md` (`lib/core/theme/`), khớp web.
- Font Be Vietnam Pro và Lora bundle offline trong `assets/fonts/` (giấy phép OFL kèm theo).
- Icon Phosphor qua `lib/core/theme/app_icons.dart` (xem chú thích trong file về lỗi tương thích của `phosphor_flutter` 2.1.0).

## Chạy với backend thật

1. Hạ tầng + API (từ thư mục gốc repo):
   ```bash
   docker compose -f infra/docker-compose.yml up -d
   dotnet run --project backend/src/TutorPlatform.Api --launch-profile http -- --urls http://0.0.0.0:5080
   ```
   Nghe `0.0.0.0` để emulator/thiết bị thật gọi được. Mật khẩu tài khoản demo nằm trong `dotnet user-secrets` (`Seed:DemoPassword`), không commit.
2. Thanh toán giả lập: đặt `Payments__Provider=Simulated` và `Payments__Simulator__BaseUrl` là địa chỉ **mà thiết bị truy cập được** (emulator: `http://10.0.2.2:5080`). WebView chỉ cho phép host này.
3. Địa chỉ API (`--dart-define=API_BASE_URL=...`):

   | Môi trường | Giá trị |
   |---|---|
   | Android emulator | `http://10.0.2.2:5080` (10.0.2.2 = máy host) |
   | Thiết bị thật cùng Wi-Fi | `http://<IP LAN máy dev>:5080` (mở cổng 5080 ở tường lửa) |
   | iOS simulator | `http://localhost:5080` |

   HTTP thường (cleartext) chỉ được bật cho bản **debug** (`android/app/src/debug/res/xml/network_security_config.xml`); bản release bắt buộc HTTPS.
4. Build + cài APK debug:
   ```bash
   flutter build apk --debug --dart-define=API_BASE_URL=http://10.0.2.2:5080
   adb install -r build/app/outputs/flutter-apk/app-debug.apk
   ```

### NDK
`android/app/build.gradle.kts` ghim `ndkVersion = "30.0.16248370"` (máy dev cài NDK 30; Flutter mặc định đòi 28.2). Máy khác: cài đúng NDK này (`sdkmanager "ndk;30.0.16248370"`) hoặc sửa `ndkVersion`. CI chỉ chạy analyze + test nên không cần NDK.

### Quyền Android (AndroidManifest chính)
`INTERNET`, `ACCESS_NETWORK_STATE`, `CAMERA`, `RECORD_AUDIO`, `MODIFY_AUDIO_SETTINGS`, `BLUETOOTH_CONNECT` (phòng học WebRTC). Camera/micro được xin lúc vào sảnh phòng học (có hộp giải thích tiếng Việt trước hộp thoại hệ thống); từ chối vẫn vào được chỉ với bảng trắng. Cấp quyền nhanh trên emulator: `adb shell pm grant vn.edu.tutorplatform android.permission.CAMERA` (tương tự `RECORD_AUDIO`).

## Test theo tag
| Lệnh | Mục đích |
|---|---|
| `flutter test` | widget/unit test (mặc định, chạy trong CI); bỏ qua tag `screenshots` và `contract` |
| `flutter test --run-skipped --tags screenshots --update-goldens test/screenshots` | sinh ảnh màn hình sáng/tối vào `docs/screenshots/phase-6/` |
| `DEMO_PASSWORD=... flutter test --run-skipped --tags contract --dart-define=API_BASE_URL=http://localhost:5080 test/contract` | contract test với backend thật (đăng nhập, lịch, ví, chat, thông báo, phòng học, thanh toán giả lập) |

Contract test thanh toán gọi URL cổng giả lập từ máy dev, nên chạy nó với API đặt `Payments__Simulator__BaseUrl=http://localhost:5080` (không phải `10.0.2.2`).

Kiểm tra trước khi push: `dart format --set-exit-if-changed lib test && flutter analyze && flutter test`. Sau khi đổi model/provider: `dart run build_runner build -d` (file sinh được commit; CI kiểm không lệch).
