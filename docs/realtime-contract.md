# Hợp đồng sự kiện realtime (SignalR)

OpenAPI không mô tả hub, nên tài liệu này là hợp đồng giữa backend và client web/mobile. Nguồn sự thật là code:
`backend/src/TutorPlatform.Api/Hubs/*` (phương thức server, interface client có kiểu `I*HubClient`),
`Application/Common/Realtime/RealtimeEvents.cs` (tên sự kiện) và DTO trong `Application/{Chat,Notifications,Classroom,QuizBattle}`.
Đổi tên phương thức/sự kiện/trường là **phá client**.

## Quy ước chung

| Mục | Giá trị |
|---|---|
| Hub | `/hubs/chat`, `/hubs/notifications`, `/hubs/classroom`, `/hubs/quiz-battle` (chỉ `Student`) — đều `[Authorize]` |
| Xác thực | JWT access token: header `Authorization: Bearer` (client .NET) hoặc query `?access_token=` (WebSocket/SSE trên trình duyệt, chỉ nhận ở đường dẫn `/hubs`). Token hết hạn ⇒ server đóng kết nối (`CloseOnAuthenticationExpiration`), client kết nối lại bằng token mới |
| Định danh | `userId` = claim `sub` (id tài khoản) |
| Giao thức | JSON (System.Text.Json): tên trường **camelCase**, enum là **chuỗi** (`"Text"`, `"BookingPaid"`), thời gian ISO 8601 UTC |
| Kích thước | Mỗi message client gửi lên ≤ 64 KB (vượt ⇒ server đóng kết nối) |
| Keep-alive | Server ping 15 s; timeout client 30 s |
| Lỗi | Phương thức lỗi ⇒ `HubException` mà `message` **chỉ chứa mã lỗi** (client nhận dạng `"... HubException: <mã>"`, nên so khớp bằng `contains`). Mã chung: `validation_failed` (dữ liệu không hợp lệ — chi tiết không gửi qua hub), `auth.unauthenticated`. Lỗi không lường trước ⇒ thông điệp chung, không lộ chi tiết |
| Chống trùng | Sự kiện mang `id` (tin nhắn, nét vẽ) — client bỏ trùng theo `id`. Thông báo là ngoại lệ: thông báo gộp (`NewMessage`) giữ nguyên `id` nhưng tăng `updatedAt`, client **thay thế (upsert)** bản cùng `id` khi `updatedAt` mới hơn (hoặc bằng), bỏ qua nếu cũ hơn. Dữ liệu bền vững luôn đọc lại được qua REST |
| Giới hạn kết nối | Mỗi người tối đa **5 kết nối mỗi hub** (`Realtime:MaxConnectionsPerUserPerHub`); kết nối thứ 6 bị server huỷ ngay sau handshake. Phòng học còn có trần riêng 3 kết nối/người/phòng |
| Lưu trước, phát sau | Sự kiện chat/thông báo chỉ phát **sau khi** giao dịch CSDL commit (R2) |

Sơ đồ kiểu dữ liệu dưới đây dùng ký hiệu TypeScript; `Guid` là chuỗi UUID, `DateTime` là chuỗi ISO 8601.

---

## 1. Chat — `/hubs/chat`

Hub chỉ là cổng vào: `SendMessage` gọi **cùng Command** với `POST /api/conversations/{id}/messages`. Lịch sử tin: REST
`GET /api/conversations/{id}/messages?before=&limit=` (phân trang con trỏ).

**Giới hạn của phân trang con trỏ.** Con trỏ là `(sent_at, id)` của tin. Một tin có `sent_at` cũ hơn con trỏ nhưng commit muộn (hai giao dịch gửi đồng thời, giao dịch có `sent_at` nhỏ hơn commit sau) sẽ **không** xuất hiện ở trang lịch sử đã tải xong — client chỉ nhận được nó qua sự kiện `MessageReceived` (hoặc khi tải lại từ đầu). Client nên chèn tin nhận qua hub theo `sentAt` vào danh sách thay vì giả định chỉ thêm vào cuối. `last_message_at` của hội thoại và mốc đã đọc chỉ tiến (UPDATE có điều kiện), `MarkRead` không có `upToMessageId` dùng `MAX(sent_at)` của tin.

### Phương thức server (client gọi)

| Phương thức | Tham số | Trả về | Tác dụng |
|---|---|---|---|
| `SendMessage` | `conversationId: Guid`, `request: SendMessageRequest` | `MessageDto` | Lưu tin; `MessageReceived` tới **mọi kết nối của cả hai** thành viên (kể cả thiết bị khác của người gửi). Giới hạn 30 tin / 10 giây / người (dùng chung với REST) |
| `Typing` | `conversationId: Guid`, `isTyping: boolean` | — | `TypingChanged` tới đối phương (không lưu). Throttle theo (người, hội thoại): tối đa 1 sự kiện/2 giây (`Chat:TypingIntervalSeconds`); sự kiện thừa **bị bỏ qua im lặng** (không lỗi, không truy vấn CSDL); "ngừng gõ" ngay sau "đang gõ" vẫn được gửi |
| `MarkRead` | `conversationId: Guid`, `upToMessageId: Guid \| null` | `ConversationReadDto` | Đánh dấu đã đọc tới tin chỉ định (hoặc tin mới nhất); `ConversationRead` tới đối phương (chỉ khi mốc thực sự tiến; mốc không lùi kể cả đồng thời). Tối đa 20 lần/10 giây/người, vượt ⇒ `chat.rate_limited` |

```ts
type SendMessageRequest = {
  type: "Text" | "Image" | "File";
  content?: string | null;        // ≤ 4000 ký tự; bắt buộc với Text
  attachmentId?: Guid | null;     // Image/File: id từ POST /api/conversations/{id}/attachments (của chính mình, chưa dùng)
  clientMessageId?: string | null // ≤ 64 ký tự, client tự sinh để khớp tin "đang gửi"
};
```

### Sự kiện client (server đẩy)

| Sự kiện | Payload |
|---|---|
| `MessageReceived` | `MessageDto` |
| `TypingChanged` | `{ conversationId: Guid, userId: Guid, isTyping: boolean }` |
| `ConversationRead` | `{ conversationId: Guid, userId: Guid, lastReadAt: DateTime \| null }` |

```ts
type MessageDto = {
  id: Guid; conversationId: Guid; senderId: Guid;
  type: "Text" | "Image" | "File";
  content: string | null;          // văn bản thuần — client tự escape khi hiển thị
  attachment: { id: Guid; fileName: string; contentType: string; sizeBytes: number; isImage: boolean } | null;
  sentAt: DateTime;
  clientMessageId: string | null;
};
```

### Mã lỗi

| Mã | Khi nào |
|---|---|
| `chat.conversation_not_found` | Hội thoại không tồn tại **hoặc** người gọi không phải thành viên (chống IDOR) |
| `chat.rate_limited` | Vượt 30 tin / 10 giây, hoặc `MarkRead` vượt 20 lần / 10 giây |
| `chat.attachment_quota_exceeded` | (REST upload, 429) Tệp chưa gắn tin của người tải > 50 MB hoặc tổng tải lên 24 giờ > 200 MB (`Chat:PendingAttachmentQuotaMegabytes`, `Chat:DailyAttachmentQuotaMegabytes`); tệp chưa gắn bị dọn sau 1 giờ (`Chat:OrphanAttachmentHours`) |
| `chat.invalid_attachment` | Đính kèm không tồn tại/không thuộc hội thoại/không phải của người gửi/đã dùng/ảnh sai loại |
| `chat.message_not_found` | `MarkRead` với `upToMessageId` không thuộc hội thoại |
| `chat.conflict` | Ghi đồng thời xung đột |
| `validation_failed` | Thiếu `type`, nội dung > 4000, `clientMessageId` > 64… (và các mã miền `chat.*` khác về nội dung tin) |

---

## 2. Thông báo — `/hubs/notifications`

Chỉ server đẩy, **không có phương thức client gọi lên**. Thông báo được lưu DB trong cùng giao dịch nghiệp vụ rồi đẩy tới
mọi kết nối của người nhận; offline vẫn xem qua REST `GET /api/notifications`, đánh dấu đã đọc qua
`POST /api/notifications/{id}/read` và `/read-all`.

### Sự kiện client

| Sự kiện | Payload |
|---|---|
| `NotificationReceived` | `NotificationDto` |
| `UnreadCountChanged` | `number` — số thông báo chưa đọc sau thay đổi (có thông báo mới, đánh dấu đã đọc) |

```ts
type NotificationDto = {
  id: Guid;
  type: "BookingPaid" | "BookingConfirmed" | "BookingRejected" | "BookingCancelled" | "BookingExpired"
      | "SessionReminder" | "SessionAutoCompleted" | "PayoutReleased" | "DisputeOpened" | "DisputeResolved"
      | "WithdrawalPaid" | "WithdrawalRejected" | "TutorProfileApproved" | "TutorProfileRejected" | "NewMessage"
      | "DocumentProcessed" | "DocumentFailed";
  title: string; body: string;     // tiếng Việt, dựng sẵn ở server
  data: {                          // id điều hướng; trường không liên quan vắng mặt/null
    bookingId?: Guid; sessionId?: Guid; conversationId?: Guid; messageId?: Guid;
    withdrawalId?: Guid; disputeId?: Guid; tutorProfileId?: Guid; count?: number;
    documentId?: Guid;             // DocumentProcessed/DocumentFailed: tài liệu học của trợ giảng AI
  };
  createdAt: DateTime; readAt: DateTime | null; isRead: boolean;
  updatedAt: DateTime;             // = createdAt lúc tạo; tăng mỗi lần gộp. Cùng `id` ⇒ upsert nếu updatedAt mới hơn
};
```

`NewMessage` chỉ tạo khi người nhận **không** mở `/hubs/chat` (tránh trùng với `MessageReceived`), gộp theo hội thoại. Gộp chỉ áp dụng cho thông báo **chưa đọc**; nếu người nhận vừa đọc thì tạo thông báo mới (`id` mới, `count = 1`). `createdAt` của bản gộp cũng được đẩy lên để nó nổi lên đầu danh sách.

### Mã lỗi
Không có phương thức nên không có mã lỗi hub; kết nối không token/token hết hạn bị từ chối ở bước bắt tay (401).

---

## 3. Phòng học — `/hubs/classroom`

Bảng trắng cộng tác + signaling WebRTC P2P 1-1 (R8–R10). Trước khi vào, client gọi REST
`GET /api/classroom/sessions/{sessionId}` để lấy thông tin buổi, đối phương, `iceServers`, `fallbackMeetingUrl` (link
phòng dự phòng ổn định, `null` nếu không cấu hình) và `canJoinFrom/canJoinUntil/canJoinNow`.

**Kiểm quyền theo kết nối.** `JoinSession` kiểm: người gọi là học viên/gia sư của booking `Confirmed`, buổi `Scheduled`,
và `now ∈ [startsAt − 15 phút, endsAt + 30 phút]` (cấu hình `Classroom:JoinBeforeMinutes/JoinAfterMinutes`). Sau đó server
ghi nhớ **kết nối này** đang ở phòng nào; mọi phương thức khác chỉ chạy khi `sessionId` khớp phòng mà chính kết nối đã join
(không tin `sessionId` từ client) và vẫn trong cửa sổ giờ. Mỗi kết nối ở tối đa một phòng.

**Giới hạn (theo người dùng + buổi học, không theo kết nối — mở nhiều kết nối không nhân hạn mức):** vẽ/undo ≤ 60 sự kiện/giây (`Classroom:DrawEventsPerSecond`), signal ≤ 50/giây (`Classroom:SignalEventsPerSecond`), **lưu ảnh chụp/xoá bảng 1 lần mỗi 10 giây** (`Classroom:PersistIntervalSeconds`). Tối đa 3 kết nối/người/phòng (`Classroom:MaxConnectionsPerUserInRoom`, vượt ⇒ `classroom.too_many_connections` khi `JoinSession`). Mỗi buổi giữ tối đa 50 ảnh chụp (`Classroom:MaxSnapshotsPerSession`; đầy thì xoá ảnh `Manual` cũ nhất), mỗi ảnh ≤ 2 MB JSON (`Classroom:MaxSnapshotKilobytes`) — bảng vượt trần dung lượng thì nét mới bị `classroom.board_full`. Toạ độ nét được server làm tròn 4 chữ số thập phân. Booking bị huỷ/từ chối/hoàn tiền giữa giờ ⇒ sau tối đa 30 giây (`Classroom:AvailabilityRecheckSeconds`) mọi thao tác trong phòng trả `classroom.session_unavailable`. Phòng quá giờ được job nền dọn (lưu ảnh chụp) kể cả khi không ai vào.

### Phương thức server (client gọi)

| Phương thức | Tham số | Trả về | Tác dụng |
|---|---|---|---|
| `JoinSession` | `sessionId: Guid` | `ClassroomJoinedDto` | Vào phòng; trả trạng thái bảng + người trong phòng. Người kia nhận `PeerJoined` (chỉ ở kết nối đầu tiên của mình). Gọi lại trên cùng kết nối là idempotent. Phòng đang trống mà CSDL có ảnh chụp ⇒ nạp lại từ ảnh chụp mới nhất (kể cả khi phòng vừa bị gỡ song song lúc kết nối lại — không bao giờ trả bảng trống giả) |
| `LeaveSession` | `sessionId: Guid` | — | Rời phòng; người kia nhận `PeerLeft` khi mình không còn kết nối nào trong phòng. Ngắt kết nối cũng tự rời phòng |
| `DrawStroke` | `sessionId: Guid`, `stroke: StrokeDto` | — | Thêm nét; **các kết nối khác** trong phòng nhận `StrokeDrawn` (người vẽ không nhận lại) |
| `UndoStroke` | `sessionId: Guid`, `strokeId: string` | — | Gỡ nét (của bất kỳ ai — bảng dùng chung); kết nối khác nhận `StrokeUndone` |
| `ClearBoard` | `sessionId: Guid` | — | Lưu ảnh chụp `Cleared` (nếu bảng có nét) rồi xoá sạch; kết nối khác nhận `BoardCleared` |
| `SaveSnapshot` | `sessionId: Guid` | `WhiteboardSnapshotDto` | Lưu ảnh chụp `Manual` trạng thái hiện tại; bảng chưa đổi từ lần lưu gần nhất ⇒ trả ảnh chụp gần nhất, không ghi CSDL |
| `SetBreakTimer` | `sessionId: Guid`, `{ studyMinutes: 1..120, breakMinutes: 1..60 }` | `BreakTimerDto` | **Chỉ gia sư** (`classroom.tutor_only`). Đặt/đặt lại đồng hồ giải lao, chu kỳ bắt đầu lại từ "học" ngay lúc gọi; mọi kết nối nhận `BreakTimerChanged`. Trạng thái chỉ trong bộ nhớ, `JoinSession` trả trong `breakTimer`. ≤ 2 lần/giây |
| `StopBreakTimer` | `sessionId: Guid` | `BreakTimerDto` (`running = false`) | Chỉ gia sư; dừng đồng hồ, mọi kết nối nhận `BreakTimerChanged` |
| `SendReaction` | `sessionId: Guid`, `kind: string` | — | Thả cảm xúc nhanh; học viên gửi mọi loại, gia sư chỉ `lower_hand` (`classroom.reaction_not_allowed`). ≤ 3 lần/giây (`classroom.rate_limited`); kết nối khác nhận `ReactionReceived` |
| `LowerHandOf` | `sessionId: Guid`, `studentId: Guid` | — | Lớp học nhóm (Đợt 3): gia sư hạ tay **một** học viên; kết nối khác nhận `ReactionReceived` kind `lower_hand` + `targetUserId`. Học viên gọi ⇒ `classroom.reaction_not_allowed` |
| `SetLectureRecording` | `sessionId: Guid`, `recording: bool` | `{ sessionId, recording }` | **Chỉ gia sư** (`classroom.lecture_tutor_only`). Bật/tắt ghi lời giảng; mọi kết nối nhận `LectureRecordingChanged`. Khúc âm thanh tải qua REST `POST /api/classroom/sessions/{id}/lecture/chunks` (WAV 16 kHz mono ≤ 30 s, ≤ 1 khúc/3 s), đọc lại qua `GET …/lecture` |
| `SendSignal` | `sessionId: Guid`, `signal: SignalRequest` | — | Chuyển tín hiệu WebRTC **chỉ giữa các kết nối giữ video**. Lớp nhóm (Đợt 3, mesh): `signal.toUserId` ⇒ chỉ tới kết nối giữ video của người đó (người ngoài phòng/chính mình ⇒ không ai nhận); bỏ trống ⇒ tới mọi người khác như 1-1. Đổi thiết bị ở lớp nhóm: máy bị thay nhận `hangup(displaced)` từ từng người: mỗi người một kết nối giữ video = kết nối vào phòng gần nhất. Tín hiệu từ thiết bị cũ của cùng người bị bỏ (không lỗi); đối phương chưa vào ⇒ không gửi tới ai. Đổi thiết bị giữ video (vào thêm máy, hoặc máy giữ video rời khi còn máy khác) ⇒ server gửi `SignalReceived(hangup)` "từ" người đổi tới đối phương, `hangup` "từ" đối phương tới máy bị thay, và khi video trả về máy cũ thì gửi thêm `PeerJoined` cho đối phương để họ gọi lại (2026-11-28) |

```ts
type StrokeDto = {
  id: string;            // client sinh, 1–64 ký tự [A-Za-z0-9_.:-], duy nhất trong phòng
  tool: "pen" | "highlighter" | "eraser" | "line" | "rect" | "ellipse" | "text";
  color: string;         // "#RRGGBB"
  width: number;         // 1–50
  points: [number, number][]; // 1–2000 điểm, toạ độ chuẩn hoá 0..1 theo khung bảng (line/rect/ellipse: [đầu, cuối])
  text?: string | null;  // chỉ với tool "text": bắt buộc, ≤ 500 ký tự (văn bản thuần — client tự escape); tool khác phải null
};
type SignalRequest = {
  type: "offer" | "answer" | "ice" | "hangup";
  payload?: unknown;     // JSON tuỳ ý (vd. { sdp } hoặc RTCIceCandidateInit), ≤ 16 KB UTF-8
};
type ClassroomJoinedDto = {
  sessionId: Guid;
  strokes: StrokeDto[];                                  // theo thứ tự vẽ
  participants: { userId: Guid; fullName: string }[];    // gồm cả mình, mỗi người một dòng
};
type WhiteboardSnapshotDto = { id: Guid; strokeCount: number; createdAt: DateTime };
```

Nét vẽ người khác gửi ngay lúc mình đang join có thể vừa nằm trong `strokes` trả về vừa tới qua `StrokeDrawn` — bỏ trùng
theo `stroke.id`.

### Sự kiện client

| Sự kiện | Payload |
|---|---|
| `PeerJoined` | `{ sessionId: Guid, userId: Guid, fullName: string }` |
| `PeerLeft` | `{ sessionId: Guid, userId: Guid }` |
| `StrokeDrawn` | `{ sessionId: Guid, userId: Guid, stroke: StrokeDto }` |
| `StrokeUndone` | `{ sessionId: Guid, userId: Guid, strokeId: string }` |
| `BoardCleared` | `{ sessionId: Guid, userId: Guid }` |
| `SignalReceived` | `{ sessionId: Guid, fromUserId: Guid, type: "offer" \| "answer" \| "ice" \| "hangup", payload: unknown \| null }` |
| `BreakTimerChanged` | `BreakTimerDto { sessionId, running: bool, studyMinutes: int, breakMinutes: int, startedAt: DateTimeOffset \| null, setByUserId: Guid \| null, serverNow: DateTimeOffset }` — tới **mọi** kết nối trong phòng (kể cả người gọi). Client tự tính pha: `elapsed = (giờ máy + (serverNow − giờ máy lúc nhận)) − startedAt`; chu kỳ = học + nghỉ, bắt đầu bằng học (2026-11-28) |
| `ReactionReceived` | `{ sessionId, fromUserId, kind: "understood" | "slow_down" | "raise_hand" | "lower_hand", at, targetUserId? }` — tới các kết nối khác trong phòng (2026-11-28); `targetUserId` = học viên bị gia sư hạ tay ở lớp nhóm (Đợt 3)\| "slow_down" \| "raise_hand" \| "lower_hand", at }` — tới các kết nối khác trong phòng (2026-11-28) |
| `LectureRecordingChanged` | `{ sessionId, recording: bool }` — gia sư bật/tắt ghi lời giảng, tới mọi kết nối; `JoinSession` trả `lectureRecording` (Đợt 2) |
| `LectureSegmentAdded` | `{ id, sessionId, startedAt, endedAt, text }` — đoạn lời giảng vừa chép xong bằng Whisper cục bộ (phát sau khi lưu CSDL) |

### Mã lỗi

| Mã | Khi nào |
|---|---|
| `classroom.session_not_found` | Buổi không tồn tại **hoặc** người gọi không phải học viên/gia sư của booking (chống IDOR; REST trả 404) |
| `classroom.session_unavailable` | Booking chưa/không còn `Confirmed` hoặc buổi không còn `Scheduled` (REST trả 400) |
| `classroom.outside_window` | Ngoài cửa sổ vào lớp (khi join, hoặc phòng đã quá `endsAt + 30 phút` khi thao tác) |
| `classroom.not_joined` | Kết nối chưa join phòng của `sessionId` này (gọi trước `JoinSession`, sau `LeaveSession`, hoặc gửi vào phòng khác) |
| `classroom.already_in_session` | Kết nối đang ở phòng của buổi khác — `LeaveSession` trước |
| `classroom.duplicate_stroke` | Trùng `stroke.id` |
| `classroom.board_full` | Phòng đã có 5000 nét hoặc 200 000 điểm — lưu + xoá bảng để vẽ tiếp |
| `classroom.stroke_not_found` | `UndoStroke` với id không có trên bảng |
| `classroom.too_many_connections` | Người này đã có đủ 3 kết nối trong phòng (429) |
| `classroom.snapshot_too_large` | Ảnh chụp vượt 2 MB (`SaveSnapshot`/`ClearBoard`) |
| `classroom.rate_limited` | Vượt giới hạn sự kiện/giây |
| `validation_failed` | Nét/tín hiệu sai định dạng: tool/màu/độ dày/số điểm/toạ độ ngoài 0..1/chữ, loại signal, payload > 16 KB |

### Ảnh chụp bảng trắng

Bảng `whiteboard_snapshots` (`reason`: `Manual`, `Cleared`, `RoomClosed`; `data` jsonb `{"version":1,"strokes":[...]}`)
— lưu khi `SaveSnapshot`, trước khi `ClearBoard`, và khi người cuối rời phòng (hoặc phòng bị dọn vì quá giờ) nếu còn
thay đổi chưa lưu. Trạng thái trực tiếp chỉ nằm trong bộ nhớ một instance (đủ cho Render free; nhiều instance cần backplane).

### Luồng WebRTC gợi ý

1. Cả hai `GET /api/classroom/sessions/{id}` → tạo `RTCPeerConnection({ iceServers })`.
2. `JoinSession`; người vào **sau** (thấy đối phương trong `participants`) tạo offer → `SendSignal({type:"offer", payload:{sdp}})`.
3. Bên kia nhận `SignalReceived(offer)` → `SendSignal({type:"answer", ...})`; hai bên trao `ice` khi có candidate.
4. Kết thúc: `SendSignal({type:"hangup"})` rồi `LeaveSession`. Không kết nối được P2P ⇒ mở `fallbackMeetingUrl`.

**Định dạng `payload` client web dùng (GD5 — mobile phải dùng y hệt để gọi được với web):**
`offer`/`answer` ⇒ `{ description: { type: "offer" | "answer", sdp: string } }`; `ice` ⇒
`{ candidate: RTCIceCandidateInit }` (`candidate`, `sdpMid`, `sdpMLineIndex`, `usernameFragment`); `hangup` ⇒ không
payload. Web dùng *perfect negotiation* (học viên `polite`, gia sư `impolite`) nên **cả hai bên** có thể gửi offer
(không chỉ người vào sau); tín hiệu được xử lý tuần tự theo thứ tự nhận. Bên không có camera/micro vẫn thêm
transceiver `recvonly` để nhận video đối phương.

### Kiểm tra nhanh trong lớp (Đợt 4)

- **Bắt đầu (REST):** `POST /api/classroom/sessions/{id}/live-quiz` — chỉ gia sư, trong cửa sổ giờ. AI cục bộ soạn **3 câu** từ
  lời giảng 10 phút gần nhất (`source: "lecture"`), chưa có thì từ tài liệu + bảng trắng + lời giảng cả buổi (`"materials"`);
  không có gì ⇒ 400 `classroom.live_quiz_no_source`; đang soạn/đang chạy ⇒ 409 `classroom.live_quiz_active`. Trả `LiveQuizDto`
  **kèm đáp án** (chỉ gia sư); cả phòng nhận `LiveQuizStarted` **không** kèm đáp án. Quiz được lưu thành học liệu của gia sư.
- **Lịch cố định** (client tự tính từ `startsAt` + `serverNow`): đếm ngược 5 s ⇒ mỗi câu 20 s trả lời + 6 s xem đáp án;
  `questions[i].opensAt/closesAt` có sẵn. `endsAt` sớm hơn nếu gia sư dừng.
- **Hub:** `AnswerLiveQuiz(sessionId, quizId, questionIndex, choice)` (học viên, 1 lần/câu, trong `[opensAt, closesAt)`) ⇒
  `{ correct, points, totalScore }` — điểm theo luật Quiz Battle (đúng 100 + thưởng tốc độ ≤ 50); cả phòng nhận
  `LiveQuizScoresChanged { leaderboard[{userId,name,score,correctCount,rank}], answeredCounts[] }`.
  `GetLiveQuiz(sessionId)` ⇒ trạng thái gần nhất (giữ 30 phút) hoặc `null`; đáp án + giải thích chỉ có ở câu **đã đóng**.
  `StopLiveQuiz(sessionId)` (gia sư) ⇒ cả phòng nhận `LiveQuizEnded { quizId, endedAt }`.
- Mã lỗi: `classroom.live_quiz_tutor_only`, `live_quiz_students_only`, `live_quiz_not_found`, `live_quiz_not_open`,
  `live_quiz_already_answered`, `live_quiz_invalid_choice`. Trạng thái chỉ trong bộ nhớ (khởi động lại API thì mất).

### Khách vào lớp bằng mã QR (Đợt 16, ADR 0028) — `/hubs/classroom-guest?guest=<token>`

- **REST (gia sư của buổi, trong cửa sổ giờ):** `POST|GET|DELETE /api/classroom/sessions/{id}/guest-invite`.
  - `POST {minutes?, maxGuests?}` trả `{code, joinPath, joinUrl, expiresAt, maxGuests, guests[]}`.
  - Học viên gọi thì nhận 403 `classroom.guest_tutor_only`; người ngoài nhận 404.
- **REST ẩn danh:** `POST /api/classroom/guest/join {code, name}` trả `{token, guestId, name, sessionId, title, subjectName, tutorName, expiresAt}`.
  - Mã sai, hết hạn hay đã thu hồi: 404 `classroom.guest_invite_not_found`.
  - Đủ khách: 409 `classroom.guest_invite_full`.
  - Tên hoặc mã sai dạng: 400. Quá nhanh: 429.
- **Hub khách — phương thức:**
  - `Join()` trả thông tin lớp và `liveQuiz`.
  - `GetLiveQuiz()`.
  - `SendReaction(kind)`, với `kind` là `understood` hoặc `slow_down`. Phòng học nhận `GuestReactionReceived {guestId, name, kind, at}`.
  - `AnswerLiveQuiz(quizId, questionIndex, choice)`. Phòng học nhận `LiveQuizScoresChanged`, khách nhận `GuestLiveQuizScoresChanged`.
- **Hub khách — sự kiện:** `GuestLiveQuizStarted`, `GuestLiveQuizScoresChanged`, `GuestLiveQuizEnded`, `GuestSessionEnded`.
  - Token sai hoặc hết hạn: server cắt kết nối, hoặc lời gọi lỗi `classroom.guest_unauthorized`.

### Hỏi đáp ẩn danh + máy chiếu (Đợt 17)

- **Phòng học — phương thức:** `AskQuestion(sessionId, text)` (học viên; gia sư ⇒ `classroom.qna_students_only`), `LikeQuestion(sessionId, questionId, like)` trả `{qna, liked[]}`, `ModerateQuestion(sessionId, questionId, "answered"|"unanswered"|"hidden")` (chỉ gia sư ⇒ `classroom.qna_tutor_only`), `GetQna(sessionId)`.
- **Hub khách — phương thức:** `AskQuestion(text)`, `LikeQuestion(questionId, like)`; `Join()` trả thêm `qna: {qna, liked[]}` và `presenter`.
- **Sự kiện:** phòng học nhận `QnaChanged {sessionId, questions[]}`, khách + máy chiếu nhận `GuestQnaChanged`. Mỗi câu `{id, text, likes, answered, fromGuest, createdAt}` — **không có tên người hỏi**. Thứ tự: chưa trả lời → nhiều thích → cũ trước.
- **Giới hạn:** câu 3–200 ký tự, lọc từ ngữ không phù hợp (`classroom.qna_question_invalid`), mỗi người 1 câu / 10 giây (`classroom.qna_too_fast`), tối đa 100 câu mỗi buổi (`classroom.qna_full`), 4 thao tác/giây.
- **Máy chiếu:** `POST /api/classroom/guest/present {code}` (ẩn danh, rate limit như join) trả `{token, sessionId, code, title, subjectName, tutorName, expiresAt}`. Vé nối hub khách ở chế độ chỉ xem: không tính vào số khách, không lên bảng xếp hạng, gọi `AskQuestion`/`LikeQuestion`/`SendReaction`/`AnswerLiveQuiz` ⇒ `classroom.guest_unauthorized`. Tối đa 3 vé mỗi lời mời; thu hồi lời mời là vé hết. Vé không lưu DB — trang trình chiếu tự lấy vé mới bằng mã.

### Bình chọn nhanh (Đợt 17)

- **Phòng học — phương thức:** `StartPoll(sessionId, question, options[])` (chỉ gia sư ⇒ `classroom.poll_tutor_only`; mở mới thay bình chọn đang có), `VotePoll(sessionId, pollId, index)` (học viên; gia sư ⇒ `classroom.poll_students_only`; đổi được khi còn mở), `ClosePoll(sessionId, pollId)` (gia sư), `GetPoll(sessionId)`. Mọi phương thức trả `PollStateDto {sessionId, poll, myVote}` (`poll` = `null` khi chưa mở).
- **Hub khách — phương thức:** `VotePoll(pollId, index)`; `Join()` trả thêm `poll: PollStateDto`. Vé máy chiếu gọi `VotePoll` ⇒ `classroom.guest_unauthorized`.
- **Sự kiện:** phòng học nhận `PollChanged`, khách + máy chiếu nhận `GuestPollChanged`, cùng `PollDto {sessionId, pollId, question, options[{index, text, votes}], totalVotes, closed, createdAt}` — **không có ai chọn gì**. Client giữ `myVote` của mình từ kết quả `VotePoll`/`GetPoll`; `pollId` đổi ⇒ bỏ `myVote` cũ.
- **Giới hạn:** câu hỏi 3–120 ký tự, 2–4 lựa chọn khác nhau (không phân biệt hoa thường), mỗi lựa chọn ≤ 60 ký tự, lọc từ ngữ không phù hợp (`classroom.poll_invalid`); sai `pollId`/chỉ số ⇒ `classroom.poll_not_found`; đã đóng ⇒ `classroom.poll_closed`; chung giới hạn 4 thao tác/giây với hỏi đáp. Nằm trong bộ nhớ, dọn sau 6 giờ không hoạt động.
- **Máy chiếu:** cột giữa hiện hoạt động mới nhất — bình chọn mở sau kiểm tra nhanh thì hiện kết quả bình chọn, kiểm tra nhanh mới hơn thì hiện bảng xếp hạng.

### Nhắc treo máy (ADR 0030)

- **Phương thức:**
  - `SetAttendanceWatch(sessionId, {cameraMinutes?, idleMinutes?, appExit?})`: chỉ gia sư (`classroom.attendance_tutor_only`). Mỗi mục 1–60 phút, `null` = không theo dõi mục đó; `appExit` (mặc định `false`) = báo khi học viên rời app. Không chọn mục nào = tắt. Trả `AttendanceWatchDto`. Đổi ngưỡng ⇒ xoá báo cáo cũ, máy học viên đếm lại từ đầu. Chung giới hạn 2 lần/giây với `SetBreakTimer`.
  - `ReportAttendance(sessionId, {camera, cameraSeconds, idle, idleSeconds, leftApp?, leftSeconds?})`: chỉ học viên, về chính mình (`classroom.attendance_students_only`). `camera` là `ok`, `away` (bật camera nhưng không thấy khuôn mặt quá ngưỡng), `off` (quá ngưỡng và camera đang tắt) hoặc `unavailable` (máy không nhận diện được). `*Seconds` = đã kéo dài bao lâu, 0–86400. `leftApp` gửi **ngay** khi app ra nền; khoảng chờ 10 giây trước khi cảnh báo do máy gia sư tính, vì hệ điều hành có thể dừng app ở nền. Gửi khi đổi trạng thái và nhắc lại mỗi 60 giây. Báo cáo khi gia sư đã tắt theo dõi, hoặc từ thiết bị không còn giữ video, bị bỏ qua êm. ≤ 3 lần/giây.
  - `GetAttendance(sessionId)` trả `{watch: AttendanceWatchDto, students: StudentAttendanceDto[]}`; `students` luôn rỗng với học viên. Gọi sau `JoinSession` và mỗi lần nối lại.
- **Sự kiện:**
  - `AttendanceWatchChanged`: `AttendanceWatchDto {sessionId, enabled, cameraMinutes|null, idleMinutes|null, appExit, revision}`, tới **mọi** kết nối trong phòng (học viên phải biết mình đang được theo dõi). `revision` tăng dần: bỏ gói có số nhỏ hơn hoặc bằng số đang giữ.
  - `StudentAttendanceChanged`: `StudentAttendanceDto {sessionId, userId, camera, cameraSeconds, idle, idleSeconds, leftApp, leftSeconds, ageSeconds}`, **chỉ tới gia sư**. `ageSeconds` = báo cáo đã cũ bao lâu lúc server gửi; quá 150 giây không có báo cáo mới thì coi là mất tín hiệu, trừ khi báo cáo cuối là `leftApp`.
- Không có ảnh nào đi qua server. Trạng thái chỉ trong bộ nhớ phòng; học viên rời hẳn phòng thì xoá báo cáo của họ, **trừ** báo cáo `leftApp` (app ở nền quá 30 giây tự ngắt kết nối) — báo cáo đó xoá khi họ vào lại. Client web chưa hỗ trợ.

---

## 4. Quiz Battle — `/hubs/quiz-battle`

Đấu trắc nghiệm realtime 1–1 giữa hai **học viên** (`Student`; Tutor/Admin ⇒ 403 ở bước bắt tay). **Phòng** tạo và vào bằng REST,
**trận** chạy qua hub; server điều khiển mọi thứ theo **đồng hồ server** (client chỉ hiển thị đếm ngược từ `deadline`/`serverTime`).
Mặc định 5 câu/trận, 20 giây/câu (`QuizBattle:*`, xem README). Không có `matchId` trong `Ready`/`SubmitAnswer`: server nhớ phòng của
**kết nối** (`JoinMatch` trước, mỗi kết nối một trận); người không phải người chơi của trận ⇒ `quiz_battle.match_not_found` và không bao giờ
được thêm vào group nhận sự kiện (chống IDOR).

**Trạng thái sống chỉ nằm trong bộ nhớ của MỘT instance** (như bảng trắng/presence; nhiều instance cần sticky session hoặc backplane +
chuyển trạng thái phòng sang nơi dùng chung). CSDL chỉ giữ vòng đời + **kết quả cuối**, ghi một lần trong một giao dịch (trận, điểm/hạng,
đáp án từng câu, XP, huy hiệu); `MatchFinished` chỉ phát **sau khi** đã commit. Server khởi động lại giữa trận ⇒ trận `InProgress` mồ côi
được đóng `Abandoned` (`ServerError`, không XP) lần kế có người vào.

### 4.1 REST (đều `Student`; 401 chưa đăng nhập, 403 sai vai trò; rate limit `write` ⇒ 429)

| Method | Route | Body → Phản hồi |
|---|---|---|
| GET | `/api/quiz-battle/subjects` | → `QuizBattleSubjectDto[]` — môn đủ câu hỏi để chơi |
| POST | `/api/quiz-battle/matches` | `{ subjectKey?: string \| null }` → `MatchTicketDto` (200) — tạo phòng **riêng**, `status: "Waiting"` |
| POST | `/api/quiz-battle/matches/join` | `{ code: string }` → `MatchTicketDto` — vào bằng mã (không phân biệt hoa/thường); đã ở trong phòng ⇒ trả lại vé hiện tại |
| POST | `/api/quiz-battle/matches/quick` | `{ subjectKey?: string \| null }` → `MatchTicketDto` — ghép nhanh: vào phòng chờ công khai cùng môn (cũ nhất trước) hoặc tạo phòng công khai và chờ (`opponent: null`) |
| GET | `/api/quiz-battle/matches/mine?page=&pageSize=` | → `PagedResult<MyMatchDto>` — lịch sử của tôi (cả đang chờ/đang chơi), mới nhất trước |
| GET | `/api/quiz-battle/leaderboard?period=week\|all&page=&pageSize=` | → `PagedResult<LeaderboardEntryDto>`; `period` mặc định `all`, `week` = 7 ngày gần nhất; sai ⇒ 400 `validation_failed` |
| GET/POST/PUT | `/api/admin/quiz-battle/questions[/{id}]`, `POST .../{id}/deactivate` | `Admin` — ngân hàng câu hỏi (xem dưới) |

```ts
type MatchTicketDto = {
  matchId: Guid; code: string;                 // mã 6 ký tự [A-HJ-NP-Z2-9] (không có I, O, 0, 1)
  subjectKey: string | null; questionCount: number;
  status: "Waiting" | "InProgress" | "Finished" | "Abandoned";
  isHost: boolean;
  opponent: { userId: Guid; displayName: string } | null;   // null khi phòng còn thiếu người
  createdAt: DateTime;
};
type MyMatchDto = {
  matchId: Guid; code: string; subjectKey: string | null;
  status: "Waiting" | "InProgress" | "Finished" | "Abandoned";
  endReason: "Completed" | "OpponentDisconnected" | "Expired" | "ServerError" | null;
  createdAt: DateTime; finishedAt: DateTime | null;
  opponent: { userId: Guid; displayName: string } | null;
  myScore: number; opponentScore: number | null;
  outcome: "Win" | "Loss" | "Draw" | null;     // null khi chưa kết thúc hoặc hết hạn/lỗi server
};
type LeaderboardEntryDto = {                    // không có email/id người dùng
  rank: number; displayName: string; wins: number; matches: number; totalScore: number; isMe: boolean;
};
type QuizBattleSubjectDto = { key: string; name: string; questionCount: number };
type AdminQuizBattleQuestionDto = {
  id: Guid; subjectKey: string; gradeLevelKey: string | null; text: string; options: string[4];
  correctIndex: number; explanation: string; isActive: boolean; createdAt: DateTime;
};
```

Ví dụ `POST /api/quiz-battle/matches/join` `{ "code": "K7M2QX" }` ⇒
`{ "matchId": "0194…", "code": "K7M2QX", "subjectKey": "toan", "questionCount": 5, "status": "Waiting", "isHost": false,
"opponent": { "userId": "0194…", "displayName": "Lan" }, "createdAt": "2026-11-23T10:00:00+00:00" }`.

Xếp hạng theo số trận thắng giảm dần, rồi tổng điểm; **chỉ tính trận `Finished`** (chơi hết các câu) — trận bỏ dở/hết hạn không tính.
Giới hạn: tối đa 3 trận đang mở (chờ/đang chơi) mỗi người (`QuizBattle:MaxOpenMatchesPerUser`); phòng chờ/trận quá 15 phút (`QuizBattle:StaleMinutes`)
tự hết hạn (`Abandoned`, `Expired`) và nhả suất.

**Admin** (`Admin`; Student ⇒ 403): `GET /api/admin/quiz-battle/questions?subjectKey=&isActive=&page=&pageSize=` (`PagedResult<AdminQuizBattleQuestionDto>`);
`POST` `{ subjectKey, gradeLevelKey?, text (≤500), options: string[4] (khác nhau, ≤200), correctIndex 0–3, explanation (≤500), isActive? }` ⇒ 201;
`PUT /{id}` cùng body (`isActive` bỏ trống thì giữ nguyên) ⇒ 200; `POST /{id}/deactivate` ⇒ 200 (không xoá cứng vì đáp án các trận cũ trỏ về câu hỏi).

### 4.2 Phương thức server (client gọi)

| Phương thức | Tham số | Trả về | Tác dụng |
|---|---|---|---|
| `JoinMatch` | `matchId: Guid` | `MatchStateDto` | Vào phòng (phải là người chơi của trận). Idempotent; **vào lại giữa trận** (mất mạng) trả câu hỏi đang mở + `hasAnsweredCurrent` để chơi tiếp. Trận đã kết thúc ⇒ trả `status` + `result` đã lưu. Người khác trong phòng nhận `PlayerPresenceChanged` |
| `Ready` | — | — | Báo sẵn sàng; đủ **hai** người và cả hai sẵn sàng ⇒ chọn câu hỏi, `MatchStarted`, sau đếm ngược (mặc định 3 s) phát câu đầu. Mất kết nối khi chưa bắt đầu ⇒ phải `Ready` lại |
| `SubmitAnswer` | `questionIndex: number`, `choice: number` (0–3) | `AnswerAckDto` | Nộp đáp án cho câu đang mở — **chỉ lần đầu** của mỗi người, kiểm hạn theo đồng hồ server. Không trả đúng/sai (chỉ lộ ở `QuestionResult`) |
| `LeaveMatch` | — | — | Rời phòng; giữa trận tính như mất kết nối (quá hạn chờ nối lại ⇒ xử thua) |

Điểm mỗi câu: **đúng = 100 + thưởng tốc độ** `floor(50 × thờiGianCònLại / thờiGianCâu)` (0–50); sai, bỏ trống, hết giờ = 0. Câu đóng khi cả hai
đã trả lời hoặc hết giờ; 4 s sau (mặc định) phát câu kế. Điểm bằng nhau ⇒ hoà (không ai thắng).

**Mất kết nối giữa trận**: người chơi hết kết nối > 30 s (`QuizBattle:DisconnectGraceSeconds`) mà chưa nối lại ⇒ trận `Abandoned` (`reason: "OpponentDisconnected"`),
người còn lại thắng (`winnerUserId`), **không cộng XP** và không tính vào bảng xếp hạng; đối thủ nhận `MatchFinished`. Nối lại trong hạn ⇒ huỷ đếm.
Phòng chờ (chưa bắt đầu) không bị xử thua khi ngắt kết nối (chủ phòng có thể rời đi gửi mã rồi quay lại).

```ts
type MatchStateDto = {
  matchId: Guid; code: string; subjectKey: string | null; questionCount: number;
  status: "Waiting" | "InProgress" | "Finished" | "Abandoned";
  players: { userId: Guid; displayName: string; connected: boolean; ready: boolean; score: number }[];
  currentQuestion: QuestionStartedDto | null;  // câu đang mở (InProgress)
  hasAnsweredCurrent: boolean;
  serverTime: DateTime;                        // đồng hồ server lúc trả lời — để hiệu chỉnh lệch giờ khi đếm ngược
  result: MatchFinishedDto | null;             // chỉ khi Finished/Abandoned
};
type AnswerAckDto = { questionIndex: number; receivedAt: DateTime };
```

### 4.3 Sự kiện client (server đẩy)

Mọi sự kiện của phòng gửi tới **group của trận** (cả hai người chơi, gồm cả người vừa gây ra sự kiện — client bỏ qua `userId` của mình khi cần),
ngoại trừ `OpponentJoined` (chỉ chủ phòng, mọi kết nối của họ).

| Sự kiện | Payload |
|---|---|
| `OpponentJoined` | `{ matchId, userId, displayName }` — có người vào phòng bằng mã/ghép nhanh (sau khi REST commit) |
| `PlayerPresenceChanged` | `{ matchId, userId, connected: boolean }` |
| `PlayerReady` | `{ matchId, userId }` |
| `MatchStarted` | `{ matchId, startedAt, questionCount, firstQuestionAt }` — câu đầu phát lúc `firstQuestionAt` |
| `QuestionStarted` | `QuestionStartedDto` — **không có đáp án đúng** |
| `OpponentAnswered` | `{ matchId, questionIndex, userId }` — đã trả lời (không lộ lựa chọn) |
| `QuestionResult` | `QuestionResultDto` |
| `MatchFinished` | `MatchFinishedDto` — sau khi đã lưu CSDL |

```ts
type QuestionStartedDto = {
  matchId: Guid; index: number; total: number;       // index từ 0
  text: string; options: string[4];
  startedAt: DateTime; deadline: DateTime;           // UTC; deadline = startedAt + durationSeconds
  durationSeconds: number;                           // mặc định 20
};
type QuestionResultDto = {
  matchId: Guid; index: number; correctIndex: number; explanation: string;
  players: { userId: Guid; choice: number | null; correct: boolean; points: number; score: number }[]; // score = tổng tới hết câu này
};
type MatchFinishedDto = {
  matchId: Guid;
  status: "Finished" | "Abandoned";
  reason: "Completed" | "OpponentDisconnected" | "Expired" | "ServerError";
  winnerUserId: Guid | null;                          // null khi hoà (isDraw) hoặc lỗi server
  isDraw: boolean;
  players: { userId: Guid; displayName: string; score: number; correctCount: number; rank: number; isWinner: boolean }[];
};
```

Ví dụ `QuestionResult`: `{ "matchId": "0194…", "index": 0, "correctIndex": 1, "explanation": "2x = 14 − 6 = 8 nên x = 4.",
"players": [ { "userId": "0194…", "choice": 1, "correct": true, "points": 125, "score": 125 }, { "userId": "0194…", "choice": null,
"correct": false, "points": 0, "score": 0 } ] }`.

Thứ tự điển hình: `PlayerReady`×2 → `MatchStarted` → (`QuestionStarted` → `OpponentAnswered`* → `QuestionResult`) × 5 → `MatchFinished`.
Client dựng đếm ngược từ `deadline − serverTime` (không tin đồng hồ máy). Quá `deadline` mà chưa nhận `QuestionResult` thì chờ — server luôn phát.

### 4.4 Gamification

Trận **chơi hết** (`Finished`): mỗi người +10 XP (`QuizBattlePlayed`), người thắng thêm +25 XP (`QuizBattleWon`), `ref_id` = `matchId` nên
idempotent; hoà không có `QuizBattleWon`; thắng trận đầu nhận huy hiệu `first_battle_win` (chỉ danh mục huy hiệu của học viên). Trận
`Abandoned` không cộng XP. Hai giá trị `kind` mới (`QuizBattlePlayed`, `QuizBattleWon`) xuất hiện trong `recent` của `GET /api/gamification/me`.

### 4.5 Mã lỗi

| Mã | Khi nào |
|---|---|
| `quiz_battle.match_not_found` | Trận/mã không tồn tại **hoặc** người gọi không phải người chơi (hub: chống IDOR; REST join: 404) |
| `quiz_battle.match_unavailable` | (REST 409) Phòng đã bắt đầu/kết thúc/hết hạn, không còn nhận người |
| `quiz_battle.match_full` | (REST 409) Phòng đủ hai người, hoặc thua cuộc đua giành ghế khi vào song song |
| `quiz_battle.cannot_join_own` | (REST 400) Tự vào phòng của mình — không tự đấu chính mình |
| `quiz_battle.too_many_open_matches` | (REST 429) Đã có 3 trận đang mở |
| `quiz_battle.not_enough_questions` | (REST/hub 409) Môn chưa đủ câu hỏi cho một trận (≥ 5 câu hoạt động) |
| `quiz_battle.code_collision` | (REST 409, cực hiếm) Không sinh được mã phòng — thử lại |
| `quiz_battle.not_joined` | Kết nối chưa `JoinMatch` (hoặc đã `LeaveMatch`/trận đã kết thúc) |
| `quiz_battle.already_in_match` | Kết nối đang ở trận khác — `LeaveMatch` trước |
| `quiz_battle.already_started` | `Ready` khi trận đã bắt đầu |
| `quiz_battle.not_in_progress` | `SubmitAnswer` khi trận chưa bắt đầu |
| `quiz_battle.question_closed` | `SubmitAnswer` sai `questionIndex`, câu chưa mở/đã đóng, hoặc **quá hạn** (đồng hồ server) |
| `quiz_battle.already_answered` | Đã nộp đáp án cho câu này (chỉ lần đầu được tính) |
| `quiz_battle.rate_limited` | (hub) Quá 20 thao tác / 10 giây / người (`JoinMatch`, `Ready`, `SubmitAnswer` dùng chung) |
| `validation_failed` | `choice` ngoài 0–3; REST: khoá môn/mã phòng/`period` sai dạng |
| `quiz_battle.question_not_found`, `quiz_battle.question_duplicate`, `quiz_battle.invalid_*` | (Admin) câu hỏi không có (404) / trùng nội dung (409) / dữ liệu sai (400) |
