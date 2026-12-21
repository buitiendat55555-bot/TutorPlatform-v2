# Báo cáo Đợt 9 — Kiểm tra toàn bộ hệ thống

Nhánh `feat/lop-hoc-tuong-tac` (2026-12-06). Không merge/push `main`, không deploy, không đụng Neon/Render/Cloudflare
(bản cloud chỉ gọi thử HTTP GET công khai). Danh sách lỗi đầy đủ (mức độ, file:dòng, cách tái hiện): `docs/KIEM-TRA-TOAN-BO.md`.

## 1. Tóm tắt
- `/security-review`: **không có lỗ hổng mức cao/trung bình** (ngưỡng tin cậy ≥ 8/10); 6 ghi chú phòng thủ, trong đó 1 thực
  chất là lỗi nghiệp vụ trung bình (huỷ chỗ khi đang trong phòng ⇒ lớp nhóm vượt sức chứa) — đã sửa.
- `/code-review high` trên toàn bộ diff nhánh: 6 lỗi "important" + 2 "nit" — **đã sửa cả 8**, mỗi lỗi có test.
- Tổng cộng 18 mục: 0 nghiêm trọng, 6 trung bình (đã sửa), 12 nhỏ (5 đã sửa, 7 ghi lại có lý do).
- Bản `main` trên cloud: chỉ 2 mục nhỏ có ở `main` (test chập chờn — đã sửa trên nhánh; khởi động lạnh Render 51 s — không
  thuộc mã). Không có lỗi nào đang ảnh hưởng bản demo thật; không có việc nào cần đụng production/Neon.

## 2. Lỗi đã sửa (commit)
| Commit | Lỗi | Test |
|---|---|---|
| `46a4bb1` | Huỷ chỗ lớp nhóm khi đang trong phòng ⇒ 409 (chặn phòng có 5 học viên) | `Leave_WhileInRoom_Is409_…` |
| `33498b1` | Tự tóm tắt bị ca lỗi chặn (duyệt hết ứng viên, tối đa 4 lần thử/lượt, lùi 30 phút); bài ôn lấy đúng tóm tắt của buổi (lịch định kỳ, lớp trùng tên) | `AutoSummary_FailingEarlierSessions_…`, `Recurring_ReviewOfWeek1_…` |
| `a25f571` | Kiểm tra nhanh lưu lỗi không để lại lượt ẩn + hoàn hạn mức; trả lời quiz có giới hạn tần suất riêng | `Store_Abort_…`, `RateLimit_ReactionsDoNotConsumeLiveQuizAnswers` |
| `fe097d4` | Đặt chỗ lớp nhóm khoá lịch gia sư → học viên như đặt lịch 1-1 (không trùng hai lớp cùng giờ) | `Enroll_TwoOverlappingClasses_Concurrently_OnlyOneSucceeds` |
| `6294e37` | Bài ôn nền sập vẫn báo lỗi (lưu thông báo trong scope DI mới) | `UnexpectedCrash_JobFailed_…` |
| `2d2a08b` | App: `setPeers` tuần tự (2 người rời cùng lúc không làm hỏng phiên video); widget chỉ mở route lịch học | widget test (đỏ với mã cũ), `widgetRouteOf` |

Không có migration mới. Giới hạn còn lại của mục bài ôn lớp nhóm trùng tên (cần cột phòng trên `StudyItem` ⇒ migration + áp
Neon) được ghi ở `KIEM-TRA-TOAN-BO.md` mục 4.

## 3. Kiểm thử sau khi sửa
| Phần | Kết quả |
|---|---|
| Backend Release build `-warnaserror` | thành công |
| Unit | **2050/2050** |
| Integration | **1130/1130** |
| AiEval (không cần Ollama) | 37/37 |
| Mobile `flutter analyze` | không lỗi |
| Mobile test (`scripts/test.sh`) | **975** đạt (+29 ảnh golden chạy riêng) |
| Ảnh golden | **268/268** |
| Web lint + `tsc` + test | xanh, **648/648** |

APK (debug): `C:\DoAn\GiaSuViet-test.apk` → `http://192.168.1.5:5081`; `C:\DoAn\GiaSuViet-emulator.apk` → `http://10.0.2.2:5081`.
Stack demo local đã dừng (`demo-local.sh --down`, dữ liệu giữ trong volume).

## 4. Chưa làm / cần người dùng
- Chưa thử trên điện thoại thật (lớp nhóm nhiều máy, widget, bài ôn nền với model thật qua giao diện).
- Bài rà chỉ đọc diff của nhánh; mã chỉ có trên `main` không đọc lại từng dòng lần này.
- Các mục "Ghi lại" ở `KIEM-TRA-TOAN-BO.md` (#12–#17) — không ảnh hưởng demo, có thể làm sau khi gộp `main`.
- PR nháp #43 vẫn để nháp, không merge.
