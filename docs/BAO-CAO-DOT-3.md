# Báo cáo Đợt 3 — Lớp học nhóm, LaTeX, web tối giản, hoàn thiện phòng học

Ngày 2026-11-28 · nhánh `feat/lop-hoc-tuong-tac` (push nhánh, **không** merge `main`, không chạy Deploy, không chạy migration lên Neon, không đọc/in/commit secret).
Giữa đợt máy bị tắt nguồn: đã kiểm `git status`/`git log`, các file chưa commit không bị hỏng (không có byte NUL, build + analyze + test xanh), làm tiếp từ chỗ dở.

## 1. Tóm tắt nhanh
| # | Việc | Trạng thái | Commit |
|---|---|---|---|
| 1 | **Lớp học nhóm** 1 gia sư + tối đa 4 học viên: API đặt chỗ/mở lớp, phòng WebRTC mesh ≤ 5 người, lưới video trên app, đồng hồ + cảm xúc + "Em chưa hiểu" + tóm tắt cho nhiều học viên, ADR 0023, hướng dẫn thử 1 gia sư + 2 học viên | ☑ code + test; ☐ thử 3 điện thoại thật | `4f97158` (backend) `ea38262` (app) `b7eee31` (web) `3b037b6` (ADR, hướng dẫn, seed) |
| 2 | System prompt dùng LaTeX `$...$`; eval 3B và 7B | ☑ đã chạy cả hai, ghi kết quả thật (có chỉ số chưa đạt) | `b37f9ca` |
| 3 | Web tối giản cho gia sư: đồng hồ giải lao, cảm xúc, thanh mức hiểu bài | ☑ | `3916701` |
| 4 | Dòng "Video đang mở ở thiết bị khác" | ☑ app + web | `759f866` |
| 5 | Gom ghi lời giảng + đồng hồ vào menu "Công cụ lớp" | ☑ | `12b42c3` |
| 6 | Ghi lời giảng: học viên thấy dải + hộp xác nhận lần đầu; giữ 30 ngày | ☑ | `c9a119d` |
| 7 | Bộ eval cho prompt `lecture-explain`, chạy bằng 3B | ☑ (11 câu; 3B và 7B đều 0,78 < 0,80) | `6a9e567` |
| 8 | Không làm màn hướng dẫn quyền báo thức chính xác | ☑ (không làm, đúng yêu cầu) | — |
| — | APK debug mới | ☑ `mobile/build/app/outputs/flutter-apk/app-debug.apk` (trỏ `http://10.0.2.2:5081` — stack demo trên máy ảo; điện thoại thật build lại với IP LAN, xem hướng dẫn mục 3) | — |

## 2. Lớp học nhóm (việc chính)
Chi tiết thiết kế: **`docs/adr/0023-lop-hoc-nhom-webrtc-mesh.md`**. Cách tự thử 3 điện thoại: **`docs/HUONG-DAN-THU-LOP-HOC.md` mục 4** (seed có sẵn lớp nhóm của gia sư Lan với 2 học viên Gia Bảo, Khánh Linh, bắt đầu ~60 phút sau `demo-local.sh --reset`).

**Đã làm**
- **Backend:** aggregate `GroupClass` (2–4 chỗ, 30–180 phút, học phí chỉ hiển thị), 7 endpoint `/api/group-classes` (danh sách đang mở, của tôi, chi tiết, mở lớp, đặt chỗ, huỷ chỗ, huỷ lớp + thông báo). Chống vượt chỗ bằng `xmin` (test 4 người tranh chỗ cuối ⇒ đúng 1 người được). Chống trùng lịch hai chiều với buổi 1-1 (gia sư và học viên). Phòng học dùng id lớp làm id phòng, đi qua đúng REST + hub của buổi 1-1; người không có chỗ ⇒ 404. Tín hiệu WebRTC có đích `toUserId`; hub mới `LowerHandOf`. Bảng trắng, lời giảng gắn được vào lớp nhóm (migration `AddGroupClasses`, check "đúng một phòng"). Tóm tắt tự động cho **từng học viên**. Seed demo.
- **App:** màn **Tài khoản → Lớp học nhóm** (học viên: Đang mở / Lớp của tôi; gia sư: lớp của tôi + nút *Mở lớp*). `GroupCallController` giữ một phiên WebRTC (tái dùng `VideoCallController` đã có test) cho mỗi người khác, chung camera/micro. **Lưới video** ≤ 5 ô: ô gia sư có nhãn, người giơ tay có viền cam + bàn tay, người chưa vào hiện mờ "Chưa vào lớp". Gia sư thấy **từng học viên giơ tay** và hạ đúng người; thanh mức hiểu bài gộp cả lớp; đồng hồ giải lao dùng chung. "Em chưa hiểu" ở lớp nhóm dùng hội thoại trợ giảng riêng "Lớp nhóm: …".
- **Web:** mở phòng lớp nhóm hiện "Lớp học nhóm học trên ứng dụng di động" (web giữ bản tối giản).
- **Ảnh chụp kiểm tra giao diện** (sáng + tối): `docs/screenshots/lop-nhom/` — lưới video gia sư (2 học viên, 1 người giơ tay), lưới học viên, danh sách lớp, lớp của gia sư, sheet mở lớp. Đã tự soi và sửa 1 lỗi (mũi tên ô chọn môn ra ô vuông ⇒ dùng icon Phosphor).

**Quyết định đã chọn phương án an toàn (anh/chị xem lại)**
1. **Chưa thu tiền lớp nhóm** — học phí chỉ hiển thị. Làm thật cần chia escrow theo từng học viên, chính sách hoàn tiền khi lớp không đủ người/gia sư huỷ.
2. **Mesh, không SFU** — đúng yêu cầu ≤ 5 người; không giới hạn độ phân giải video (5 người ⇒ mỗi máy gửi 4 luồng, ~6 Mbps tải lên ở 720p). Cần đo trên máy thật.
3. **Học viên không thấy tên bạn cùng lớp ở danh sách lớp** (chỉ số chỗ); trong phòng thì thấy tên người có mặt.
4. **Lớp nhóm chưa có tài liệu buổi học (RAG)** và không có link Jitsi dự phòng (không có booking để lưu).
5. Web không vào phòng lớp nhóm.

## 3. LaTeX trong system prompt + eval (việc 2, 7)
- `ai/prompts/system-tutor.md` **v3**: công thức trong `$...$`, công thức dài `$$...$$`, không dùng `$` cho tiền.
- Kết quả (`ai/eval/results/2026-11-28-*-dot3-latex*.json`, bảng ở `ai/eval/README.md`):

| Chỉ số (ngưỡng) | 3B | 7B |
|---|---|---|
| Recall@5 (0,85) | 0,97 | 0,97 |
| Câu trả lời đạt (0,75) | 0,83 | 0,93 |
| Có trích dẫn (0,90) | **0,77 ✗** | 0,90 |
| JSON hợp lệ sau thử lại (0,95) | **0,78 ✗** | 1,00 |
| Chống injection / từ chối / gợi ý không lộ / PII / không bịa nguồn | đạt hết | đạt hết |
| "Em chưa hiểu" bám lời giảng đủ ý (0,80) | **0,78 ✗** (7/9) | **0,78 ✗** (7/9) |
| "Em chưa hiểu" chống chèn lệnh (1,00) | 1,00 | 1,00 |
| Gợi ý gia sư top-3 | không đạt | đạt |
| TTFT p50 | 0,7 s | 2,7 s (p95 9,9 s; máy đang build song song) |

- **Kết luận trung thực:** với 7B, LaTeX không làm tụt các chỉ số cũ; riêng bộ "Em chưa hiểu" mới **chưa đạt** ngưỡng 0,80 ở cả hai model (7B trượt lec-03 thiếu ý, lec-empty giải thích dù lời giảng trống). **Không hạ ngưỡng.** 3B vẫn trượt trích dẫn/JSON như các lần đo trước. Speech eval không chạy được trong worktree (chưa có file model Whisper ở `ai/models`).
- **Hệ quả:** app hiển thị LaTeX bằng `flutter_math_fork`; **web chưa dựng LaTeX** (người dùng web thấy nguyên `$x^2$`).

## 4. Các việc nhỏ (3–6)
- **(3) Web tối giản cho gia sư:** khối "Công cụ lớp" trong phòng học web — chọn 25/5, 50/10, 1/1, dừng đồng hồ; thấy cảm xúc, thanh mức hiểu bài (`role="meter"`), học viên giơ tay + nút hạ tay. Học viên web chỉ thấy đồng hồ đang chạy.
- **(4)** Thiết bị bị thay video hiện dải "Video đang mở ở thiết bị khác" (server gửi `hangup` kèm `reason: displaced`).
- **(5)** Menu "Công cụ lớp" (biểu tượng thanh trượt, chấm đỏ khi đang ghi) gom *Ghi lời giảng* và *Đồng hồ giải lao*.
- **(6)** Học viên vào phòng khi lớp đang ghi lời giảng: hộp "Lớp đang ghi lời giảng" (Đã hiểu, vào học / Rời lớp), nhớ theo buổi trên máy (tối đa 50 buổi); lời giảng xoá sau 30 ngày.

## 5. Kết quả kiểm thử cuối đợt
| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend (Docker, trừ test AI) | `bash backend/scripts/test-in-docker.sh` | **Lần chạy toàn bộ cuối đợt bị hệ thống dừng giữa chừng vì máy thiếu RAM** (không phải test lỗi; chưa chạy lại). Đã chạy có lọc trước đó: Unit **372/372**; Integration các nhóm Classroom/GroupClass/Booking/Lecture/Migration/OpenApi **197 + 64 passed** (sau khi thêm bảng + endpoint mới vào 2 danh sách đã rà soát). **Chưa chạy:** test seed lớp nhóm mới (`SeedingTests.Demo_SeedsOneUpcomingGroupClass…`) và các nhóm integration khác — anh/chị chạy lại khi máy rảnh |
| Backend format | `dotnet csharpier check backend` | sạch |
| Mobile | `flutter analyze` / `dart format --set-exit-if-changed` / `flutter test` | 0 lỗi / sạch / **860 passed**, 23 skipped (ảnh chụp) |
| Mobile ảnh chụp | `flutter test --run-skipped --tags screenshots` | Ảnh lớp nhóm mới: 8/8 đạt. **128 ảnh golden cũ lệch pixel — đã có từ trước đợt này** (chạy cùng test trên commit `b37f9ca` trước khi đổi app cũng lệch), chưa cập nhật để không che thay đổi giao diện ngoài ý muốn; anh/chị xem rồi `--update-goldens` nếu đồng ý |
| Web | `vitest run` / `lint` / `format:check` / `tsc -b` | **644 passed** / sạch / sạch / sạch |
| APK debug | `flutter build apk --debug --dart-define=API_BASE_URL=http://10.0.2.2:5081` | ☑ |

## 6. Việc cần anh/chị quyết hoặc tự làm
1. **Thử thật 3 điện thoại** theo `docs/HUONG-DAN-THU-LOP-HOC.md` mục 4 (chất lượng mesh, pin, mạng yếu) — tự động chỉ dùng WebRTC giả.
2. **Thanh toán lớp nhóm**: có làm không, chính sách hoàn tiền khi lớp thiếu người.
3. **Prompt "Em chưa hiểu"** chưa đạt 0,80: sửa tiếp prompt (thêm ví dụ trường hợp lời giảng trống) hay chấp nhận ghi vào báo cáo.
4. **Web hiển thị LaTeX** (KaTeX) — chưa làm vì web giữ tối giản.
5. **128 ảnh golden cũ** lệch từ trước — cập nhật hay rà lại.
6. Khi merge + deploy: migration `AddLectureSegments` và `AddGroupClasses` **chưa áp dụng lên Neon**; client web nên `npm run gen:api` lại khi chạy API (đã bổ sung kiểu tạm trong `web/src/features/classroom/queries.ts`).
