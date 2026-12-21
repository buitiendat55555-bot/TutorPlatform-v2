# Phòng học video — kiến trúc hiện tại và cách tự thử với 3 thiết bị

Cập nhật 2026-11-28 (nhánh `feat/lop-hoc-tuong-tac`, Đợt 0; Đợt 3 thêm **lớp học nhóm** — mục 4).

## 1. Kiến trúc đang dùng (đọc từ code)

| Câu hỏi | Trả lời | Ở đâu trong code |
|---|---|---|
| Mesh P2P hay SFU? | **WebRTC P2P**: buổi 1-1 một cặp; **lớp nhóm (Đợt 3) mesh ≤ 5 người** (mỗi máy tối đa 4 phiên P2P), không có SFU/MCU. Media đi thẳng giữa 2 máy, server không chạm vào hình/tiếng. | `mobile/lib/features/classroom/domain/peer_session.dart`, `web/src/features/classroom/webrtc/peerSession.ts` |
| Signaling | **SignalR** hub `/hubs/classroom`: `SendSignal({type: offer\|answer\|ice\|hangup, payload ≤ 16 KB})` ⇒ server chuyển cho đối phương qua sự kiện `SignalReceived`. Đàm phán theo mẫu *perfect negotiation* (học viên `polite`, gia sư `impolite`). | `backend/src/TutorPlatform.Api/Hubs/ClassroomHub.cs`, `Application/Classroom/ClassroomRoomCommands.cs` |
| STUN | Mặc định `stun:stun.l.google.com:19302` (cấu hình `Classroom:IceServers`). | `appsettings.json`, `ClassroomSettings.cs` |
| TURN | **Tuỳ chọn, mặc định TẮT.** Hỗ trợ 2 kiểu: coturn "TURN REST API" (secret dùng chung, credential ngắn hạn HMAC-SHA1) hoặc credential tĩnh của dịch vụ thuê (Metered…). Bật bằng `Classroom:Turn:*` qua biến môi trường. | `Application/Classroom/TurnSettings.cs` |
| Không nối được P2P | Sau 20 giây mất video ⇒ hiện nút **link dự phòng Jitsi** (`meet.jit.si/<id ngẫu nhiên 128 bit>`). | `video_call_controller.dart` (`videoLostAfter`) |
| Ai được vào phòng | Chỉ **học viên và gia sư của booking** `Confirmed`, buổi `Scheduled`, trong cửa sổ `[bắt đầu − 15 phút, kết thúc + 30 phút]`. Người ngoài nhận 404 (chống IDOR). | `ClassroomAccess.cs`, `JoinClassroomCommandHandler` |
| Bảng trắng | Trong bộ nhớ server, phát qua SignalR, chụp ảnh JSON vào bảng `whiteboard_snapshots`. Dùng được cả khi video không nối. | `WhiteboardStore.cs` |

### Tối đa mấy người?
- **Buổi 1-1 là đúng 2 người** (1 gia sư – 1 học viên, ràng buộc của booking). Người thứ ba **không vào được** phòng.
- **Lớp học nhóm (Đợt 3, ADR 0023): 1 gia sư + tối đa 4 học viên** đã đặt chỗ, lưới video trên app. Người không có chỗ ⇒ 404.
- Mỗi người được mở **tối đa 3 thiết bị** cùng lúc trong phòng (`Classroom:MaxConnectionsPerUserInRoom = 3`). Bảng trắng đồng bộ cho mọi thiết bị.
- **Video chỉ có 1 cặp**: mỗi người chỉ một thiết bị "giữ video" (thiết bị vào phòng gần nhất). Các thiết bị khác của cùng người vẫn dùng bảng trắng, đồng hồ giải lao, cảm xúc.
- Lớp đông hơn 5 người cần SFU (LiveKit/mediasoup) — chưa làm (ADR 0023).

## 2. Lỗi đã sửa ở Đợt 0: hai thiết bị của cùng một người giành nhau video

**Triệu chứng (trước khi sửa):** học viên vào phòng trên điện thoại 1, rồi mở thêm điện thoại 2 (cùng tài khoản). Server gửi mọi tín hiệu WebRTC của gia sư tới **cả hai** máy, và nhận tín hiệu từ **cả hai** máy về một phiên duy nhất của gia sư ⇒ máy 2 gửi offer mới làm gia sư chuyển sang máy 2, máy 1 mất kết nối → tự `restartIce` → gửi offer → gia sư lại chuyển về máy 1… Video chập chờn, giật qua lại, có lúc đen hẳn. Đây đúng là kịch bản "2 điện thoại + laptop" khi chỉ có 2 tài khoản.

**Cách sửa** (backend + web, mobile không phải đổi giao thức):
1. Server ghi thứ tự vào phòng của từng kết nối. Mỗi người chỉ **một kết nối giữ video** = kết nối vào gần nhất (`WhiteboardStore.MediaConnection`).
2. `SendSignal` chỉ chuyển giữa các kết nối giữ video (`WhiteboardStore.SignalRecipients`); tín hiệu từ thiết bị cũ bị bỏ im lặng.
3. Khi thiết bị mới vào: gia sư nhận `hangup` (bỏ phiên cũ, chờ offer của máy mới); máy cũ nhận `hangup` (đóng phiên, chỉ còn bảng trắng).
4. Khi máy giữ video rời mà người đó còn máy khác: video chuyển về máy vào gần nhất còn lại — gia sư nhận `hangup` rồi `PeerJoined` để tự gọi lại.
5. Web: thêm `peerEpoch` để `PeerJoined` khi đối phương vẫn đang trong phòng cũng dựng lại phiên (trước đây React bỏ qua vì `active` không đổi).

Test: `WhiteboardStoreTests.Signals_RouteOnlyBetweenLatestConnectionOfEachUser`, `ClassroomHandlerTests.SendSignal_RecipientsAreOnlyCounterpartMediaConnection`, `ClassroomTests.SecondDevice_TakesOverVideo_OldDeviceHungUp_TutorResets`, `ClassroomEdgeCaseTests.MultipleConnections_…LatestCounterpartConnection` (integration), `usePeerConnection` epoch (web), 2 test `VideoCallController` (mobile).

## 3. Tự thử lớp 3 thiết bị (2 điện thoại + laptop)

### Chuẩn bị (laptop chạy server)
1. Docker Desktop + Ollama đang chạy. Tại gốc repo (Git Bash):
   ```bash
   bash infra/scripts/demo-local.sh --reset      # seed lại ⇒ có 1 buổi học bắt đầu sau ~60 phút
   ```
   Seed tạo sẵn buổi **Toán THCS, học viên `minhanh.nguyen@demo.tutorplatform.local` – gia sư `huy.bui@demo.tutorplatform.local`**, đã xác nhận, bắt đầu khoảng 60 phút sau lúc seed (làm tròn lên mốc 30 phút). Phòng mở **15 phút trước giờ học** ⇒ chạy `--reset` khoảng 45–75 phút trước lúc muốn thử. Mật khẩu: `C:\DoAn\keys\demo-local.env` (hoặc `--show-passwords`).
2. Lấy IP LAN của laptop: `ipconfig` → "IPv4 Address" của card Wi-Fi (ví dụ `192.168.1.23`). Hai điện thoại phải **cùng mạng Wi-Fi** với laptop. Mở cổng 5081 trên Windows Firewall (Private network) nếu điện thoại không gọi được API.
3. Build APK trỏ về laptop và cài lên **cả hai** điện thoại:
   ```bash
   cd mobile
   flutter build apk --debug --dart-define=API_BASE_URL=http://192.168.1.23:5081
   adb install -r build/app/outputs/flutter-apk/app-debug.apk     # cắm từng máy, hoặc gửi file APK qua Zalo/Drive
   ```
   Trên máy ảo Android thì dùng `http://10.0.2.2:5081`.

### Phân vai đề nghị
| Thiết bị | Đăng nhập | Vai trò trong bài thử |
|---|---|---|
| Điện thoại A | gia sư `huy.bui@…` | gia sư: đặt đồng hồ giải lao, xem cảm xúc + thanh mức hiểu bài |
| Điện thoại B | học viên `minhanh.nguyen@…` | học viên: video với gia sư, thả cảm xúc |
| Laptop (web `http://localhost:5174`) | học viên `minhanh.nguyen@…` (thiết bị thứ 2 của học viên) | kiểm tra bảng trắng đồng bộ 3 máy và chuyển video giữa thiết bị |

> Lý do laptop dùng lại tài khoản học viên: hệ thống chỉ cho 2 người của booking vào phòng (mục 1). Web giữ mức cơ bản nên **đồng hồ giải lao và cảm xúc chỉ có trên app**; laptop vẫn thấy bảng trắng/video.

### Các bước và kết quả mong đợi
1. **A** (gia sư): Lịch dạy → buổi Toán THCS → "Vào lớp" → cho phép camera/micro. Thấy "Đang chờ Minh Anh…".
2. **B** (học viên): Lịch học → buổi đó → "Vào lớp". Sau vài giây **A và B thấy video của nhau**. A có snackbar "Minh Anh đã vào lớp".
3. **Bảng trắng**: B vẽ một nét ở tab Bảng trắng ⇒ A thấy ngay.
4. **Laptop** (học viên, web): vào cùng buổi. Kỳ vọng **sau sửa lỗi**:
   - Video của học viên **chuyển sang laptop**: A thấy hình từ webcam laptop sau ~2–5 giây.
   - B không còn video của gia sư (hiện "Đang kết nối video…") nhưng **bảng trắng vẫn đồng bộ** cả 3 máy: vẽ ở laptop ⇒ A và B đều thấy.
   - Không còn hiện tượng hình nhảy qua lại giữa B và laptop.
5. **Laptop rời lớp** (nút "Rời lớp"): video **tự quay về B** sau vài giây; A thấy snackbar "Minh Anh đã vào lớp".
6. **Đồng hồ giải lao (Đợt 1)**: A bấm biểu tượng đồng hồ → để mặc định 25/5 phút (hoặc 1/1 phút để thử nhanh) → "Bắt đầu". Đồng hồ nhỏ hiện ở góc **cả A và B**, kéo được. Hết giờ học: cả hai máy reo + rung + hiện màn nghỉ có bài tập mắt. Thử bấm nút Home trên B trước khi hết giờ ⇒ vẫn nhận thông báo "Đến giờ nghỉ".
7. **Cảm xúc (Đợt 1)**: B bấm "Đã hiểu" / "Chậm lại" / "Giơ tay" ⇒ biểu tượng bay lên trên màn A, thanh "Mức hiểu bài" trên A thay đổi; "Giơ tay" giữ huy hiệu tới khi A chạm để hạ tay.
8. **Thử mạng xấu**: tắt Wi-Fi của B ~10 giây rồi bật lại ⇒ hub tự nối lại (chấm trạng thái vàng → xanh), bảng trắng nạp lại đủ nét, video dựng lại.

### Nếu video không lên
- Hai điện thoại khác mạng (4G + Wi-Fi) hoặc Wi-Fi công ty/trường chặn UDP ⇒ P2P chỉ có STUN có thể không nối được. Chờ 20 giây sẽ hiện **link dự phòng Jitsi**; hoặc cấu hình TURN (`Classroom:Turn:Urls`, `Classroom:Turn:Username`, `Classroom:Turn:Credential` qua biến môi trường — Metered.ca có gói miễn phí).
- Máy ảo Android không có camera thật: video hiển thị khung giả của emulator; thử trên điện thoại thật để đánh giá chất lượng.
- "Buổi học đã kết thúc / chưa tới giờ": ngoài cửa sổ `[−15 phút, +30 phút]` — chạy lại `--reset`.

## 4. Lớp học nhóm: 1 gia sư + 2 học viên (Đợt 3)

### Có sẵn trong seed
`bash infra/scripts/demo-local.sh --reset` tạo thêm lớp **"Ôn tập phương trình bậc hai (lớp nhóm)"** của gia sư **`lan.nguyen@demo.tutorplatform.local`**, đã có 2 học viên **`giabao.tran@…`** và **`khanhlinh.le@…`** giữ chỗ, bắt đầu khoảng **60 phút sau lúc seed** (cùng mốc với buổi 1-1 ở mục 3 nhưng khác người, nên chạy song song được). Phòng mở 15 phút trước giờ học. Cần **3 điện thoại** (hoặc 2 điện thoại + máy ảo Android) cài APK như mục 3 bước 3 — web **không** vào được phòng lớp nhóm (chỉ báo "học trên ứng dụng").

Muốn tự tạo lớp khác: gia sư vào **Tài khoản → Lớp học nhóm → Mở lớp** (tên, môn mình dạy, ngày giờ, 45–120 phút, 2–4 chỗ, học phí chỉ hiển thị). Học viên vào **Tài khoản → Lớp học nhóm → Đang mở → Đặt chỗ**.

### Phân vai
| Thiết bị | Đăng nhập | Vai trò |
|---|---|---|
| Điện thoại A | gia sư `lan.nguyen@…` | dạy, ghi lời giảng, đặt đồng hồ, xem giơ tay + mức hiểu bài |
| Điện thoại B | học viên `giabao.tran@…` | học viên 1 |
| Điện thoại C (hoặc máy ảo) | học viên `khanhlinh.le@…` | học viên 2 |

### Các bước và kết quả mong đợi
1. Cả ba: **Tài khoản → Lớp học nhóm → Lớp của tôi** ⇒ thấy lớp, có nút **"Vào lớp"** khi tới cửa sổ (15 phút trước giờ). Gia sư thấy dòng "Học viên: Trần Gia Bảo, Lê Khánh Linh". Học viên không thấy tên bạn cùng lớp ở danh sách (chỉ số chỗ).
2. A vào lớp trước ⇒ lưới có ô "Bạn · Gia sư" và hai ô mờ "Chưa vào lớp". B, C lần lượt vào ⇒ sau vài giây **mỗi máy thấy video của hai người còn lại** (lưới 2×2: mình + 2 người). Tiêu đề hiện "… · 3 người".
3. **Bảng trắng**: một máy vẽ ⇒ hai máy kia thấy ngay.
4. **Giơ tay**: B và C cùng bấm "Giơ tay" ⇒ A thấy **hai dòng** "Trần Gia Bảo đang giơ tay", "Lê Khánh Linh đang giơ tay"; ô video của họ có viền cam + bàn tay. A chạm dòng của B ⇒ chỉ tay B hạ (nút trên máy B về "Giơ tay"), tay C vẫn giơ.
5. **Cảm xúc + mức hiểu bài**: B bấm "Đã hiểu", C bấm "Chậm lại" ⇒ bong bóng bay trên máy A, thanh "Mức hiểu bài" gộp cả lớp.
6. **Đồng hồ giải lao**: A mở **Công cụ lớp → Đồng hồ giải lao** → 1/1 phút ⇒ đồng hồ hiện trên cả ba máy, hết giờ cả ba reo.
7. **Ghi lời giảng + "Em chưa hiểu"**: A bật **Công cụ lớp → Ghi lời giảng** (B, C thấy hộp xác nhận lần đầu + dải "Đang ghi"). A nói ~1 phút về công thức nghiệm. C bấm **"Em chưa hiểu — nhờ trợ giảng giảng lại"** ⇒ ngăn trợ giảng mở hội thoại riêng "Lớp nhóm: …" và giải thích lại phần vừa giảng; A chỉ thấy tín hiệu "Chậm lại". Cần Ollama + Whisper chạy trên laptop.
8. **Một học viên rời rồi vào lại**: C bấm "Rời lớp" ⇒ trên A, B ô của C về "Chưa vào lớp", tay đang giơ của C (nếu có) bị bỏ; C vào lại ⇒ video tự nối lại với cả hai.
9. **Tóm tắt tự động**: 30 phút sau giờ kết thúc (job nền), B và C mỗi người nhận thông báo "tóm tắt buổi học" riêng nếu đã có lời giảng.
10. **Huỷ lớp** (thử với lớp khác tự tạo): gia sư bấm "Huỷ lớp" ⇒ học viên đã đặt chỗ nhận thông báo "Lớp học nhóm bị huỷ"; phòng không vào được nữa.

### Lưu ý
- Mesh 3 người: mỗi máy gửi 2 luồng video. Wi-Fi yếu hoặc máy cũ có thể giật — chưa đo trên máy thật (ADR 0023 mục "Rủi ro").
- Lớp nhóm **chưa thu tiền**: học phí chỉ để hiển thị.
- Không có link Jitsi dự phòng cho lớp nhóm; mạng chặn UDP cần cấu hình TURN như mục 3.
