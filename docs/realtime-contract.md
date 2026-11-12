# Hợp đồng sự kiện realtime (SignalR)

OpenAPI không mô tả hub, nên tài liệu này là hợp đồng giữa backend và client web/mobile. Nguồn sự thật là code:
`backend/src/TutorPlatform.Api/Hubs/*` (phương thức server, interface client có kiểu `I*HubClient`),
`Application/Common/Realtime/RealtimeEvents.cs` (tên sự kiện) và DTO trong `Application/{Chat,Notifications,Classroom}`.
Đổi tên phương thức/sự kiện/trường là **phá client**.

## Quy ước chung

| Mục | Giá trị |
|---|---|
| Hub | `/hubs/chat`, `/hubs/notifications`, `/hubs/classroom` — đều `[Authorize]` |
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
| `SendSignal` | `sessionId: Guid`, `signal: SignalRequest` | — | Chuyển tín hiệu WebRTC **chỉ tới các kết nối của đối phương** đang trong phòng (đối phương chưa vào ⇒ không gửi tới ai) |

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
