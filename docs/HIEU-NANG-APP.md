# Hiệu năng ứng dụng di động (Đợt 14)

## 1. Đã đo: thời gian mở app nguội

| Mục | Giá trị |
|---|---|
| Bản đo | Release thử LAN, x86_64, đã R8 + obfuscate + nén thư viện native (`GiaSuViet-LAN-x86_64.apk`, Đợt 13) |
| Máy | Máy ảo Android `GiaSuViet` (x86_64, GPU giả lập phần mềm `swiftshader_indirect`) trên máy dev Windows |
| Cách đo | `adb shell am force-stop`, rồi `adb shell am start -W -n vn.edu.tutorplatform.lan/vn.edu.tutorplatform.MainActivity`; lấy `TotalTime`, 6 lần liên tiếp |
| Kết quả (ms) | 1747, 1521, 1299, 1233, 1409, 1353 |
| Trung vị | **≈ 1,38 s**; lần đầu sau khi cài chậm nhất (1,75 s) |

`TotalTime` là thời gian từ lệnh mở tới khung hình đầu tiên của Activity. Màn chờ (splash) có nhận diện Gia Sư Việt hiện ngay ở khung đó. Số đo trên máy ảo dùng GPU phần mềm, nên điện thoại thật sẽ khác. Chưa có số trên điện thoại thật.

## 2. Chưa đo được: giật khung khi cuộn và trong phòng học

Công cụ đã sẵn sàng:

- `mobile/integration_test/perf_test.dart`. Test đăng nhập học viên, cuộn trang Khám phá (danh sách gia sư) 8 lần, rồi vào phòng học 1-1 nếu phòng đang mở: ngồi yên 8 giây, sau đó thả cảm xúc 3 lần.
- Mỗi đoạn được bọc trong `watchPerformance` và in một dòng `PERF {...}`, gồm thời gian build và raster trung bình, p90, khung chậm nhất, cùng số khung vượt 16 ms.
- `mobile/test_driver/integration_test.dart` để chạy bằng `flutter drive`.
- `scripts/demo-e2e.sh --target <tệp> --profile` chạy test ở **profile mode**. Số đo của debug mode không có ý nghĩa vì debug chậm hơn nhiều lần.
- `android/app/build.gradle.kts`: khi đặt `TP_LAN_HOST`, cấu hình mạng LAN áp cho cả bản profile. Bản profile lấy manifest của `main` (chặn HTTP), nên không có bước này thì app bản profile không gọi được API `http://10.0.2.2:5081`. Đã kiểm bằng `:app:processProfileMainManifest`.

Lệnh chạy:

```bash
infra/scripts/demo-local.sh --reset --no-build --start-in 16   # phòng 1-1 mở sau ≤ 45 phút
TP_LAN_HOST=10.0.2.2 mobile/scripts/demo-e2e.sh \
  --target integration_test/perf_test.dart --profile
```

**Vì sao chưa có số.** Ngày 13/12, lượt đo đầu tiên đang build bản profile thì Claude Code dừng cả máy ảo lẫn lệnh build vì máy dev sắp hết RAM. Máy có 16 GB, máy ảo chiếm khoảng 5,5 GB, Gradle khoảng 1,5 GB, Docker/WSL khoảng 1 GB. Theo luật của đợt ("gặp trở ngại thì chọn cách an toàn nhất, bỏ qua và ghi lý do"), tôi không chạy lại. Vì chưa đo được, cũng **không sửa gì về hiệu năng khung hình**: sửa mà không có số trước/sau là đoán.

Khi chạy lại, nên làm theo thứ tự:

1. Tắt Ollama và stack `tutorplatform-*` (bản dev).
2. Đóng trình duyệt.
3. Chạy lệnh trên khi máy còn ≥ 6 GB RAM trống.

## 3. Những chỗ nên xem đầu tiên khi có số

Danh sách dưới đây lấy từ đọc mã, **chưa được đo xác nhận**:

- Trang Khám phá (`lib/features/home/home_screen.dart`) dựng mọi thẻ gia sư nổi bật trong một `Column` duy nhất bên trong `ListView`. Nếu danh sách dài, nên chuyển sang `SliverList` để chỉ dựng thẻ đang hiện.
- `NotebookBackground` (`lib/core/widgets/ds/notebook.dart`) dùng `ShaderMask`, tức một lớp `saveLayer`, ở dải đầu trang. Nếu raster p90 cao khi cuộn, nên bọc `RepaintBoundary` quanh nền, hoặc vẽ sẵn độ mờ dần trong `CustomPainter` thay cho `ShaderMask`.
- Phòng học: lưới video và các lớp phủ cảm xúc dùng `Opacity`/hoạt ảnh. Nên đo `phong_hoc_1_1_tha_cam_xuc` trước rồi mới tính.
