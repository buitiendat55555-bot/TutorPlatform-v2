# Sơ đồ thực thể – liên kết (ERD)

Sơ đồ toàn hệ thống TutorPlatform (PostgreSQL 17 + pgvector). Tên bảng/cột dạng `snake_case` (EF Core + `EFCore.NamingConventions`).
Mọi bảng chỉ được tạo/sửa bằng **EF Core migration** ở giai đoạn tương ứng. Bảng giai đoạn 1–2 khớp schema thực tế (migration `InitialSchema`, `UniqueNormalizedEmail`, `Phase2TutorBusiness`, `BookingConcurrencyToken`, `TutorProfileConcurrencyToken`), giai đoạn 3 khớp migration `Phase3Payments`, `PaymentProviderResponse`, `WithdrawalPayoutReference`, giai đoạn 4 khớp migration `Phase4Realtime`; bảng giai đoạn 7 trở đi là thiết kế đích, sẽ chỉnh khi làm.

## Quy ước chung
- Khoá chính `id uuid` (UUID v7, sinh ở ứng dụng); bảng nối dùng khoá ghép.
- Thời gian `timestamptz` (UTC, `DateTimeOffset`), hiển thị theo `Asia/Ho_Chi_Minh`.
- Tiền `numeric(18,2)` (`decimal`, VND nguyên) — không dùng số thực.
- Enum lưu dạng chuỗi/số nguyên nhỏ; cột trạng thái có index khi dùng để lọc.
- Bảng có `created_at`/`updated_at` gán tự động khi lưu (`IAuditable`).

## Bảng theo giai đoạn

| Giai đoạn | Bảng |
|---|---|
| 1 – Nền backend | `users`, `roles`, `user_roles`, `user_logins`, `user_claims`, `user_tokens`, `role_claims` (ASP.NET Identity), `refresh_tokens`, `student_profiles`, `tutor_profiles`, `subjects`, `grade_levels`, `tutor_subjects`; bật extension `vector` |
| 2 – Nghiệp vụ gia sư | `tutor_certificates`, `tutor_availabilities`, `bookings`, `booking_sessions`, `reviews` |
| 3 – Thanh toán | `ledger_accounts`, `ledger_journals`, `ledger_entries`, `payments`, `withdrawals`, `session_disputes` |
| 4 – Realtime | `conversations`, `conversation_participants`, `messages`, `chat_attachments`, `notifications`, `whiteboard_snapshots` |
| Gamification | `xp_events`, `user_badges` (migration `AddGamification`) |
| Bài tập | `assignments` (migration `AddAssignments`) |
| Mã giảm giá | `coupons`, `coupon_redemptions`, cột giảm giá của `bookings`/`booking_sessions` (migration `AddCoupons`) |
| Blog công khai | `blog_posts` (migration `AddBlogPosts`) |
| Quiz Battle | `quiz_battle_questions`, `quiz_battle_matches`, `quiz_battle_participants`, `quiz_battle_answers` (migration `AddQuizBattle`) |
| 7 – Trợ giảng AI | `documents`, `document_chunks` (`vector(768)`), `ai_conversations`, `ai_messages`, `ai_usage_logs` |

## Sơ đồ

```mermaid
erDiagram
    %% ===== Giai đoạn 1: người dùng, vai trò, hồ sơ, danh mục =====
    users {
        uuid id PK
        string email UK
        string full_name
        string password_hash
        bool email_confirmed
        string avatar_url
        timestamptz lockout_end
        int access_failed_count
        timestamptz created_at
    }
    roles {
        uuid id PK
        string name UK "Student | Tutor | Admin"
    }
    user_roles {
        uuid user_id PK, FK
        uuid role_id PK, FK
    }
    user_logins {
        string login_provider PK "Google"
        string provider_key PK
        uuid user_id FK
    }
    refresh_tokens {
        uuid id PK
        uuid user_id FK
        string token_hash UK "SHA-256, khong luu token goc"
        uuid family_id "chuoi xoay vong"
        timestamptz expires_at
        timestamptz created_at
        timestamptz revoked_at
        uuid replaced_by_id FK
    }
    student_profiles {
        uuid id PK
        uuid user_id FK, UK
        uuid grade_level_id FK
        string learning_goals
        timestamptz created_at
        timestamptz updated_at
    }
    tutor_profiles {
        uuid id PK
        uuid user_id FK, UK
        string bio
        numeric hourly_rate "VND, > 0"
        int years_of_experience
        string teaching_mode "Online | Offline | Both"
        string area
        string status "Pending | Approved | Rejected"
        string rejection_reason
        string intro_video_url "GD2"
        numeric rating_average "GD2, numeric(3,2), 0 khi chua co danh gia"
        int review_count "GD2"
        vector profile_embedding "GD7 (chua tao), vector(768)"
        timestamptz created_at
        timestamptz updated_at
    }
    subjects {
        uuid id PK
        string name
        string slug UK
        bool is_active
    }
    grade_levels {
        uuid id PK
        string name
        string slug UK
        int sort_order
    }
    tutor_subjects {
        uuid tutor_profile_id PK, FK
        uuid subject_id PK, FK
        uuid grade_level_id PK, FK
    }

    %% ===== Giai đoạn 2: xác minh, lịch rảnh, đặt lịch, đánh giá =====
    tutor_certificates {
        uuid id PK
        uuid tutor_profile_id FK
        string title
        string storage_key "ten GUID trong kho file, khong cong khai"
        string file_name "ten goc"
        string content_type "application/pdf | image/png | image/jpeg"
        bigint size_bytes "<= 5 MB"
        timestamptz uploaded_at
    }
    tutor_availabilities {
        uuid id PK
        uuid tutor_profile_id FK
        int day_of_week "0-6, 0 = Chu nhat, CHECK"
        time start_time "gio dia phuong, buoc 30 phut"
        time end_time "CHECK start_time < end_time"
    }
    bookings {
        uuid id PK
        uuid student_id FK "users.id"
        uuid tutor_profile_id FK
        uuid subject_id FK
        uuid grade_level_id FK
        string type "Single | Recurring"
        string mode "Online | Offline"
        string status "AwaitingPayment | Pending | Confirmed | Rejected | Cancelled | Completed | Expired"
        timestamptz paid_at "GD3, moc han cho gia su"
        numeric platform_fee_percent "GD3, % phi chot luc thanh toan"
        numeric hourly_rate "chot gia luc dat"
        numeric total_amount "gross = tong tien cac buoi, gia su nhan theo so nay"
        numeric discount_amount "coupon, CHECK 0..total_amount; hoc vien tra total - discount"
        uuid coupon_id FK "coupons.id, null neu khong dung ma"
        string coupon_code "chot luc dat, hien thi"
        string rejection_reason
        string cancel_reason
        string cancelled_by "Student | Tutor"
        timestamptz cancelled_at
        timestamptz created_at
        timestamptz updated_at
        xid xmin "concurrency token, cot he thong PostgreSQL"
    }
    booking_sessions {
        uuid id PK
        uuid booking_id FK
        uuid tutor_profile_id FK "phi chuan hoa cho exclusion constraint"
        timestamptz starts_at
        timestamptz ends_at
        numeric amount "tien buoi (gross), VND"
        numeric discount_amount "phan giam gia phan bo cho buoi, CHECK 0..amount"
        string status "Scheduled | Completed | Cancelled | NoShow"
        string meeting_url
        bool reminder_sent
        timestamptz completed_at
        bool completed_automatically "GD3, he thong tu hoan thanh"
        string payout_status "GD3: Unpaid | Held | ReleasePending | Released | Refunded | Disputed"
        timestamptz release_after "GD3, het cua so khieu nai"
    }
    reviews {
        uuid id PK
        uuid booking_id FK, UK
        uuid student_id FK "users.id"
        uuid tutor_profile_id FK
        int rating "1-5"
        string comment "<= 2000"
        timestamptz created_at
        timestamptz updated_at
    }
    assignments {
        uuid id PK
        uuid booking_id FK
        uuid tutor_profile_id FK
        uuid tutor_user_id FK "users.id, gia su giao bai"
        uuid student_id FK "users.id, hoc vien cua lich"
        string title "<= 200"
        string instructions "<= 4000"
        timestamptz due_at "han nop, UTC"
        string status "Open | Submitted | Graded"
        string submission_text "<= 8000, bai nop hien hanh"
        timestamptz submitted_at
        decimal ai_score "numeric(4,2), 0-10, chi tham khao"
        string ai_feedback "<= 2000"
        timestamptz ai_graded_at
        decimal final_score "numeric(4,2), 0-10 buoc 0,5"
        string tutor_feedback "<= 2000"
        timestamptz graded_at
        xid xmin "concurrency token"
        timestamptz created_at
        timestamptz updated_at
    }

    %% ===== Giai đoạn 3: thanh toán, sổ cái ghi sổ kép, rút tiền, khiếu nại =====
    ledger_accounts {
        uuid id PK
        uuid owner_user_id FK "null = tai khoan he thong"
        string type "Available | Escrow | WithdrawalHold | PlatformRevenue | GatewayClearing | PayoutClearing | PromotionExpense"
        numeric balance "CHECK >= 0 voi tai khoan user"
        xid xmin "concurrency token"
    }
    ledger_journals {
        uuid id PK
        string type "Deposit | DepositToWallet | WalletPayment | Refund | Release | WithdrawalRequest | WithdrawalPaid | WithdrawalReturned"
        uuid booking_id FK
        uuid payment_id FK
        uuid withdrawal_id FK
        string description
        timestamptz created_at
    }
    ledger_entries {
        uuid id PK
        uuid journal_id FK
        uuid account_id FK
        numeric amount "CHECK <> 0; tong moi journal = 0"
        numeric balance_after
    }
    payments {
        uuid id PK
        uuid booking_id FK
        uuid user_id FK
        string provider "VnPay | Simulated"
        string txn_ref UK "vnp_TxnRef, 32 ky tu"
        numeric amount "CHECK > 0"
        string status "Pending | Succeeded | Failed"
        timestamptz expires_at
        string provider_txn_no
        string response_code
        timestamptz processed_at
        jsonb provider_response "tham so goc cua cong, khong kem chu ky"
        timestamptz created_at
        timestamptz updated_at
        xid xmin "concurrency token"
    }
    coupons {
        uuid id PK
        string code UK "chu hoa, 6-32 ky tu A-Z0-9_-"
        string kind "Percent | Fixed"
        numeric value "Percent 1-100, Fixed VND > 0 (CHECK)"
        numeric max_discount "tran giam cho Percent, null = khong tran"
        numeric min_order_amount "tong tien toi thieu, null = khong yeu cau"
        timestamptz valid_from
        timestamptz valid_until "CHECK > valid_from"
        int max_redemptions "tong luot, null = khong gioi han"
        int per_user_limit "mac dinh 1"
        bool is_active
        int redeemed_count "luot dang giu, CHECK >= 0"
        timestamptz created_at
        timestamptz updated_at
        xid xmin "concurrency token"
    }
    coupon_redemptions {
        uuid id PK
        uuid coupon_id FK
        uuid user_id FK
        uuid booking_id FK, UK "moi lich toi da mot luot"
        numeric discount_amount "CHECK > 0"
        timestamptz created_at
        timestamptz released_at "tra lai luot khi lich huy/het han chua thanh toan"
    }
    blog_posts {
        uuid id PK
        string slug UK "a-z0-9-, 3-100"
        string title "toi da 200"
        string summary "toi da 500"
        text body_markdown "Markdown thuan, toi da 50000, server khong render HTML"
        string cover_image_url "chi https, toi da 500, null duoc"
        string status "Draft | Published"
        timestamptz published_at "CHECK: co khi Published, null khi Draft"
        uuid author_id FK "users.id (admin)"
        text_array tags "toi da 5, chu thuong, GIN index"
        timestamptz created_at
        timestamptz updated_at
    }
    withdrawals {
        uuid id PK
        uuid user_id FK
        numeric amount "CHECK > 0"
        string bank_name
        string bank_account "tra ra ngoai da che"
        string account_holder
        string status "Requested | Paid | Rejected | Cancelled"
        uuid processed_by FK "admin"
        string rejection_reason
        string payout_reference "ma chuyen khoan khi duyet"
        timestamptz processed_at
        timestamptz created_at
        timestamptz updated_at
        xid xmin "concurrency token"
    }
    session_disputes {
        uuid id PK
        uuid booking_id FK
        uuid session_id FK, UK
        uuid student_id FK
        string reason
        string status "Open | Released | Refunded"
        string resolution_note
        uuid resolved_by FK "admin"
        timestamptz resolved_at
        timestamptz created_at
        timestamptz updated_at
        xid xmin "concurrency token"
    }

    %% ===== Giai đoạn 4: chat, thông báo, bảng trắng =====
    conversations {
        uuid id PK
        uuid student_id FK "users.id; UK (student_id, tutor_id)"
        uuid tutor_id FK "users.id cua gia su; CHECK <> student_id"
        timestamptz last_message_at
        timestamptz created_at
        timestamptz updated_at
    }
    conversation_participants {
        uuid conversation_id PK, FK
        uuid user_id PK, FK
        timestamptz joined_at
        timestamptz last_read_at "chi tien len"
    }
    messages {
        uuid id PK
        uuid conversation_id FK
        uuid sender_id FK
        string type "Text | Image | File"
        string content "<= 4000, luu nguyen van"
        uuid attachment_id FK, UK "CHECK theo type"
        timestamptz sent_at
    }
    chat_attachments {
        uuid id PK
        uuid conversation_id FK
        uuid uploader_id FK
        string storage_key UK
        string file_name
        string content_type "tu magic bytes"
        bigint size_bytes "<= 10 MB"
        timestamptz uploaded_at
        timestamptz attached_at "null = mo coi"
    }
    notifications {
        uuid id PK
        uuid user_id FK
        string type "BookingPaid | BookingConfirmed | ... | NewMessage"
        string title
        string body
        jsonb data
        timestamptz read_at
        timestamptz created_at
    }
    xp_events {
        uuid id PK
        uuid user_id FK
        string kind "SessionCompleted | ReviewGiven | AssignmentSubmitted | AssignmentGraded | QuizBattlePlayed | QuizBattleWon"
        int points "> 0"
        uuid ref_id "buoi hoc / danh gia / bai tap / tran Quiz Battle; UK (user_id, kind, ref_id) khi khac null"
        decimal score "numeric(4,2), chi AssignmentGraded cua hoc vien"
        timestamptz created_at
    }
    user_badges {
        uuid id PK
        uuid user_id FK
        string code "UK (user_id, code)"
        timestamptz awarded_at
    }
    quiz_battle_questions {
        uuid id PK
        string subject_key "slug mon, khong co FK"
        string grade_level_key "nullable"
        string text "UK, <= 500"
        text_array options "dung 4 lua chon"
        int correct_index "0..3"
        string explanation "<= 500"
        bool is_active
        timestamptz created_at
    }
    quiz_battle_matches {
        uuid id PK
        string code "UK, 6 ky tu"
        string subject_key "nullable = tron mon"
        int question_count "1..20, mac dinh 5"
        string status "Waiting | InProgress | Finished | Abandoned"
        bool is_public "phong tu ghep nhanh"
        uuid host_user_id FK
        timestamptz started_at
        timestamptz finished_at
        string end_reason "Completed | OpponentDisconnected | Expired | ServerError"
        timestamptz created_at
    }
    quiz_battle_participants {
        uuid id PK
        uuid match_id FK
        uuid user_id FK
        int seat "1 chu phong, 2 nguoi vao; UK (match_id, seat)"
        int score
        int correct_count
        int rank "nullable"
        bool is_winner
        timestamptz created_at
    }
    quiz_battle_answers {
        uuid id PK
        uuid match_id FK
        uuid user_id FK
        int question_index "UK (match_id, user_id, question_index)"
        uuid question_id FK
        int choice "nullable = het gio"
        bool is_correct
        int points
        int elapsed_ms "nullable"
        timestamptz created_at
    }
    whiteboard_snapshots {
        uuid id PK
        uuid booking_session_id FK
        uuid created_by FK
        string reason "Manual | Cleared | RoomClosed"
        jsonb data "danh sach net ve"
        int stroke_count "0-5000"
        timestamptz created_at
    }

    %% ===== Giai đoạn 7: trợ giảng AI cục bộ, RAG =====
    documents {
        uuid id PK
        uuid owner_id FK
        uuid booking_id FK "tai lieu buoi hoc"
        string file_name
        string content_type
        string storage_path
        string status "Uploaded | Indexed | Failed"
        timestamptz created_at
    }
    document_chunks {
        uuid id PK
        uuid document_id FK
        int chunk_index
        string content
        int page_number
        vector embedding "vector(768), HNSW cosine"
    }
    ai_conversations {
        uuid id PK
        uuid user_id FK
        uuid subject_id FK
        string mode "Hint | Explain"
        string title
        timestamptz created_at
    }
    ai_messages {
        uuid id PK
        uuid ai_conversation_id FK
        string role "user | assistant"
        string content
        jsonb citations "chunk_id, trang"
        timestamptz created_at
    }
    ai_usage_logs {
        uuid id PK
        uuid user_id FK
        string feature "chat | quiz | summary | stt"
        int prompt_tokens
        int completion_tokens
        timestamptz created_at
    }

    %% ===== Quan hệ =====
    users ||--o{ user_roles : ""
    roles ||--o{ user_roles : ""
    users ||--o{ user_logins : ""
    users ||--o{ refresh_tokens : ""
    users ||--o| student_profiles : ""
    users ||--o| tutor_profiles : ""
    grade_levels |o--o{ student_profiles : ""
    tutor_profiles ||--o{ tutor_subjects : ""
    subjects ||--o{ tutor_subjects : ""
    grade_levels ||--o{ tutor_subjects : ""

    tutor_profiles ||--o{ tutor_certificates : ""
    tutor_profiles ||--o{ tutor_availabilities : ""
    users ||--o{ bookings : "hoc vien dat"
    tutor_profiles ||--o{ bookings : "nhan"
    subjects ||--o{ bookings : ""
    bookings ||--|{ booking_sessions : ""
    tutor_profiles ||--o{ booking_sessions : "chiem lich"
    bookings ||--o| reviews : ""
    tutor_profiles ||--o{ reviews : ""
    bookings ||--o{ assignments : "gia su giao bai"
    users ||--o{ assignments : "hoc vien / gia su"

    users |o--o{ ledger_accounts : "so huu (null = he thong)"
    ledger_journals ||--|{ ledger_entries : ""
    ledger_accounts ||--o{ ledger_entries : ""
    bookings |o--o{ ledger_journals : ""
    payments |o--o{ ledger_journals : ""
    withdrawals |o--o{ ledger_journals : ""
    bookings ||--o{ payments : ""
    coupons ||--o{ coupon_redemptions : ""
    coupons |o--o{ bookings : "ap ma"
    users ||--o{ coupon_redemptions : ""
    users ||--o{ blog_posts : "tac gia (admin)"
    bookings ||--o| coupon_redemptions : ""
    users ||--o{ payments : ""
    users ||--o{ withdrawals : "nguoi rut, admin duyet"
    booking_sessions ||--o| session_disputes : ""
    bookings ||--o{ session_disputes : ""
    users ||--o{ session_disputes : "hoc vien mo, admin xu ly"

    conversations ||--|{ conversation_participants : ""
    users ||--o{ conversation_participants : ""
    conversations ||--o{ messages : ""
    users ||--o{ messages : "gui"
    conversations ||--o{ chat_attachments : ""
    chat_attachments |o--o| messages : "dinh kem"
    users ||--o{ notifications : ""
    users ||--o{ xp_events : ""
    users ||--o{ user_badges : ""
    users ||--o{ quiz_battle_matches : "chu phong"
    quiz_battle_matches ||--|{ quiz_battle_participants : ""
    users ||--o{ quiz_battle_participants : ""
    quiz_battle_matches ||--o{ quiz_battle_answers : ""
    quiz_battle_questions ||--o{ quiz_battle_answers : ""
    users ||--o{ quiz_battle_answers : ""
    booking_sessions ||--o{ whiteboard_snapshots : ""

    users ||--o{ documents : ""
    bookings |o--o{ documents : ""
    documents ||--|{ document_chunks : ""
    users ||--o{ ai_conversations : ""
    ai_conversations ||--o{ ai_messages : ""
    users ||--o{ ai_usage_logs : ""
```

## Ghi chú thiết kế
- **Identity**: bảng `users`/`roles`… do ASP.NET Identity sinh (đổi tên sang snake_case trong cấu hình EF). Domain không phụ thuộc Identity; `student_profiles`, `tutor_profiles` tham chiếu `users.id` qua `user_id` (unique, 1-1).
- **Aggregate `TutorProfile`**: `tutor_subjects` chỉ thêm/xoá qua `TutorProfile.AddSubject/RemoveSubject`; khoá ghép chống trùng (môn, cấp học).
- **Refresh token**: chỉ lưu SHA-256; `family_id` để thu hồi cả chuỗi khi phát hiện dùng lại token đã xoay vòng.
- **Ví escrow = sổ cái ghi sổ kép (GD3, P2)**: mỗi người dùng có tài khoản `Available`, `Escrow`, `WithdrawalHold` trong `ledger_accounts` (tạo lười, unique `(owner_user_id, type)` `NULLS NOT DISTINCT`); hệ thống có `PlatformRevenue`, `GatewayClearing` (đối ứng tiền vào từ VNPay, âm), `PayoutClearing` (tiền đã chuyển ra ngân hàng). "Ví" của người dùng là view logic Available + Escrow + WithdrawalHold. Mọi biến động là một `ledger_journals` gồm ≥ 2 `ledger_entries` bất biến tổng bằng 0, có `balance_after`. Bất biến kiểm tự động: tổng `balance` mọi tài khoản = 0, `balance` = tổng bút toán, mỗi journal cân bằng. Ghi sổ qua `ILedgerService` trong giao dịch nghiệp vụ, khoá tài khoản theo thứ tự id (`ORDER BY id FOR NO KEY UPDATE`) chống deadlock, `xmin` làm chốt cuối, CHECK `ck_ledger_accounts_user_balance_non_negative` (`owner_user_id IS NULL OR balance >= 0`) và `ck_ledger_accounts_owner_matches_type`.
- **Thanh toán trả trước (GD3, P1, P3)**: lịch mới ở `AwaitingPayment` giữ chỗ `Payments:PaymentTimeoutMinutes` (15) phút; trả xong → `Pending`, `paid_at` (hạn chờ gia sư tính từ đây), mọi buổi `payout_status = Held`. Buổi hoàn thành/vắng mặt → `ReleasePending`, `release_after = completed + Payments:DisputeWindowHours` (24); index `booking_sessions(payout_status, release_after)` cho job giải ngân. Gia sư không chốt buổi `Scheduled` + `Held` sau `Payments:AutoCompleteAfterHours` (48) giờ kể từ `ends_at` ⇒ job tự hoàn thành (`completed_automatically = true`), index một phần `booking_sessions(ends_at) WHERE status = 'Scheduled' AND payout_status = 'Held'`. `bookings.platform_fee_percent` chốt % phí lúc thanh toán (giải ngân dùng giá trị này; `NULL` ở dữ liệu cũ ⇒ dùng cấu hình). Migration dữ liệu `LockPlatformFeeAndExpireUnpaidPending` chuyển lịch `Pending` chưa từng trả của GD2 sang `Expired`. `payments.txn_ref` unique; `withdrawals` có unique một phần `ux_withdrawals_user_requested` (`user_id WHERE status = Requested`, tối đa một yêu cầu chờ duyệt); `session_disputes.session_id` unique (một khiếu nại mỗi buổi).
- **RAG**: `document_chunks.embedding` `vector(768)` (`nomic-embed-text`), index HNSW `vector_cosine_ops`; extension `vector` bật ngay từ migration đầu tiên.
- **Chống đặt trùng giờ (GD2, D1)**: `booking_sessions` có exclusion constraint `EXCLUDE USING gist (tutor_profile_id WITH =, tstzrange(starts_at, ends_at, '[)') WITH &&) WHERE (status = 'Scheduled')` (tên `ex_booking_sessions_tutor_no_overlap`, extension `btree_gist`); vi phạm trả SQLSTATE `23P01` → 409 `booking.slot_taken` — xem [ADR 0004](adr/0004-chong-dat-trung-lich-bang-exclusion-constraint.md). Index `booking_sessions(starts_at) WHERE status = 'Scheduled'` cho job nhắc lịch.
- **Lịch rảnh**: khung hằng tuần theo giờ địa phương `Asia/Ho_Chi_Minh`; buổi học lưu UTC, quy đổi khi kiểm tra.
- **Đánh giá**: `rating_average numeric(3,2)` và `review_count` trên `tutor_profiles` tính lại bằng aggregate từ `reviews` mỗi khi có đánh giá mới.
- **Ràng buộc CHECK (GD2)**: `ck_tutor_availabilities_day_of_week` (0–6), `ck_tutor_availabilities_time_range` (`start_time < end_time`), `ck_booking_sessions_time_range` (`starts_at < ends_at`), `ck_reviews_rating` (1–5). Unique: `reviews.booking_id`, `tutor_certificates.storage_key`.
- **Index (GD2)**: `tutor_profiles(hourly_rate)`, `tutor_profiles(rating_average)`, `bookings(status)`, `bookings(student_id, status)`, `bookings(tutor_profile_id, status)`, `reviews(tutor_profile_id, created_at)`, `tutor_availabilities(tutor_profile_id, day_of_week)`.
- **Concurrency**: `bookings` dùng cột hệ thống `xmin` làm concurrency token (migration `BookingConcurrencyToken` chỉ ghi vào model, không thêm cột thật); đổi một buổi học cũng "chạm" booking cha nên mọi thao tác song song trên cùng booking (xác nhận/huỷ/hoàn thành, job nhắc lịch) bên đến sau nhận 409 — xem [ADR 0005](adr/0005-background-job-nhac-lich.md).
- **Enum** lưu dạng chuỗi `varchar(32)` (`status`, `type`, `mode`, `teaching_mode`, `cancelled_by`); riêng `day_of_week` là số nguyên (`System.DayOfWeek`).
- **Chat (GD4, R1–R4)**: mỗi cặp (học viên, gia sư) một hội thoại — unique `conversations(student_id, tutor_id)` (id tài khoản, không phải id hồ sơ), CHECK `ck_conversations_distinct_participants`. `conversation_participants` (khoá ghép) giữ `last_read_at` chỉ tiến lên. Lịch sử phân trang con trỏ theo index `messages(conversation_id, sent_at DESC, id DESC)`; CHECK `ck_messages_type_payload` (Text có nội dung, không đính kèm; Image/File có đính kèm). Đính kèm tải trước (`chat_attachments`, ≤ 10 MB, `storage_key` unique), gắn vào tối đa một tin (`messages.attachment_id` unique, `attached_at`); index một phần `chat_attachments(uploaded_at) WHERE attached_at IS NULL` cho job dọn tệp mồ côi. Tin nhắn/đính kèm không xoá dây chuyền.
- **Thông báo (GD4, R5)**: `notifications` lưu trong cùng giao dịch nghiệp vụ rồi mới đẩy SignalR sau commit; `data jsonb` là đối tượng JSON nhỏ; index `notifications(user_id, read_at, created_at DESC)` cho danh sách/đếm chưa đọc. Xoá theo người dùng (cascade).
- **Bảng trắng (GD4, R10)**: trạng thái nét vẽ giữ trong bộ nhớ theo phòng; `whiteboard_snapshots` lưu ảnh chụp JSON (`jsonb`, ≤ 5000 nét) khi xoá bảng/lưu/hết phòng, index `(booking_session_id, created_at)`.
- **Gamification**: `xp_events` bất biến, idempotent nhờ unique một phần `(user_id, kind, ref_id) WHERE ref_id IS NOT NULL`; `user_badges` unique `(user_id, code)`; FK tới `users` `RESTRICT`. Ghi bằng `INSERT ... ON CONFLICT DO NOTHING` trong giao dịch của use case (không bắt vi phạm unique vì PostgreSQL huỷ cả giao dịch). Tổng XP/cấp độ/huy hiệu đều tính từ bảng này (cấp = floor(sqrt(tổng XP / 100)) + 1); `score` lưu điểm bài tập để xét huy hiệu `high_scorer`.
- **Bài tập**: `assignments` giữ cả đề và bài nộp hiện hành (một bản ghi/bài, một học viên — học viên của lịch đặt). Trạng thái `Open → Submitted → Graded` (lưu chuỗi); nộp lại được tới hạn `due_at` khi chưa `Graded`, nộp lại xoá `ai_*` vì chúng chấm cho bài cũ. `ai_score`/`final_score` `numeric(4,2)` kèm CHECK `ck_assignments_ai_score`/`ck_assignments_final_score` (0–10); điểm cuối bước 0,5 do domain kiểm. Concurrency token `xmin` (shadow property `Version`, như `bookings`): nộp/chấm/AI chấm song song cho cùng bài thì bên sau nhận 409. Index `(student_id, status, created_at)`, `(tutor_user_id, status, created_at)`, `(booking_id, status)` (đếm tối đa 20 bài chưa chấm xong/lịch), `(tutor_profile_id)`; mọi FK `RESTRICT`. XP `AssignmentSubmitted`/`AssignmentGraded` tham chiếu `assignments.id` qua `xp_events.ref_id`.
- **Mã giảm giá (coupon, [ADR 0016](adr/0016-ngu-nghia-tien-cua-coupon.md))**: `coupons.code` unique (đã chuẩn hoá chữ hoa); `coupon_redemptions.booking_id` unique (mỗi lịch tối đa một lượt), index `(coupon_id, user_id)` đếm lượt theo người và `(coupon_id, created_at)` cho danh sách của admin; mọi FK `RESTRICT`. `coupons` dùng `xmin` làm concurrency token và bị khoá dòng `FOR NO KEY UPDATE` khi giữ/trả lượt nên không vượt `max_redemptions` khi song song. CHECK: `ck_coupons_value_range`, `ck_coupons_valid_period`, `ck_coupons_per_user_limit`, `ck_coupons_max_redemptions`, `ck_coupons_redeemed_count`, `ck_coupon_redemptions_discount_positive`, `ck_bookings_discount_range` (`0 ≤ discount_amount ≤ total_amount`), `ck_booking_sessions_discount_range`. Học viên chỉ trả `total_amount − discount_amount`: payment và journal `Deposit`/`WalletPayment` mang số này (Escrow học viên = tiền đã trả); giải ngân ghi thêm `−discount_amount` vào tài khoản hệ thống `PromotionExpense` (kiểu mới, không chủ, được âm) nên journal vẫn cân bằng; kiểm toàn vẹn so Escrow với `SUM(amount − discount_amount)` các buổi đang giữ.
- **Quiz Battle** (đấu trắc nghiệm realtime 1–1; hợp đồng: [realtime-contract.md](realtime-contract.md) mục 4): CSDL chỉ giữ **vòng đời + kết quả cuối**; trạng thái sống của phòng (câu hiện tại, hạn, đáp án chờ chấm, kết nối) nằm trong bộ nhớ của MỘT instance (`QuizBattleEngine`, như bảng trắng/presence) và được ghi một lần trong một giao dịch khi trận kết thúc. `quiz_battle_questions.text` unique (seed idempotent theo nội dung, không ghi đè câu admin đã sửa; ngừng dùng bằng `is_active` chứ không xoá vì `quiz_battle_answers.question_id` `RESTRICT`); CHECK `ck_quiz_battle_questions_correct_index` (0–3), `ck_quiz_battle_questions_options` (`cardinality(options) = 4`). `quiz_battle_matches.code` unique (6 ký tự bỏ I/O/0/1); index `(status, created_at)` cho hàng đợi ghép nhanh và dọn trận hết hạn (phòng chờ/trận quá 15 phút ⇒ `Abandoned`/`Expired`); `is_public` chỉ đặt cho phòng do ghép nhanh tạo. `quiz_battle_participants`: unique `(match_id, user_id)` và **`(match_id, seat)`** — ghế 2 chiếm bằng INSERT nên hai người vào phòng song song thì người đến sau nhận 409 `quiz_battle.match_full`, không cần khoá; index `(user_id, created_at)` cho lịch sử. `quiz_battle_answers` (mỗi người × mỗi câu, `choice` null khi hết giờ) để đối soát/chống gian lận; xoá trận kéo theo participants/answers (`CASCADE`), còn FK tới `users` và `quiz_battle_questions` là `RESTRICT`. Bảng xếp hạng gom `quiz_battle_participants` ⋈ `quiz_battle_matches` chỉ với `status = 'Finished'`. XP `QuizBattlePlayed` (+10) / `QuizBattleWon` (+25) tham chiếu `quiz_battle_matches.id` qua `xp_events.ref_id` (idempotent); huy hiệu `first_battle_win`.
- **Blog (`blog_posts`)**: `slug` unique (a-z0-9-, 3–100); index `(status, published_at)` cho danh sách công khai và GIN trên `tags` (`text[]`, lọc `tag`); CHECK `ck_blog_posts_published_at` (Published ⇔ có `published_at`); FK `author_id → users` `RESTRICT`. `body_markdown` là Markdown thuần lưu nguyên văn — server không render/lọc HTML, client phải render an toàn.
