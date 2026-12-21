# Báo cáo deploy cloud 21/12/2026 (deploy tay)

Deploy tay vì GitHub Actions hết phút tới 1/1/2027. Theo trình tự `KE-HOACH-GOP-MAIN.md`.

| Bước | Kết quả |
|---|---|
| Test trước khi gộp | Backend Unit 2247, Integration 1151, AiEval 49; mobile 1238 + 350 ảnh golden (chạy ở `9d4491d`, sau đó chỉ sửa web); web 698; E2E 110/110; kiểm CSP trên bản build 5/5 |
| Sao lưu Neon | Branch `backup-truoc-deploy-2112` (chủ dự án tạo trên Console) |
| Gộp PR #43 | Merge commit `9542881` |
| Migration Neon | 26 → 31, cuối `20261219081228_AddGuestInvites`; số dòng ở các bảng chính giữ nguyên |
| Render | `dep-dckjpoc0916s73e5iicg`, commit `9542881`, *Live*, `/health` = `Healthy` |
| Cloudflare Pages | `https://tutorplatform-1ex.pages.dev`, build với API cloud |
| Smoke test cloud | 14/14 |
| APK | `C:\DoAn\GiaSuViet-cloud.apk`, 50 MB, ký bằng khoá release, trỏ API cloud |

## Lỗi tìm ra khi chạy lại E2E

- Cột biểu đồ dòng tiền có `aria-label` nhưng thiếu `role` (từ Đợt 17). Đã sửa, có test.
- Trả lời của trợ giảng xong trước khi lần tải lịch sử đầu tiên về thì mở lại ngăn trợ giảng thấy trống. Đã sửa trong `useAssistantStream`, có test đỏ trên mã cũ.
- Test trang trình chiếu đọc địa chỉ hub trước khi effect chạy. Đã sửa cách chờ của test.

## Smoke test trên cloud

Đăng nhập học viên, gia sư, admin; đặt lịch tới trang VNPay sandbox rồi huỷ (chưa trả tiền thử); vào lớp nhóm hai người và bảng trắng;
trang khách `/khach/<mã>`; màn trình chiếu; kiểm tra nhanh do Gemini soạn, khách trả lời và có điểm; trợ giảng AI, quiz ôn tập,
gợi ý bài tập, chụp bài (Gemini đọc ảnh, 18,6 s). Dữ liệu thử đã huỷ. Chưa thử trên cloud: video call giữa hai máy, APK trên điện thoại thật.

## Chỉ chạy ở bản local

Render đặt `AI__Speech__Enabled=false` nên các tính năng cần Whisper chỉ chạy bằng `demo-local.sh`: chép lời giảng, hỏi bằng giọng
nói, "Em chưa hiểu" và bài ôn dựa trên lời giảng. Trên cloud, trợ giảng dùng Gemini thay cho Ollama nên **không** phải AI ngoại tuyến.

Lần gọi `/health` ngay sau deploy có lúc mất 0,6 s, có lúc 9 s, và một lần quá 10 s không nối được; Render không ghi sự cố hay khởi động lại.

## Quay lại bản trước

Render: deploy lại commit `c764e22` (`dep-dc2qk6e7bikc739eq380`). Neon: khôi phục từ branch `backup-truoc-deploy-2112`. Pages:
Deployments → chọn bản trước → *Rollback*.

## Lưu ý

`Seed__Demo=true` trên Render: khi khởi động bản mới, API đã thêm dữ liệu mẫu (users 23 → 33, bookings 14 → 57, reviews 6 → 47).
