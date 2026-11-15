# Nâng cấp giao diện mobile (Flutter)

Tài liệu làm việc, cập nhật dần trong đợt nâng cấp. Chuẩn áp dụng: skill `ui-design-system` (token, font bundle offline, Phosphor, danh sách CẤM, 4 trạng thái) và `docs/design/web-screens.md` (để mobile khớp web). Skill `ui-ux-pro-max` chỉ dùng để rà soát truy cập/trạng thái/chuyển động, không đổi bản sắc.

## Cách chụp ảnh (nói thẳng)

- **Ảnh trong `docs/screenshots/nang-cap-ui/` là ảnh golden từ widget test, không phải ảnh emulator.** Máy dev chặn `flutter_tester.exe` (Smart App Control) và emulator Pixel_8 không boot được, nên toàn bộ `flutter analyze`, `flutter test`, chụp ảnh chạy trong container `ghcr.io/cirruslabs/flutter:stable` với Flutter 3.47.9 clone vào `/fl` (xem `docs/HUONG-DAN-CHAY.md`, mục xử lý sự cố).
- Test chụp: `mobile/test/screenshots/ui_upgrade_screenshots_test.dart` (tag `screenshots`, bị bỏ qua trong `flutter test` thường), khung 390×844 @3x, có nạp font thật (Be Vietnam Pro, Lora, Phosphor), sáng + tối. Tên file `mobile-<man>-<sang|toi>-<truoc|sau>.png`; giai đoạn chọn bằng `--dart-define=SHOT_STAGE=truoc|sau`.
- Lệnh (trong container, thư mục `/work` là bản sao `mobile/`):
  ```bash
  /fl/bin/flutter test --run-skipped --tags screenshots --update-goldens \
    --dart-define=SHOT_STAGE=truoc test/screenshots/ui_upgrade_screenshots_test.dart
  ```
  rồi `docker cp` thư mục `/docs/screenshots/nang-cap-ui` về repo.
- Giới hạn của ảnh golden: không có thanh trạng thái hệ thống, không có bàn phím, WebView/VNPay và video WebRTC là khung giữ chỗ; chuyển động không thấy được (test tắt animation).

Màn đã chụp (15 màn × sáng/tối): đăng nhập, khám phá, tìm gia sư, hồ sơ gia sư, đặt lịch (bước chọn giờ), thanh toán, kết quả thanh toán, lịch học, ví, thông báo, chat, phòng học (video), trợ giảng (thread, tài liệu, ôn tập).

## Tự chấm bản "trước" theo danh sách CẤM và chữ ký component

Điểm tốt đã có từ giai đoạn 6–7: token màu đặt tay (không tím Material), Lora cho tiêu đề, Be Vietnam Pro cho thân, Phosphor regular, thẻ viền 1px không bóng, ô ngày kiểu trang lịch ở Lịch học, thẻ ví có vạch trên `primary`, trợ giảng kiểu sổ ghi chép có trích dẫn `[1]`, nhãn "Chạy trên máy · không gửi dữ liệu ra ngoài", haptic nhẹ khi đặt lịch/thanh toán đã có.

Điểm chưa đạt (sẽ sửa, theo thứ tự tác động):

| # | Màn / component | Vấn đề | Hướng sửa |
|---|---|---|---|
| 1 | Thẻ gia sư | Giá/giờ nhỏ, nằm lẫn dòng địa điểm; thiếu đoạn giới thiệu; thẻ đọc như danh sách kỹ thuật, chưa phải "chữ ký" | Giá `tabular-nums` cỡ lớn góc phải cạnh tên; bio 2 dòng; ảnh 72px bo 16; chip môn; dòng hình thức/khu vực cuối |
| 2 | Tìm gia sư | Thanh tìm + nút lọc cao bằng nhau nhưng nút lọc rộng; số kết quả lạc lõng | Dòng kết quả có nhãn sắp xếp/bộ lọc đang bật; khoảng cách theo nhịp 8/16/24 |
| 3 | Hồ sơ gia sư | AppBar trống để lại khoảng trắng lớn phía trên; nút "Nhắn tin" to như CTA chính (vi phạm "một nút chính mỗi vùng"); các mục cách đều, thiếu nhịp | Khối đầu: ảnh 96, tên serif 28, dòng phụ "Gia sư Toán · Quận 1"; "Nhắn tin" thành nút phụ nhỏ cạnh tên; lịch rảnh dạng lưới ngày |
| 4 | Ví | Mỗi giao dịch 5 dòng (ngày, mô tả, tài khoản+link, nhãn+tiền, số dư sau) quá cao, số tiền không thẳng cột | Gọn 3 dòng: mô tả + tiền (căn phải, tabular); ngày · tài khoản · nhãn; số dư sau |
| 5 | Đăng nhập | Nút "Đăng nhập" không full-width (khác web), wordmark dùng font thân | Nút full-width, wordmark serif |
| 6 | Thanh điều hướng | Cần kiểm chữ 1,3× ở 360dp không cắt nhãn | Thêm widget test 360×780 + textScale 1,3 |
| 7 | Chuyển động | Chuyển trang dùng mặc định Android (zoom), không tôn trọng "giảm chuyển động" | `pageTransitionsTheme` fade-forwards 150–250ms; tắt khi hệ điều hành bật reduce-motion |
| 8 | Trạng thái rỗng/lỗi | Icon trần 48px, hơi "khô" | Icon trong vòng `primarySoft` 96px (minh hoạ nét đơn sắc), giữ 1 hành động |
| 9 | Thông báo | Ngày tuyệt đối `07/01/2030` cho mọi mục | Giờ tương đối ("5 phút trước", "Hôm qua") như web |

Không thấy vi phạm: gradient, chữ gradient, glassmorphism, emoji icon, Inter/Roboto, số liệu bịa, lưới 3 thẻ icon.

## Nhật ký thay đổi (trước → sau)

Ảnh trước/sau cùng tên, khác hậu tố: `docs/screenshots/nang-cap-ui/mobile-<man>-<sang|toi>-truoc.png` và `...-sau.png`.

| Commit | Màn / component | Đổi gì | Vì sao |
|---|---|---|---|
| `c016485` | Thẻ gia sư, Tìm gia sư, Khám phá (`tim-gia-su`, `kham-pha`) | Ảnh 72 bo 16, tên serif 20, sao `accent` + kinh nghiệm một dòng, chip môn cạnh tên, giới thiệu 2 dòng, đường kẻ, học phí/giờ đậm `tabular-nums` căn phải; skeleton khớp hình; dòng số kết quả có "Xoá bộ lọc" khi đang lọc | Thẻ gia sư là component chữ ký (skill mục 8), trước đó giá chìm và không có "giọng" của gia sư |
| `91a33bb` | Hồ sơ gia sư (`ho-so-gia-su`) | Khối đầu: ảnh 96, tên serif 28, dòng phụ "Gia sư <môn> · <khu vực>"; "Nhắn tin" thành nút phụ cạnh dòng hình thức; mục cách 32; lịch rảnh là ô `primarySoft` chữ `primary` tabular; tiêu đề Đánh giá kèm điểm trung bình | Phân cấp chữ serif rõ, một nút chính mỗi vùng (Đặt lịch ở thanh đáy), khớp lưới lịch rảnh trên web |
| `9593b74` + commit chốt | Ví (`vi`) | Mỗi giao dịch 3 dòng: mô tả + số tiền căn phải; ngày · tài khoản + số dư sau; nhãn trạng thái + "Xem lịch học" (vùng chạm 48dp); tiêu đề serif | Trước 5 dòng/giao dịch, tiền không thẳng cột; giờ đọc như sổ ngân hàng |
| `3e526c2` | Đăng nhập/đăng ký/quên mật khẩu (`dang-nhap`), chuyển trang, trạng thái rỗng/lỗi, thanh điều hướng | Nút chính full-width, wordmark serif; `SoftPageTransitionsBuilder` (fade + trượt 2%, ~210ms, `cubic-bezier(0.2,0.8,0.2,1)`, tắt khi bật giảm chuyển động); `EmptyState`/`ErrorState` có đĩa `primarySoft` 80px và cuộn được khi bị ép chiều cao; test 360dp × chữ 1,3× cho 5 nhãn tab (font thật) | Khớp web; chuyển động 150–250ms tôn trọng reduce-motion; nhãn tab không cắt |
| `2fd1f81` | Kết quả thanh toán (`ket-qua-nap-vi`) | `outcome=CreditedToWallet` ⇒ "Đã nạp vào ví", nút Đặt lịch lại / Xem ví; DTO thêm `outcome`, `bookingStatus` | Sửa C1 theo commit backend `17f535f`: không báo "Thanh toán thành công" trỏ tới lịch đã hết hạn |
| commit chốt | Tìm gia sư (skeleton) | Vùng skeleton có nhãn trợ năng "Đang tải…" (live region) | Rà `ui-ux-pro-max` (loading phải có trạng thái busy cho trình đọc màn hình) |

Không đổi (đã đạt, chỉ chụp lại để đối chiếu): đặt lịch, thanh toán, lịch học, thông báo, chat, phòng học, trợ giảng (thread, tài liệu, ôn tập). Haptic nhẹ khi đặt lịch/thanh toán đã có từ trước (`booking_wizard_screen.dart`, `checkout_screen.dart`), không thêm.

### Rà soát bằng `ui-ux-pro-max` (chỉ UX, không đổi bản sắc)

Chạy `search.py` qua Docker `python:3-slim`, `--domain ux` (touch target, reduced motion, loading, empty state) và `--stack flutter` (accessibility). Áp dụng: vùng chạm Android 48dp (liên kết "Xem lịch học" ở ví từ 32 lên 48), tôn trọng giảm chuyển động (chuyển trang, skeleton vốn đã có), trạng thái tải có nhãn trợ năng, trạng thái rỗng có thông điệp + một hành động, `Semantics` cho ảnh đại diện (tên gia sư) và tiêu đề hồ sơ. Không nhận gợi ý nào về màu/font/style.

Tương phản (tính theo token, WCAG): chữ phụ `muted` trên nền sáng `#6B6560/#FBF8F3` ≈ 5,5:1, trên nền tối `#A8A29A/#14171A` ≈ 7,0:1; `primary` trên `primarySoft` sáng ≈ 6,7:1, tối ≈ 4,9:1; `success` trên `surface` sáng ≈ 5,0:1. Đều ≥ 4,5:1. Đây là số tính tay từ mã màu, chưa đo bằng công cụ trên thiết bị.

## Kiểm thử (chạy thật trong container Flutter 3.47.9)

- `dart format lib test`: 378 file, 0 thay đổi.
- `flutter analyze`: No issues found.
- `flutter test`: 540 pass, 14 skip (tag `screenshots`/`contract` như trước), 0 fail. Trước đợt này 535; thêm 2 test thanh điều hướng và 3 test kết quả thanh toán. Hai test cũ được sửa (không xoá/skip) vì bố cục cao hơn: hồ sơ gia sư và ví phải cuộn tới phần tử trước khi kiểm.
- Golden `ui_upgrade_screenshots_test.dart`: 32/32 pass (16 màn × sáng/tối).

## Điều chưa ưng / chưa làm

- Chưa chụp 1440/tablet và chưa chụp trạng thái skeleton/rỗng/lỗi trong bộ ảnh này (chỉ có widget test).
- Thông báo vẫn hiện "Hôm nay, 16:42"/ngày tuyệt đối, chưa có "5 phút trước" như web (mục 9 bảng trên chưa làm).
- Ví: dòng nhãn + liên kết cao 48dp nên mỗi giao dịch vẫn hơi cao; màn đầu chỉ thấy trọn 3 giao dịch.
- Hồ sơ gia sư: nút "Nhắn tin" vẫn cao 48dp có viền, hơi nặng so với dòng hình thức bên trái.
- Chuyển động (chuyển trang, skeleton) chưa được nhìn bằng mắt trên thiết bị; chỉ kiểm bằng test và đọc mã.
- Fixture của ảnh dùng cùng một câu giới thiệu cho cả ba gia sư nên thẻ trông lặp; dữ liệu thật sẽ khác.

- Thẻ gia sư chưa có "khung giờ trống gần nhất" ("Trống tối nay 19:00") như chữ ký trong skill: `TutorSummaryDto` của API tìm kiếm không trả lịch rảnh, không bịa dữ liệu. Cần backend thêm trường `nextAvailableAt` rồi mới hiện.
- Ảnh đại diện vẫn là biểu tượng người trên nền `primarySoft` vì backend chưa có `avatarUrl`.
- Chưa có ảnh emulator/máy thật cho đợt này (lý do ở trên).

## Lượt 2

Tự chấm lại các màn chưa động tới ở lượt 1 theo mục 2 (CẤM) và mục 8 (chữ ký) của skill, dựa trên ảnh golden.

| Màn | Kết luận | Đã làm |
|---|---|---|
| Thông báo (`thong-bao`) | Thiếu: ngày tuyệt đối cho mọi mục, không nhóm, chưa đọc chỉ khác độ đậm | Giờ tương đối ("Vừa xong", "18 phút trước", "2 giờ trước", "Hôm qua, 18:00", còn lại là ngày); nhóm theo ngày VN với tiêu đề "HÔM NAY/HÔM QUA/ngày"; mục chưa đọc có nền `surface` nổi trên nền trang + chấm `accent` + chữ đậm. Hàm `formatAgo`, `formatDayHeading` có unit test |
| Trạng thái lỗi (dùng chung) | Lỗi trông giống trạng thái rỗng (cùng tông `primary`) | `ErrorState` dùng tông `danger` cho biểu tượng và đĩa nền |
| Đặt lịch (chọn giờ) | Đạt: dải ngày cuộn ngang, ô trống viền đứt nét, khối chọn nền `primary`, ô bận gạch ngang, thanh tổng dính đáy | Không sửa |
| Thanh toán + kết quả | Đạt: radio-card viền `primary` 2px + nền `primarySoft`, đếm ngược giữ chỗ, ghi chú escrow | Không sửa (kết quả đã sửa C1 ở lượt 1). WebView VNPay không chụp được bằng golden |
| Lịch học | Đạt: ô ngày kiểu trang lịch (số serif), nhãn trạng thái chấm màu + chữ, "Vào lớp" theo cửa sổ giờ | Không sửa |
| Chat | Đạt: tin của mình nền `primarySoft`, của đối phương `surface` viền, góc phía người gửi vuông, dải ngày, "Đang gửi…"; không phải bong bóng `primary` chữ trắng | Không sửa |
| Phòng học | Đạt về token và vùng chạm; video là khung giữ chỗ trong golden nên không đánh giá được hình thật | Không sửa |
| Trợ giảng (thread, tài liệu, ôn tập) | Đạt: câu hỏi có vạch trái, trả lời dạng thẻ sổ ghi chép, trích dẫn `[1]`, nhãn "Chạy trên máy · không gửi dữ liệu ra ngoài" | Không sửa |

Ảnh trạng thái mới (chỉ có bản `sau`, sáng + tối): `mobile-<tim-gia-su|lich-hoc|vi>-<dang-tai|rong|loi>-<sang|toi>-sau.png`. Bộ golden hiện 50 ảnh `sau` (25 cảnh × sáng/tối).

Kiểm thử lượt 2 (container Flutter 3.47.9): `dart format` 0 thay đổi; `flutter analyze` No issues found; `flutter test` 544 pass, 14 skip, 0 fail (thêm 4 unit test giờ tương đối); golden 50/50.

Còn lại sau lượt 2 (ngoài các mục ở trên vẫn đúng, trừ mục thông báo và ảnh trạng thái đã làm):
- Backlog cần backend: `nextAvailableAt` cho thẻ gia sư, `avatarUrl`.
- Màn "không sửa" được chấm qua ảnh golden tĩnh; chưa có ảnh emulator, chưa chụp 1440/tablet, chưa chụp WebView VNPay.
- Trợ giảng: nút sao chép đứng một mình dưới câu trả lời hơi trống; đề trắc nghiệm hiển thị `x^2` nguyên văn (dữ liệu mẫu, chưa dựng công thức).
- Thông báo: giờ tương đối tính lúc dựng màn, không tự nhảy theo phút khi để yên.

## Lượt 3: màn còn lại và soát lại ảnh

Nói thật về ảnh: toàn bộ ảnh `mobile-*` là **ảnh golden từ widget test** (Flutter 3.47.9 trong Docker, font thật, 390x844 @3x), không phải ảnh emulator hay máy thật; không có thanh trạng thái, bàn phím, WebView VNPay, video thật, chuyển động.

Màn mới được chụp và nâng (chưa có ở lượt 1-2): Tin nhắn (danh sách hội thoại), Tài khoản, Tổng quan gia sư, Rút tiền. Ảnh mới: `mobile-<tin-nhan|tai-khoan|gia-su-cua-toi|rut-tien>-<sang|toi>-<truoc|sau>.png`. Màn chưa chụp riêng (chỉ có widget test, chưa nâng): chi tiết lịch học, lịch dạy của gia sư, quản trị, trợ giảng (danh sách hội thoại, gợi ý gia sư, thẻ ôn tập), quên mật khẩu/đăng ký/kiểm tra email.

| Màn | Lỗi thấy ở ảnh trước | Đã sửa |
|---|---|---|
| Tin nhắn | Ngày tuyệt đối `07/01/2030` cho mọi hội thoại; hội thoại chưa đọc chỉ khác độ đậm | Giờ tương đối (`formatAgo`, cùng quy tắc với Thông báo); hội thoại chưa đọc có nền `surface` nổi trên nền trang |
| Tài khoản | Thông tin trôi trên nền trang, vai trò là một dòng chữ lẻ, nút đăng xuất cùng tông với hành động thường | Thẻ `surface` viền 1px gom ảnh, tên, email, vai trò; đăng xuất full-width tông `danger`; công tắc vai trò có khoảng cách riêng |
| Tổng quan gia sư | Đạt (đã kiểm sáng/tối). Fixture ban đầu để yêu cầu chờ duyệt mang nhãn "Đã xác nhận": lỗi dữ liệu mẫu, đã sửa fixture | Không sửa mã |
| Rút tiền | Nút "Yêu cầu rút tiền" chỉ rộng nửa màn, lệch so với các khối full-width | Full-width, cao 48dp |
| Khám phá | Thẻ Trợ giảng AI: tiêu đề và "Mở trợ giảng" chung một dòng, chen sát nhau | Tiêu đề, mô tả, rồi "Mở trợ giảng" ở dòng riêng |
| Tìm gia sư | Gợi ý ô tìm bị cắt `Tìm gia sư, môn ...` vì nút Bộ lọc chiếm chỗ | Gợi ý ngắn riêng cho màn này: "Tên hoặc môn học" |
| Đặt lịch (công tắc lặp lại) | Công tắc tắt gần như không thấy (nền `primarySoft`, không viền) | `SwitchTheme`: tắt có viền + thumb `muted`, bật là `primary` |
| Trợ giảng (thread) | Khung nhập lệch phải (lề phải 8, lề trái 16) so với thẻ trả lời | Lề phải 16 |

### Soát lại ảnh (từng ảnh, đã mở xem)

Ký hiệu: OK = đạt; đã sửa = lỗi tìm thấy và chụp lại ảnh `sau`.

| Ảnh (sáng/tối) | Kết quả |
|---|---|
| dang-nhap | OK. Khoảng trống dưới là do không có bàn phím trong golden |
| kham-pha | đã sửa thẻ Trợ giảng AI. Chip môn bị cắt mép phải là cuộn ngang, chủ ý |
| tim-gia-su | đã sửa gợi ý bị cắt. Còn: dòng khu vực của thẻ đầu bị cắt `Quận 1, ...` khi chuỗi dài (chưa sửa) |
| tim-gia-su đang tải / rỗng / lỗi | OK. Trạng thái rỗng có 1 hành động, lỗi dùng tông `danger` |
| ho-so-gia-su | OK. Nút "Nhắn tin" vẫn hơi nặng (đã ghi từ lượt 1) |
| dat-lich | đã sửa công tắc tắt. Ô T7 cắt mép phải là dải ngày cuộn ngang |
| thanh-toan | OK |
| ket-qua-thanh-toan, ket-qua-nap-vi | OK. Nội dung canh giữa theo chiều dọc nên trống nhiều ở trên, chấp nhận được |
| lich-hoc (+ đang tải / rỗng / lỗi) | OK. Skeleton là khối chữ nhật phẳng, chưa mô phỏng ô ngày và nhãn (chưa làm) |
| vi (+ trạng thái) | OK. Khoảng cách giữa dòng ngày và dòng nhãn hơi lớn do vùng chạm 48dp (đã ghi) |
| thong-bao | OK. Nút "Đánh dấu đã đọc hết" sát mép phải (lề ~12dp), vẫn vừa |
| chat | OK. Dải ngày cuối hiện "Hôm nay" còn ngày đầu `07/01/2030` do fixture dùng năm 2030 và tin vừa gửi dùng giờ thật: lỗi dữ liệu mẫu, không phải lỗi giao diện |
| phong-hoc | OK về token và vùng chạm (nút 64dp); video là khung giữ chỗ nên không đánh giá được hình thật |
| tro-giang-thread | đã sửa lề khung nhập. Nút sao chép đứng riêng dưới câu trả lời hơi trống (đã ghi) |
| tro-giang-tai-lieu | OK |
| tro-giang-on-tap | OK về bố cục. `x^2` hiện nguyên văn (dữ liệu mẫu, chưa dựng công thức) |
| tin-nhan, tai-khoan, rut-tien, gia-su-cua-toi | xem bảng trên |

Chưa làm: ảnh 1440/tablet, ảnh emulator, WebView VNPay, trạng thái tải/rỗng/lỗi của màn mới, các màn "chưa chụp riêng" ở trên. Không đụng `nextAvailableAt`/`avatarUrl` (backend đang làm).

Kiểm thử lượt 3 (container Flutter 3.47.9): xem mô tả PR.

## Lượt 4: dùng dữ liệu backend mới

Backend đã trả `nextAvailableAt`, `avatarUrl`, `paymentExpiresAt`, `cancellableUntil`, `nextSessionId/EndsAt`, `GET /api/config`, `tutorId` trong `PaymentDto`. Mobile dùng thay cho việc đoán/tính lại:

| Việc | Đã làm | Giới hạn nói thật |
|---|---|---|
| "Trống hôm nay/ngày mai HH:mm" | `formatNextAvailable` (giờ VN) ở thẻ gia sư và hồ sơ (`NextAvailable`), ẩn khi `null`; chữ màu `success` kèm biểu tượng đồng hồ | `PublicTutorProfileDto` KHÔNG có `nextAvailableAt`, nên hồ sơ chỉ hiện khi mở từ thẻ (giá trị truyền qua `extra` của go_router); mở bằng liên kết thì ẩn, không tự tính từ lịch rảnh |
| Ảnh đại diện thật | `AppAvatar(imageUrl)` ghép `apiBaseUrl` + đường dẫn tương đối; chờ/lỗi/`null` rơi về hình mặc định; màn Tài khoản gửi `Authorization` vì `/api/users/{id}/avatar` cần đăng nhập | "Cached image" = `ImageCache` trong bộ nhớ của Flutter + `cacheWidth` (không có cache đĩa); không thêm `cached_network_image` để khỏi thêm thư viện. Danh sách hội thoại chưa có `avatarUrl` trong DTO nên vẫn hình mặc định |
| Đổi/xoá ảnh ở Tài khoản | `PUT/DELETE /api/users/me/avatar` (multipart `file`), chọn ảnh qua `AttachmentPicker` sẵn có (`file_picker`, không thêm `image_picker`); kiểm PNG/JPEG/WebP và 2 MB ở máy (`avatar_rules.dart`), lỗi ProblemDetails `avatar.*` ra tiếng Việt | Server vẫn là nguồn sự thật (magic bytes) |
| Bỏ hằng chính sách | Hạn giữ chỗ = `paymentExpiresAt`; mốc huỷ = `cancellableUntil` (`cancelQuote`); giờ kết thúc buổi kế tiếp = `nextSessionEndsAt` (bỏ giả định 180 phút); cửa sổ vào lớp, hạn khiếu nại, số phút/giờ trong chữ hướng dẫn lấy từ `GET /api/config` (`publicConfigProvider`); `paymentHold`, `freeCancelWindow`, `joinBefore/After` đã xoá; "sắp mở lớp" tách thành `joinSoonWindow` (ngưỡng giao diện) | Chưa tải được `/api/config` (offline/lỗi) thì dùng `PublicConfig.fallback` = mặc định backend, chỉ cho cửa sổ vào lớp và câu chữ. `minLead` (2 giờ) và `maxAdvance` (60 ngày) của lưới chọn giờ còn là hằng vì `/api/config` chưa có; API vẫn kiểm lại khi đặt |
| "Đặt lịch lại" ở kết quả thanh toán | `/dat-lich/{tutorId}` từ `PaymentDto.tutorId`; thiếu thì về trang tìm gia sư | |

Ảnh golden cập nhật: `mobile-{kham-pha,tim-gia-su,ho-so-gia-su}-{sang,toi}-sau.png` (fixture có `nextAvailableAt`; ảnh đại diện vẫn hình mặc định vì golden không tải mạng).

## Lượt 5: dùng nextAvailableAt, avatarUrl, mốc đặt lịch từ backend (PR #32)

| Việc | Cách làm |
|---|---|
| Hồ sơ gia sư hiện giờ trống | `TutorDetail.nextAvailableAt` đọc từ `PublicTutorProfileDto`; bỏ `state.extra` của go_router và tham số `nextAvailableAt` của `TutorProfileScreen`, nên mở bằng liên kết vẫn hiện. Null thì ẩn |
| Ảnh đại diện trong chat và lịch học | `AuthAvatar` (`lib/core/widgets/auth_avatar.dart`): lấy `Authorization: Bearer` qua `avatarHeadersProvider`, chưa có token hoặc ảnh lỗi thì rơi về hình mặc định. Dùng ở danh sách hội thoại (`counterpart.avatarUrl`), header chat, thẻ lịch học (`counterpartAvatarUrl`), chi tiết lịch (`studentAvatarUrl`/`tutorAvatarUrl`) |
| Mốc đặt trước | `PublicConfig.minLeadTimeHours`, `maxAdvanceDays` (mặc định 2 và 60 khi thiếu/offline); `slot_grid.dart` bỏ hằng `minLead`/`maxAdvance`, `buildWeekGrid`/`firstBookableWeek`/`lastBookableWeek` nhận mốc từ `policyProvider` |

Golden cập nhật: `mobile-{chat,ho-so-gia-su,lich-hoc}-{sang,toi}-sau.png` (chat có ô ảnh ở header; ảnh vẫn hình mặc định vì golden không tải mạng). Backlog `nextAvailableAt`/`avatarUrl` ở các mục trên đã xong.
