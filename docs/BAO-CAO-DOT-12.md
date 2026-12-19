# Báo cáo Đợt 12 — Hoàn thiện giao diện "Vở ô li"

- Ngày: 2026-12-12, nhánh `feat/lop-hoc-tuong-tac` (không merge, không deploy, không đụng Neon/Render/Cloudflare).
- Mục tiêu: chụp toàn bộ màn học viên + gia sư trên máy ảo, sửa các điểm còn lại của Đợt 11 và hai phần "Bổ sung Đợt 12" (góp ý sau khi xem ảnh), làm `chat_thread_controller_test` hết chập chờn, soát màn "bằng mắt hội đồng".
- Đăng nhập máy ảo: script đọc `C:\DoAn\keys\demo-local.env` trong một subshell rồi gõ bằng `adb input text`; mật khẩu không được in, ghi log, chụp hay commit. Không đọc file nào khác trong `C:\DoAn\keys`.
- **Không có migration mới, không đổi API.** Có sửa seed demo (dữ liệu mẫu) và một trường mới trong DTO tập trung (`xpToday`, `streakDays`, không đổi schema CSDL).

## 1. Đã làm

### Mục còn lại của Đợt 11
| Commit | Nội dung |
|---|---|
| `6352e0b` | Bỏ vệt nâu cạnh con dấu "Giỏi lắm!" |
| `1f97bb9` | Tiêu đề phòng học nhóm không bị cắt |
| `eaa2109` | Bảng trắng theo giấy vở ô li |
| `95ca588` | Thẻ đục đổi màu khi chạm, cả khi bật "giảm chuyển động" |
| `4198837` | `chat_thread_controller_test` chờ theo điều kiện thay cho số khung cố định — hết chập chờn |

### Bổ sung Đợt 12 (phần 1 và 2, theo góp ý xem ảnh)
| Commit | Nội dung |
|---|---|
| `f9c49d9` | Ký hiệu toán (Δ √ π ≥ ≤ ∞ α) không còn mất trong chữ thường (font dự phòng) |
| `55551ec`, `42310dc` | Đăng nhập: tờ giấy form liền tới đáy; đăng nhập vai trò khác không dừng ở màn "không có quyền" |
| `652da96` | Bộ ảnh golden ghi theo đợt (`dot-12/truoc`, `dot-12/sau`) |
| `0a26c4a` | Seed thật hơn: gia sư Lan có buổi ngày mai và yêu cầu chờ xác nhận |
| `c0a4037`, `94cfe7e`, `14e8737` | Thẻ ôn ngắn lại, chữ nằm trên dòng kẻ, lật 3D, nhãn mức nhớ |
| `98a93e8`, `ff6ca06`, `c65da4d` | Học tập trung: trang vở, XP hôm nay, chuỗi ngày liên tiếp (tính theo giờ Việt Nam qua nửa đêm), khu vườn |
| `1523187` | Mỗi môn một màu; tiếng Anh dùng chữ "Aa" thay icon có chữ Hán |
| `2c55d9c` | Vai trò là nhãn trong đầu trang Tài khoản; chưa có ảnh thì dùng chân dung vẽ tay trên ô vở (không dùng chữ cái đầu trên nền gradient) |
| `22c6665`, `96ba8db` | Hồ sơ gia sư bỏ khoảng trống; trang chủ gia sư chào bằng tên, bỏ "Định kỳ · 0 buổi" |
| `53feae4` | Thanh tab Lịch học có gợi ý vuốt; tiêu đề đặt lịch 2 dòng |
| `3d18874` | Ô video chưa có hình là trang vở có chân dung; lưới lớp nhóm lấp đầy |
| `631cbd1` | Khung lời giảng trực tiếp khi gia sư ghi, thu gọn được |
| `6933c29` | Hội thoại trợ giảng ngắn nằm sát trên; ba chế độ trả lời chia đều bề ngang |
| `d37782d` | Cập nhật ảnh golden (332 ảnh) |

### Review mã + soát màn trên máy ảo
| Commit | Nội dung |
|---|---|
| `9f0192b` | Sửa góp ý review: lời giảng trực tiếp dùng `ListView(reverse)` + chống trùng đoạn theo id, xoá khi bật ghi lại; hội thoại ngắn tính theo số mục; chào gia sư khi tên rỗng; kiểm vai trò theo đường dẫn đã bỏ query |
| `1a8eeb1` | `schema.ts` sinh lại; `demo-local.sh --whisper-volume`; test thanh toán web hết chập chờn (1/4 lần đỏ trước khi sửa) |
| `ac23036` | Thanh trạng thái không đè chữ khi cuộn (`StatusBarScrim`); lịch đã xong không ghi "Không còn buổi sắp tới"; ngày "Đặt lúc" mẫu trước buổi học; biểu thức toán không gãy dòng ở dấu `=`, `+`… |
| `87ad807` | 3 phiên tập trung mẫu được cộng XP như luồng thật (trước hiện 0 XP) |
| `d271a5d` | Đánh giá mẫu ghi ngày sau buổi học cuối (trước là giờ chạy seed) |
| `cffee34` | Câu hỏi trong hội thoại trợ giảng hiện công thức như câu trả lời (`x^2` → `x²`) |
| `8fda47b` | Danh sách có số trong câu trả lời AI giữ số thật khi bị gạch đầu dòng chen giữa (trước hiện "1." mọi mục) |
| `c2ba39a` | Sổ ví mẫu ghi theo ngày trả tiền/giải ngân thật, "Số dư sau" khớp thứ tự (trước mọi dòng mang ngày chạy seed) |
| `531a8d0` | Sảnh lớp nhóm ghi tên lớp thay vì tên một học viên |
| `df08a29`, `f955a7a` | Thanh "Mức hiểu bài" không cắt "Chưa có tín hiệu" thành "Chưa…"; khi chưa có tín hiệu chỉ ghi chữ, không tràn ở 360dp chữ 1.3 |
| `dcab488` | Ảnh máy ảo |

Mỗi lỗi sửa đều có test; các test mới đã được xác nhận đỏ trên mã cũ (chạy thử hoặc lập luận trực tiếp: ví dụ trước đây journal luôn mang đúng giờ seed nên điều kiện `CreatedAt < now` không thể đúng).

## 2. Ảnh trước / sau

### Golden 360dp (`docs/screenshots/dot-12/truoc`, `.../sau`)
| Màn | Sáng — trước | Sáng — sau | Tối — trước | Tối — sau |
|---|---|---|---|---|
| 01-khoi-dong | <img src="screenshots/dot-12/truoc/01-khoi-dong-sang.png" width="150"> | <img src="screenshots/dot-12/sau/01-khoi-dong-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/01-khoi-dong-toi.png" width="150"> | <img src="screenshots/dot-12/sau/01-khoi-dong-toi.png" width="150"> |
| 02-khach-trang-chu | <img src="screenshots/dot-12/truoc/02-khach-trang-chu-sang.png" width="150"> | <img src="screenshots/dot-12/sau/02-khach-trang-chu-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/02-khach-trang-chu-toi.png" width="150"> | <img src="screenshots/dot-12/sau/02-khach-trang-chu-toi.png" width="150"> |
| 03-dang-nhap | <img src="screenshots/dot-12/truoc/03-dang-nhap-sang.png" width="150"> | <img src="screenshots/dot-12/sau/03-dang-nhap-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/03-dang-nhap-toi.png" width="150"> | <img src="screenshots/dot-12/sau/03-dang-nhap-toi.png" width="150"> |
| 04-dang-ky | <img src="screenshots/dot-12/truoc/04-dang-ky-sang.png" width="150"> | <img src="screenshots/dot-12/sau/04-dang-ky-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/04-dang-ky-toi.png" width="150"> | <img src="screenshots/dot-12/sau/04-dang-ky-toi.png" width="150"> |
| 05-hoc-vien-trang-chu | <img src="screenshots/dot-12/truoc/05-hoc-vien-trang-chu-sang.png" width="150"> | <img src="screenshots/dot-12/sau/05-hoc-vien-trang-chu-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/05-hoc-vien-trang-chu-toi.png" width="150"> | <img src="screenshots/dot-12/sau/05-hoc-vien-trang-chu-toi.png" width="150"> |
| 06-gia-su-trang-chu | <img src="screenshots/dot-12/truoc/06-gia-su-trang-chu-sang.png" width="150"> | <img src="screenshots/dot-12/sau/06-gia-su-trang-chu-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/06-gia-su-trang-chu-toi.png" width="150"> | <img src="screenshots/dot-12/sau/06-gia-su-trang-chu-toi.png" width="150"> |
| 07-tim-gia-su | <img src="screenshots/dot-12/truoc/07-tim-gia-su-sang.png" width="150"> | <img src="screenshots/dot-12/sau/07-tim-gia-su-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/07-tim-gia-su-toi.png" width="150"> | <img src="screenshots/dot-12/sau/07-tim-gia-su-toi.png" width="150"> |
| 08-ho-so-gia-su | <img src="screenshots/dot-12/truoc/08-ho-so-gia-su-sang.png" width="150"> | <img src="screenshots/dot-12/sau/08-ho-so-gia-su-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/08-ho-so-gia-su-toi.png" width="150"> | <img src="screenshots/dot-12/sau/08-ho-so-gia-su-toi.png" width="150"> |
| 09-dat-lich-chon-gio | <img src="screenshots/dot-12/truoc/09-dat-lich-chon-gio-sang.png" width="150"> | <img src="screenshots/dot-12/sau/09-dat-lich-chon-gio-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/09-dat-lich-chon-gio-toi.png" width="150"> | <img src="screenshots/dot-12/sau/09-dat-lich-chon-gio-toi.png" width="150"> |
| 10-dat-lich-xem-lai | <img src="screenshots/dot-12/truoc/10-dat-lich-xem-lai-sang.png" width="150"> | <img src="screenshots/dot-12/sau/10-dat-lich-xem-lai-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/10-dat-lich-xem-lai-toi.png" width="150"> | <img src="screenshots/dot-12/sau/10-dat-lich-xem-lai-toi.png" width="150"> |
| 11-thanh-toan | <img src="screenshots/dot-12/truoc/11-thanh-toan-sang.png" width="150"> | <img src="screenshots/dot-12/sau/11-thanh-toan-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/11-thanh-toan-toi.png" width="150"> | <img src="screenshots/dot-12/sau/11-thanh-toan-toi.png" width="150"> |
| 12-lich-hoc | <img src="screenshots/dot-12/truoc/12-lich-hoc-sang.png" width="150"> | <img src="screenshots/dot-12/sau/12-lich-hoc-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/12-lich-hoc-toi.png" width="150"> | <img src="screenshots/dot-12/sau/12-lich-hoc-toi.png" width="150"> |
| 13-phong-hoc-sanh | <img src="screenshots/dot-12/truoc/13-phong-hoc-sanh-sang.png" width="150"> | <img src="screenshots/dot-12/sau/13-phong-hoc-sanh-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/13-phong-hoc-sanh-toi.png" width="150"> | <img src="screenshots/dot-12/sau/13-phong-hoc-sanh-toi.png" width="150"> |
| 14-phong-hoc-video | <img src="screenshots/dot-12/truoc/14-phong-hoc-video-sang.png" width="150"> | <img src="screenshots/dot-12/sau/14-phong-hoc-video-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/14-phong-hoc-video-toi.png" width="150"> | <img src="screenshots/dot-12/sau/14-phong-hoc-video-toi.png" width="150"> |
| 14b-phong-hoc-chua-co-hinh | — | <img src="screenshots/dot-12/sau/14b-phong-hoc-chua-co-hinh-sang.png" width="150"> | — | <img src="screenshots/dot-12/sau/14b-phong-hoc-chua-co-hinh-toi.png" width="150"> |
| 15-phong-hoc-dong-ho-phan-hoi | <img src="screenshots/dot-12/truoc/15-phong-hoc-dong-ho-phan-hoi-sang.png" width="150"> | <img src="screenshots/dot-12/sau/15-phong-hoc-dong-ho-phan-hoi-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/15-phong-hoc-dong-ho-phan-hoi-toi.png" width="150"> | <img src="screenshots/dot-12/sau/15-phong-hoc-dong-ho-phan-hoi-toi.png" width="150"> |
| 15b-phong-hoc-giai-lao | <img src="screenshots/dot-12/truoc/15b-phong-hoc-giai-lao-sang.png" width="150"> | <img src="screenshots/dot-12/sau/15b-phong-hoc-giai-lao-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/15b-phong-hoc-giai-lao-toi.png" width="150"> | <img src="screenshots/dot-12/sau/15b-phong-hoc-giai-lao-toi.png" width="150"> |
| 16-phong-hoc-loi-giang | <img src="screenshots/dot-12/truoc/16-phong-hoc-loi-giang-sang.png" width="150"> | <img src="screenshots/dot-12/sau/16-phong-hoc-loi-giang-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/16-phong-hoc-loi-giang-toi.png" width="150"> | <img src="screenshots/dot-12/sau/16-phong-hoc-loi-giang-toi.png" width="150"> |
| 17-kiem-tra-nhanh | <img src="screenshots/dot-12/truoc/17-kiem-tra-nhanh-sang.png" width="150"> | <img src="screenshots/dot-12/sau/17-kiem-tra-nhanh-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/17-kiem-tra-nhanh-toi.png" width="150"> | <img src="screenshots/dot-12/sau/17-kiem-tra-nhanh-toi.png" width="150"> |
| 18-lop-nhom-luoi-video | <img src="screenshots/dot-12/truoc/18-lop-nhom-luoi-video-sang.png" width="150"> | <img src="screenshots/dot-12/sau/18-lop-nhom-luoi-video-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/18-lop-nhom-luoi-video-toi.png" width="150"> | <img src="screenshots/dot-12/sau/18-lop-nhom-luoi-video-toi.png" width="150"> |
| 19-tro-giang-danh-sach | <img src="screenshots/dot-12/truoc/19-tro-giang-danh-sach-sang.png" width="150"> | <img src="screenshots/dot-12/sau/19-tro-giang-danh-sach-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/19-tro-giang-danh-sach-toi.png" width="150"> | <img src="screenshots/dot-12/sau/19-tro-giang-danh-sach-toi.png" width="150"> |
| 20-tro-giang-hoi-thoai | <img src="screenshots/dot-12/truoc/20-tro-giang-hoi-thoai-sang.png" width="150"> | <img src="screenshots/dot-12/sau/20-tro-giang-hoi-thoai-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/20-tro-giang-hoi-thoai-toi.png" width="150"> | <img src="screenshots/dot-12/sau/20-tro-giang-hoi-thoai-toi.png" width="150"> |
| 21-chup-bai-goi-y | <img src="screenshots/dot-12/truoc/21-chup-bai-goi-y-sang.png" width="150"> | <img src="screenshots/dot-12/sau/21-chup-bai-goi-y-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/21-chup-bai-goi-y-toi.png" width="150"> | <img src="screenshots/dot-12/sau/21-chup-bai-goi-y-toi.png" width="150"> |
| 22-tap-trung | <img src="screenshots/dot-12/truoc/22-tap-trung-sang.png" width="150"> | <img src="screenshots/dot-12/sau/22-tap-trung-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/22-tap-trung-toi.png" width="150"> | <img src="screenshots/dot-12/sau/22-tap-trung-toi.png" width="150"> |
| 22a-tap-trung-vuon | — | <img src="screenshots/dot-12/sau/22a-tap-trung-vuon-sang.png" width="150"> | — | <img src="screenshots/dot-12/sau/22a-tap-trung-vuon-toi.png" width="150"> |
| 23-the-on | <img src="screenshots/dot-12/truoc/23-the-on-sang.png" width="150"> | <img src="screenshots/dot-12/sau/23-the-on-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/23-the-on-toi.png" width="150"> | <img src="screenshots/dot-12/sau/23-the-on-toi.png" width="150"> |
| 24-bai-on | <img src="screenshots/dot-12/truoc/24-bai-on-sang.png" width="150"> | <img src="screenshots/dot-12/sau/24-bai-on-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/24-bai-on-toi.png" width="150"> | <img src="screenshots/dot-12/sau/24-bai-on-toi.png" width="150"> |
| 25-tai-khoan | <img src="screenshots/dot-12/truoc/25-tai-khoan-sang.png" width="150"> | <img src="screenshots/dot-12/sau/25-tai-khoan-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/25-tai-khoan-toi.png" width="150"> | <img src="screenshots/dot-12/sau/25-tai-khoan-toi.png" width="150"> |
| 26-vi | <img src="screenshots/dot-12/truoc/26-vi-sang.png" width="150"> | <img src="screenshots/dot-12/sau/26-vi-sang.png" width="150"> | <img src="screenshots/dot-12/truoc/26-vi-toi.png" width="150"> | <img src="screenshots/dot-12/sau/26-vi-toi.png" width="150"> |


### Máy ảo (APK debug thật, stack demo local, `docs/screenshots/dot-12/may-ao/`)
"Trước" chụp đầu đợt (chỉ chế độ sáng), "sau" chụp cuối đợt ở cả hai chế độ (`adb shell cmd uimode night yes`). Học viên: `minhanh.nguyen`; gia sư: `lan.nguyen`. Tên file `hs-*` là học viên, `gs-*` là gia sư; vài màn đổi số thứ tự giữa hai lần chụp nên nằm ở hai dòng.

| Màn | Sáng — trước | Sáng — sau | Tối — sau |
|---|---|---|---|
| chung-01-dang-nhap | <img src="screenshots/dot-12/may-ao/chung-01-dang-nhap-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/chung-01-dang-nhap-sang-sau.png" width="150"> | — |
| gs-01-tong-quan | — | <img src="screenshots/dot-12/may-ao/gs-01-tong-quan-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-01-tong-quan-toi-sau.png" width="150"> |
| gs-01-trang-chu | <img src="screenshots/dot-12/may-ao/gs-01-trang-chu-sang-truoc.png" width="150"> | — | — |
| gs-02-tong-quan-cuon | — | <img src="screenshots/dot-12/may-ao/gs-02-tong-quan-cuon-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-02-tong-quan-cuon-toi-sau.png" width="150"> |
| gs-02-trang-chu-cuon | <img src="screenshots/dot-12/may-ao/gs-02-trang-chu-cuon-sang-truoc.png" width="150"> | — | — |
| gs-02b-tong-quan-cuon2 | — | <img src="screenshots/dot-12/may-ao/gs-02b-tong-quan-cuon2-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-02b-tong-quan-cuon2-toi-sau.png" width="150"> |
| gs-03-lich-day | <img src="screenshots/dot-12/may-ao/gs-03-lich-day-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-03-lich-day-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-03-lich-day-toi-sau.png" width="150"> |
| gs-04-tin-nhan | <img src="screenshots/dot-12/may-ao/gs-04-tin-nhan-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-04-tin-nhan-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-04-tin-nhan-toi-sau.png" width="150"> |
| gs-05-tai-khoan | <img src="screenshots/dot-12/may-ao/gs-05-tai-khoan-sang-truoc.png" width="150"> | — | — |
| gs-05-vi | — | <img src="screenshots/dot-12/may-ao/gs-05-vi-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-05-vi-toi-sau.png" width="150"> |
| gs-06-tai-khoan | — | <img src="screenshots/dot-12/may-ao/gs-06-tai-khoan-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-06-tai-khoan-toi-sau.png" width="150"> |
| gs-06-vi | <img src="screenshots/dot-12/may-ao/gs-06-vi-sang-truoc.png" width="150"> | — | — |
| gs-07-bai-tap-da-giao | — | <img src="screenshots/dot-12/may-ao/gs-07-bai-tap-da-giao-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-07-bai-tap-da-giao-toi-sau.png" width="150"> |
| gs-08-lop-nhom | — | <img src="screenshots/dot-12/may-ao/gs-08-lop-nhom-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-08-lop-nhom-toi-sau.png" width="150"> |
| gs-09-sanh-phong-hoc | — | <img src="screenshots/dot-12/may-ao/gs-09-sanh-phong-hoc-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-09-sanh-phong-hoc-toi-sau.png" width="150"> |
| gs-10-lop-nhom-trong-phong | — | <img src="screenshots/dot-12/may-ao/gs-10-lop-nhom-trong-phong-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-10-lop-nhom-trong-phong-toi-sau.png" width="150"> |
| gs-11-bang-trang | — | <img src="screenshots/dot-12/may-ao/gs-11-bang-trang-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-11-bang-trang-toi-sau.png" width="150"> |
| gs-12-cong-cu-lop | — | <img src="screenshots/dot-12/may-ao/gs-12-cong-cu-lop-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-12-cong-cu-lop-toi-sau.png" width="150"> |
| gs-13-roi-lop | — | <img src="screenshots/dot-12/may-ao/gs-13-roi-lop-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/gs-13-roi-lop-toi-sau.png" width="150"> |
| hs-01-trang-chu | <img src="screenshots/dot-12/may-ao/hs-01-trang-chu-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-01-trang-chu-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-01-trang-chu-toi-sau.png" width="150"> |
| hs-02-trang-chu-cuon | <img src="screenshots/dot-12/may-ao/hs-02-trang-chu-cuon-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-02-trang-chu-cuon-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-02-trang-chu-cuon-toi-sau.png" width="150"> |
| hs-03-trang-chu-cuon2 | <img src="screenshots/dot-12/may-ao/hs-03-trang-chu-cuon2-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-03-trang-chu-cuon2-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-03-trang-chu-cuon2-toi-sau.png" width="150"> |
| hs-04-lich-hoc | <img src="screenshots/dot-12/may-ao/hs-04-lich-hoc-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-04-lich-hoc-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-04-lich-hoc-toi-sau.png" width="150"> |
| hs-05-lich-hoc-da-xong | <img src="screenshots/dot-12/may-ao/hs-05-lich-hoc-da-xong-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-05-lich-hoc-da-xong-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-05-lich-hoc-da-xong-toi-sau.png" width="150"> |
| hs-06-chi-tiet-buoi-da-xong | <img src="screenshots/dot-12/may-ao/hs-06-chi-tiet-buoi-da-xong-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-06-chi-tiet-buoi-da-xong-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-06-chi-tiet-buoi-da-xong-toi-sau.png" width="150"> |
| hs-07-bai-on | <img src="screenshots/dot-12/may-ao/hs-07-bai-on-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-07-bai-on-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-07-bai-on-toi-sau.png" width="150"> |
| hs-08-tai-khoan | <img src="screenshots/dot-12/may-ao/hs-08-tai-khoan-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-08-tai-khoan-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-08-tai-khoan-toi-sau.png" width="150"> |
| hs-09-on-tap-danh-sach | <img src="screenshots/dot-12/may-ao/hs-09-on-tap-danh-sach-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-09-on-tap-danh-sach-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-09-on-tap-danh-sach-toi-sau.png" width="150"> |
| hs-09-the-on | <img src="screenshots/dot-12/may-ao/hs-09-the-on-sang-truoc.png" width="150"> | — | — |
| hs-10-the-on | <img src="screenshots/dot-12/may-ao/hs-10-the-on-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-10-the-on-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-10-the-on-toi-sau.png" width="150"> |
| hs-10b-the-on-mat-sau | — | <img src="screenshots/dot-12/may-ao/hs-10b-the-on-mat-sau-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-10b-the-on-mat-sau-toi-sau.png" width="150"> |
| hs-11-bai-on-quiz | <img src="screenshots/dot-12/may-ao/hs-11-bai-on-quiz-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-11-bai-on-quiz-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-11-bai-on-quiz-toi-sau.png" width="150"> |
| hs-12-tom-tat | <img src="screenshots/dot-12/may-ao/hs-12-tom-tat-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-12-tom-tat-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-12-tom-tat-toi-sau.png" width="150"> |
| hs-13-tap-trung | <img src="screenshots/dot-12/may-ao/hs-13-tap-trung-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-13-tap-trung-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-13-tap-trung-toi-sau.png" width="150"> |
| hs-14-tro-giang | <img src="screenshots/dot-12/may-ao/hs-14-tro-giang-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-14-tro-giang-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-14-tro-giang-toi-sau.png" width="150"> |
| hs-15-tro-giang-hoi-thoai | <img src="screenshots/dot-12/may-ao/hs-15-tro-giang-hoi-thoai-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-15-tro-giang-hoi-thoai-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-15-tro-giang-hoi-thoai-toi-sau.png" width="150"> |
| hs-16-ho-so-gia-su | <img src="screenshots/dot-12/may-ao/hs-16-ho-so-gia-su-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-16-ho-so-gia-su-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-16-ho-so-gia-su-toi-sau.png" width="150"> |
| hs-17-ho-so-gia-su-cuon | <img src="screenshots/dot-12/may-ao/hs-17-ho-so-gia-su-cuon-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-17-ho-so-gia-su-cuon-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-17-ho-so-gia-su-cuon-toi-sau.png" width="150"> |
| hs-18-dat-lich | <img src="screenshots/dot-12/may-ao/hs-18-dat-lich-sang-truoc.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-18-dat-lich-sang-sau.png" width="150"> | <img src="screenshots/dot-12/may-ao/hs-18-dat-lich-toi-sau.png" width="150"> |
| hs-19-lop-nhom-danh-sach | — | <img src="screenshots/dot-12/may-ao/hs-19-lop-nhom-danh-sach-sang-sau.png" width="150"> | — |

## 3. Kiểm tra chất lượng
| Hạng mục | Kết quả |
|---|---|
| Backend (`backend/scripts/test-in-docker.sh`) | Unit 2092/2092, Integration 1137/1137, AiEval 37/37 |
| Mobile `flutter analyze` | Không có lỗi |
| Mobile test (`scripts/test.sh`) | 1125 qua, 32 bỏ qua (là ảnh golden, chạy riêng) |
| Ảnh golden (`--tags screenshots`) | 332/332 qua |
| `chat_thread_controller_test` | Chờ theo điều kiện; qua trong mọi lần chạy toàn bộ của đợt |
| Web | `npm run lint` sạch; vitest 58 file, 650/650 |
| Review mã (tác tử `code-reviewer`) | Không có lỗi nghiêm trọng; các góp ý đã sửa ở `9f0192b`, `c65da4d` |
| CI PR nháp #43 | **Không chạy được** từ khoảng 13:31 UTC 12/12: GitHub từ chối khởi động mọi job ("recent account payments have failed or your spending limit needs to be increased"), job đỏ sau 2–5 giây, chưa chạy dòng mã nào. Lần xanh gần nhất: run 48954611848 trên `4198837` (giữa đợt). Các commit sau đó đã kiểm bằng toàn bộ test local ở bảng này. Cần chủ tài khoản kiểm tra mục Billing & plans trên GitHub |

## 4. Ghi chú trung thực
- **Lỗi hạ tầng máy dev:** Docker Desktop không bind mount được ổ C (`mkdir /run/desktop/mnt/host/c: file exists`). Đã thêm `demo-local.sh --whisper-volume` (chép model Whisper vào volume qua `tar` + stdin, `chmod` cho người dùng `app`) và `test-in-docker.sh` đưa mã nguồn qua stdin. Không ảnh hưởng máy khác.
- **Một lần sửa sai rồi sửa lại:** bản đầu của thanh "Mức hiểu bài" (`df08a29`) bọc nhãn trong `Flexible` làm "67%" lệch vào giữa và tràn 52px ở 360dp chữ 1.3 (test bố cục treo sau lỗi). Phát hiện khi soát ảnh golden, sửa ở `f955a7a`. Ảnh máy ảo `gs-10`/`gs-12` chụp bằng bản `df08a29` nên còn thanh rỗng bên trái chữ "Chưa có tín hiệu"; bản hiện tại không vẽ thanh khi chưa có tín hiệu.
- Buổi 1-1 "sắp diễn ra" trong seed là của gia sư `huy.bui`, nên trang chủ gia sư Lan không có buổi trong giờ tới — đúng dữ liệu, không phải lỗi.
- Ví gia sư: một yêu cầu rút sinh 2 dòng (−200.000 ở "Dùng được", +200.000 ở "Chờ rút"), đúng sổ kép nhưng có thể khó hiểu với người xem; chưa đổi cách hiển thị.
- Công thức hiển thị dạng khối dài hơn màn hình (ví dụ thế số vào công thức nghiệm) cuộn ngang, nên mép phải trông như bị cắt; chưa thu nhỏ cho vừa.
- Giữ nguyên có chủ ý: tiêu đề "(bài ôn mẫu)" (kịch bản demo dựa vào), email dài xuống dòng ở Tài khoản, chân dung vẽ tay chọn kiểu tóc theo băm tên (tên nam có thể ra tóc búi).
- **Chưa thử trên điện thoại thật.**

## 5. Bàn giao
- APK debug (đã kiểm chuỗi địa chỉ trong `kernel_blob.bin`):
  - `C:\DoAn\GiaSuViet-test.apk` → `http://192.168.1.7:5081` (IP Wi-Fi hiện tại; điện thoại cần chạy cùng mạng và stack bật `--lan`).
  - `C:\DoAn\GiaSuViet-emulator.apk` → `http://10.0.2.2:5081`.
- Không có migration mới. PR nháp #43 không merge; CI đang bị GitHub chặn vì thanh toán (mục 3).
- Đợt 13 chạy tiếp ngay sau đợt này nên stack demo được giữ để dùng; lệnh `infra/scripts/demo-local.sh --down` sẽ chạy ở cuối Đợt 13.
