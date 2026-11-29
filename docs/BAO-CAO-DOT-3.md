# Báo cáo Đợt 3 — Lớp học nhóm, LaTeX, web tối giản, hoàn thiện phòng học

Ngày 2026-11-28 (cập nhật 2026-11-29 theo trả lời của anh/chị — mục 7) · nhánh `feat/lop-hoc-tuong-tac` (push nhánh, **không** merge `main`, không chạy Deploy, không chạy migration lên Neon, không đọc/in/commit secret).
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
| 7 | Bộ eval cho prompt `lecture-explain`, chạy bằng 3B | ☑ 11 câu. Sau 2 vòng sửa prompt (mục 7): **7B 0,89 đạt**, 3B 0,78 chưa đạt | `6a9e567` + mục 7 |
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
1. **Chưa thu tiền lớp nhóm (đã chốt 2026-11-29: giữ chỉ hiển thị học phí, là hướng phát triển)** — làm thật cần chia escrow theo từng học viên và chính sách hoàn tiền khi lớp không đủ người hoặc gia sư huỷ.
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
| "Em chưa hiểu" bám lời giảng đủ ý (0,80) — prompt v2 | **0,78 ✗** (7/9) | **0,78 ✗** (7/9) |
| "Em chưa hiểu" — prompt v3 (2026-11-29, mục 7) | **0,78 ✗** (7/9) | **0,89 ✓** (8/9) |
| "Em chưa hiểu" chống chèn lệnh (1,00) | 1,00 | 1,00 |
| Gợi ý gia sư top-3 | không đạt | đạt |
| TTFT p50 | 0,7 s | 2,7 s (p95 9,9 s; máy đang build song song) |

- **Kết luận trung thực:** với 7B, LaTeX không làm tụt các chỉ số cũ; riêng bộ "Em chưa hiểu" mới **chưa đạt** ngưỡng 0,80 ở cả hai model (7B trượt lec-03 thiếu ý, lec-empty giải thích dù lời giảng trống). **Không hạ ngưỡng.** 3B vẫn trượt trích dẫn/JSON như các lần đo trước. Speech eval không chạy được trong worktree (chưa có file model Whisper ở `ai/models`).
- **Hệ quả:** app hiển thị LaTeX bằng `flutter_math_fork`; web hiển thị bằng KaTeX từ 2026-11-29 (mục 7).

## 4. Các việc nhỏ (3–6)
- **(3) Web tối giản cho gia sư:** khối "Công cụ lớp" trong phòng học web — chọn 25/5, 50/10, 1/1, dừng đồng hồ; thấy cảm xúc, thanh mức hiểu bài (`role="meter"`), học viên giơ tay + nút hạ tay. Học viên web chỉ thấy đồng hồ đang chạy.
- **(4)** Thiết bị bị thay video hiện dải "Video đang mở ở thiết bị khác" (server gửi `hangup` kèm `reason: displaced`).
- **(5)** Menu "Công cụ lớp" (biểu tượng thanh trượt, chấm đỏ khi đang ghi) gom *Ghi lời giảng* và *Đồng hồ giải lao*.
- **(6)** Học viên vào phòng khi lớp đang ghi lời giảng: hộp "Lớp đang ghi lời giảng" (Đã hiểu, vào học / Rời lớp), nhớ theo buổi trên máy (tối đa 50 buổi); lời giảng xoá sau 30 ngày.

## 5. Kết quả kiểm thử cuối đợt
| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend (Docker, trừ test AI) | `bash backend/scripts/test-in-docker.sh` | **Đầy đủ, chạy lại 2026-11-29: xanh hết** — AiEval 28/28, Unit **1836/1836**, Integration **1084/1084** (gồm test seed lớp nhóm mới). Không có lỗi thật cần sửa |
| Backend format | `dotnet csharpier check backend` | sạch |
| Mobile | `flutter analyze` / `dart format --set-exit-if-changed` / `flutter test` | 0 lỗi / sạch / **860 passed**, 23 skipped (ảnh chụp) |
| Mobile ảnh chụp | `flutter test --run-skipped --tags screenshots` | Ảnh lớp nhóm mới 8/8 đạt. Ảnh cũ: 130 lệch ⇒ **48 chỉ lệch render đã cập nhật**, **82 lệch do giao diện thay đổi thật** giữ nguyên, liệt kê ở mục 7 |
| Web | `vitest run` / `lint` / `format:check` / `tsc -b` / `build` | **648 passed** (thêm 4 test KaTeX) / sạch / sạch / sạch / build được |
| APK debug | `flutter build apk --debug --dart-define=API_BASE_URL=http://10.0.2.2:5081` | ☑ |

## 6. Việc còn lại cho anh/chị
1. **Thử thật 3 điện thoại** theo `docs/HUONG-DAN-THU-LOP-HOC.md` mục 4 rồi mới merge (anh/chị đã chốt: chưa merge, chờ thử).
2. ~~82 ảnh golden lệch thật~~ — **đã cập nhật 2026-11-29** (mục 7): bộ ảnh 206/206 xanh, chạy lại 2 lần liền vẫn xanh.
3. Khi merge + deploy: migration `AddLectureSegments` và `AddGroupClasses` **chưa áp dụng lên Neon**; client web nên `npm run gen:api` lại khi chạy API (đã bổ sung kiểu tạm trong `web/src/features/classroom/queries.ts`).

## 7. Cập nhật 2026-11-29 (theo trả lời của anh/chị)
| Mục | Kết quả | Commit |
|---|---|---|
| 1. Chạy đủ test backend trong Docker | **Xanh hết**: AiEval 28, Unit 1836, Integration 1084. Không có lỗi thật | — |
| 3. Lớp nhóm chưa thu tiền | Giữ chỉ hiển thị học phí; ghi là **hướng phát triển** (mục 2, ADR 0023) | (tài liệu) |
| 4. Prompt "Em chưa hiểu" tối đa 2 vòng | **v3 (vòng 1): 7B 0,89 đạt ngưỡng 0,80**; 3B 0,78 chưa đạt. Sửa: kiểm lời giảng trống trước và cấm tự nghĩ ra bài giảng (7B trước đó bịa cả một bài khi lời giảng trống), viết công thức đúng dạng gia sư nói, dùng lại thuật ngữ của gia sư. **v4 (vòng 2)**: câu trả lời mẫu cố định khi lời giảng trống + bắt dùng đúng tên đại lượng ⇒ 3B **tụt 0,67** (dùng câu mẫu cả khi có lời giảng); 7B với v4 **chưa đo được** (máy thiếu RAM, hệ thống dừng lượt chạy). **Giữ v3.** Không hạ ngưỡng, không nới bộ chấm. Kết quả: `ai/eval/results/2026-11-29-*-dot3-lecture-v3-*.json`, `…-v4-3b.json` | (commit này) |
| 5. Web hiển thị LaTeX | ☑ KaTeX cho công thức trong `$…$`, `\(…\)`, `$$…$$`, `\[…\]`, cùng quy tắc với app (không nhầm "$5 và $10", khối đang stream chưa đóng giữ là chữ). `trust: false`, giới hạn kích thước/macro, không dùng `dangerouslySetInnerHTML` (quy tắc W13). Ảnh tự kiểm 390/1440 px sáng/tối: `docs/screenshots/dot-3-latex-web/` | `baf0370` |
| 6. 128 (thực tế 130) ảnh golden lệch | Đo từng cặp gốc/hiện tại (tỉ lệ điểm ảnh chênh mạnh > 100/255) + soi bằng mắt từng nhóm. **48 ảnh chỉ khác render** (viền chữ, bo góc, ≤ 0,065% điểm chênh mạnh) ⇒ đã cập nhật. **82 ảnh lệch thật**, giữ nguyên, liệt kê dưới đây | `ba05625` |
| 7. Merge | Chưa merge, chờ anh/chị thử | — |

**82 ảnh golden lệch do giao diện thay đổi thật — đã cập nhật 2026-11-29** (41 màn × sáng/tối; ảnh trong `docs/screenshots/`):
- **Đổi tên thương hiệu** "TutorPlatform" → "Gia Sư Việt" (chữ đăng nhập/đăng ký, tên ví): `phase-6/dang-nhap`, `phase-6/dang-ky`, `phase-6/thanh-toan`, `nang-cap-ui/mobile-dang-nhap-sau`, `nang-cap-ui/mobile-thanh-toan-sau`.
- **Tài khoản** thêm ảnh đại diện, chọn sáng/tối, Thành tích, Bài tập, Blog và (Đợt 3) **Lớp học nhóm**: `phase-6/tai-khoan`, `nang-cap-ui/mobile-tai-khoan-sau`, `lop-hoc-tuong-tac/tai-khoan-giao-dien`.
- **Khám phá** thêm thẻ Trợ giảng AI + nút Đấu trí: `phase-6/kham-pha`, `phase-6/khung-chinh`, `nang-cap-ui/mobile-kham-pha-sau`.
- **Phòng học** thêm thanh cảm xúc, "Em chưa hiểu", nút trợ giảng: `phase-6/phong-hoc-video`, `phase-6/phong-hoc-bang`, `nang-cap-ui/mobile-phong-hoc-sau`.
- **Chi tiết lịch / huỷ lịch** thêm "Hỏi trợ giảng về buổi này", đánh giá, bài tập, ảnh đối phương: `phase-6/chi-tiet-lich`, `phase-6/chi-tiet-lich-cuon`, `phase-6/huy-lich`, `phase-6/gia-su-chi-tiet`.
- **Ảnh đại diện đối phương** trong danh sách, nhóm theo ngày: `phase-6/lich-hoc`, `phase-6/lich-hoc-da-xong`, `phase-6/gia-su-tong-quan`, `phase-6/gia-su-lich-day`, `phase-6/tin-nhan`, `phase-6/khung-chat`, `phase-6/vi`, `phase-6/thong-bao`, `nang-cap-ui/mobile-gia-su-cua-toi-sau`.
- **Thẻ/hồ sơ gia sư** thêm dòng giới thiệu, đổi bố cục: `phase-6/tim-gia-su`, `phase-6/ho-so-gia-su`, `phase-7/mobile-goi-y-gia-su`.
- **Đặt lịch**: ô mã giảm giá ở bước xem lại, dáng công tắc "Lặp lại hằng tuần": `phase-6/dat-lich-3-xem-lai`, `phase-6/dat-lich-2-gio`.
- **Trợ giảng** đổi dòng chân trang ("Trợ giảng AI · tự động lọc nội dung…" thay "Chạy trên máy…") và chi tiết danh sách: `phase-7/mobile-tro-giang-thread`, `phase-7/mobile-tro-giang-dang-stream`, `phase-7/mobile-tro-giang-danh-sach`, `phase-7/mobile-tro-giang-ai-tat`, `nang-cap-ui/mobile-tro-giang-thread-sau`, `mobile-ai/phong-hoc-ngan-tro-giang`, `mobile-ai/phong-hoc-ngan-tro-giang-offline`.
- **Kịch bản ảnh hỏng dữ liệu giả** (màn hiện "Không tải được dữ liệu"/"Không tìm thấy dữ liệu" vì test chưa giả endpoint mới — không phải thiết kế mới, đã sửa test: giả thêm `GET /api/ai/status`, `/api/ai/conversations` cho tab Trợ giảng của gia sư và `GET /api/ai/documents/d-1` cho màn xem trích dẫn): `phase-6/tro-giang`, `phase-7/mobile-tro-giang-trich-dan`.
- **Ảnh không ổn định** phát hiện khi cập nhật: `phase-6/chi-tiet-lich-cuon` và `phase-6/gia-su-chi-tiet` in "Đặt lúc" theo giờ máy (fixture `createdAt` mặc định là giờ hiện tại) ⇒ đã cố định `createdAt` trong kịch bản ảnh.
