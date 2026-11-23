# Sơ đồ ERD (theo mã nguồn)

Bảng lấy từ `AppDbContextModelSnapshot.cs` và các entity trong `backend/src/TutorPlatform.Domain/`. Chỉ ghi cột chính; sơ đồ đầy đủ kèm quy ước và giải thích ràng buộc ở [../erd.md](../erd.md) (phần giai đoạn 7 trong tệp đó là thiết kế đích, tên bảng AI khác thực tế: thực tế là `learning_documents`, `ai_usage_daily`, `ai_study_items`...). Khoá chính `uuid`, thời gian `timestamptz` UTC, tiền `numeric` VND. Các bảng Identity phụ (`user_claims`, `user_logins`, `user_tokens`, `role_claims`) lược bớt. Bảng của đợt hoàn thiện (gamification, bài tập, mã giảm giá, blog, Quiz Battle) nằm ở mục 5; tên bảng và cột đã đối chiếu với các migration `AddGamification`, `AddAssignments`, `AddCoupons`, `AddBlogPosts`, `AddQuizBattle` (chưa áp lên Neon, xem [../BAO-CAO-DEM.md](../BAO-CAO-DEM.md)).

## 1. Người dùng, gia sư, đặt lịch, đánh giá

```mermaid
erDiagram
    users ||--o{ user_roles : "có"
    roles ||--o{ user_roles : "gán"
    users ||--o{ refresh_tokens : "phiên"
    users ||--o| student_profiles : "hồ sơ HV"
    users ||--o| tutor_profiles : "hồ sơ GS"
    grade_levels ||--o{ student_profiles : "cấp học"
    tutor_profiles ||--o{ tutor_subjects : "dạy"
    subjects ||--o{ tutor_subjects : "môn"
    grade_levels ||--o{ tutor_subjects : "cấp"
    tutor_profiles ||--o{ tutor_certificates : "bằng cấp"
    tutor_profiles ||--o{ tutor_availabilities : "lịch rảnh"
    users ||--o{ bookings : "học viên đặt"
    tutor_profiles ||--o{ bookings : "được đặt"
    subjects ||--o{ bookings : "môn"
    grade_levels ||--o{ bookings : "cấp"
    bookings ||--|{ booking_sessions : "gồm các buổi"
    bookings ||--o| reviews : "một đánh giá"
    users ||--o{ reviews : "viết"
    tutor_profiles ||--o{ reviews : "nhận"

    users {
        uuid id PK
        string email UK
        string full_name
        bool email_confirmed
        timestamptz lockout_end
    }
    roles {
        uuid id PK
        string name UK "Student, Tutor, Admin"
    }
    user_roles {
        uuid user_id PK
        uuid role_id PK
    }
    refresh_tokens {
        uuid id PK
        uuid user_id FK
        string token_hash UK
        uuid family_id
        timestamptz expires_at
        timestamptz revoked_at
    }
    student_profiles {
        uuid id PK
        uuid user_id FK
        uuid grade_level_id FK
        string learning_goals
    }
    tutor_profiles {
        uuid id PK
        uuid user_id FK
        numeric hourly_rate
        string teaching_mode "Online, Offline, Both"
        string status "Pending, Approved, Rejected"
        numeric rating_average
        int review_count
    }
    subjects {
        uuid id PK
        string slug UK
    }
    grade_levels {
        uuid id PK
        string slug UK
    }
    tutor_subjects {
        uuid tutor_profile_id PK
        uuid subject_id PK
        uuid grade_level_id PK
    }
    tutor_certificates {
        uuid id PK
        uuid tutor_profile_id FK
        string storage_key
        string content_type
        bigint size_bytes
    }
    tutor_availabilities {
        uuid id PK
        uuid tutor_profile_id FK
        int day_of_week
        time start_time
        time end_time
    }
    bookings {
        uuid id PK
        uuid student_id FK
        uuid tutor_profile_id FK
        uuid subject_id FK
        uuid grade_level_id FK
        string status "AwaitingPayment, Pending, Confirmed, Rejected, Cancelled, Completed, Expired"
        numeric hourly_rate
        numeric total_amount
        timestamptz paid_at
        numeric platform_fee_percent
        numeric discount_amount "mã giảm giá, 0..total_amount"
        uuid coupon_id FK "null nếu không dùng mã"
        string coupon_code
    }
    booking_sessions {
        uuid id PK
        uuid booking_id FK
        uuid tutor_profile_id FK
        timestamptz starts_at
        timestamptz ends_at
        numeric amount
        string status "Scheduled, Completed, Cancelled, NoShow"
        string payout_status "Unpaid, Held, ReleasePending, Released, Refunded, Disputed"
        timestamptz release_after
        string meeting_url
        numeric discount_amount "phần giảm phân bổ cho buổi, 0..amount"
    }
    reviews {
        uuid id PK
        uuid booking_id FK
        uuid student_id FK
        uuid tutor_profile_id FK
        int rating
        string comment
    }
```

Ràng buộc đáng nói: exclusion constraint chống trùng giờ của gia sư và học viên trên `booking_sessions` ([ADR 0004](../adr/0004-chong-dat-trung-lich-bang-exclusion-constraint.md)); `bookings` và `tutor_profiles` có concurrency token `xmin`.

## 2. Thanh toán, sổ cái escrow, rút tiền, khiếu nại

```mermaid
erDiagram
    users ||--o{ payments : "trả"
    bookings ||--o{ payments : "thanh toán cho"
    users ||--o{ ledger_accounts : "sở hữu"
    ledger_accounts ||--o{ ledger_entries : "ghi"
    ledger_journals ||--|{ ledger_entries : "cân bằng"
    bookings ||--o{ ledger_journals : "tham chiếu"
    payments ||--o{ ledger_journals : "tham chiếu"
    withdrawals ||--o{ ledger_journals : "tham chiếu"
    users ||--o{ withdrawals : "yêu cầu rút"
    booking_sessions ||--o{ session_disputes : "bị khiếu nại"
    users ||--o{ session_disputes : "học viên mở"

    payments {
        uuid id PK
        uuid booking_id FK
        uuid user_id FK
        string provider "VnPay, Simulated"
        string txn_ref UK
        numeric amount
        string status "Pending, Succeeded, Failed"
        timestamptz expires_at
        string provider_txn_no
        string response_code
    }
    ledger_accounts {
        uuid id PK
        uuid owner_user_id FK "null với tài khoản hệ thống"
        string type "Available, Escrow, WithdrawalHold, PlatformRevenue, GatewayClearing, PayoutClearing, PromotionExpense"
        numeric balance "user không âm - CHECK"
    }
    ledger_journals {
        uuid id PK
        string type "Deposit, DepositToWallet, WalletPayment, Refund, Release, WithdrawalRequest, WithdrawalPaid, WithdrawalReturned"
        uuid booking_id
        uuid payment_id
        uuid withdrawal_id
    }
    ledger_entries {
        uuid id PK
        uuid journal_id FK
        uuid account_id FK
        numeric amount
        numeric balance_after
    }
    withdrawals {
        uuid id PK
        uuid user_id FK
        numeric amount
        string status "Requested, Paid, Rejected"
        string bank_name
        string payout_reference
        uuid processed_by
    }
    session_disputes {
        uuid id PK
        uuid booking_id FK
        uuid session_id FK
        uuid student_id FK
        string status "Open, Released, Refunded"
        string resolution_note
        uuid resolved_by
    }
```

Mọi biến động tiền là bút toán ghi sổ kép; tổng `ledger_entries.amount` của một journal bằng 0 ([ADR 0006](../adr/0006-vi-escrow-so-cai-ghi-so-kep.md)).

## 3. Chat, thông báo, phòng học

```mermaid
erDiagram
    users ||--o{ conversations : "học viên"
    users ||--o{ conversations : "gia sư"
    conversations ||--|{ conversation_participants : "thành viên"
    users ||--o{ conversation_participants : "tham gia"
    conversations ||--o{ messages : "chứa"
    users ||--o{ messages : "gửi"
    conversations ||--o{ chat_attachments : "tệp"
    chat_attachments ||--o| messages : "gắn vào"
    users ||--o{ notifications : "nhận"
    booking_sessions ||--o{ whiteboard_snapshots : "ảnh chụp bảng"

    conversations {
        uuid id PK
        uuid student_id FK
        uuid tutor_id FK "user id của gia sư"
        timestamptz last_message_at
    }
    conversation_participants {
        uuid conversation_id PK
        uuid user_id PK
        timestamptz last_read_at
    }
    messages {
        uuid id PK
        uuid conversation_id FK
        uuid sender_id FK
        string type "Text, Image, File"
        string content
        uuid attachment_id FK
        timestamptz sent_at
    }
    chat_attachments {
        uuid id PK
        uuid conversation_id FK
        uuid uploader_id FK
        string storage_key
        string content_type
        bigint size_bytes
        timestamptz attached_at "null nếu chưa gắn - job dọn tệp mồ côi"
    }
    notifications {
        uuid id PK
        uuid user_id FK
        string type
        string title
        string body
        string data
        timestamptz read_at
        timestamptz updated_at
    }
    whiteboard_snapshots {
        uuid id PK
        uuid booking_session_id FK
        uuid created_by FK
        string reason
        int stroke_count
    }
```

## 4. Trợ giảng AI (pgvector)

```mermaid
erDiagram
    users ||--o{ ai_conversations : "sở hữu"
    subjects ||--o{ ai_conversations : "môn - SetNull"
    bookings ||--o{ ai_conversations : "buổi học - SetNull"
    ai_conversations ||--o{ ai_messages : "chứa"
    users ||--o{ learning_documents : "tải lên"
    bookings ||--o{ learning_documents : "gắn buổi học - SetNull"
    learning_documents ||--o{ document_chunks : "chia đoạn"
    users ||--o{ ai_study_items : "sở hữu"
    bookings ||--o{ ai_study_items : "SetNull"
    ai_study_items ||--o{ ai_quiz_attempts : "lượt làm quiz"
    users ||--o{ ai_usage_daily : "hạn mức ngày"
    tutor_profiles ||--o| tutor_profile_embeddings : "vector gia sư"

    ai_conversations {
        uuid id PK
        uuid owner_id FK
        string title
        uuid subject_id FK
        uuid booking_id FK
        int message_count
        timestamptz last_message_at
    }
    ai_messages {
        uuid id PK
        uuid conversation_id FK
        string role
        string mode "Hint, Explain, Answer"
        string content
        string citations "JSON"
        string status "Completed, Cancelled, TimedOut, Failed, Moderated"
        string prompt_version
        string model
        int input_tokens
        int output_tokens
        bigint ttft_ms
    }
    learning_documents {
        uuid id PK
        uuid owner_id FK
        uuid booking_id FK
        string kind "Pdf, Docx, Note"
        string title
        string sha256 "unique cùng owner_id, booking_id - Phase8DocumentUniqueSha"
        string status "Pending, Processing, Ready, Failed"
        int chunk_count
        int attempts
    }
    document_chunks {
        uuid id PK
        uuid document_id FK
        uuid owner_id
        uuid booking_id
        int ordinal
        int page
        string content
        bool suspicious
        vector embedding "vector 768, HNSW cosine"
    }
    ai_study_items {
        uuid id PK
        uuid owner_id FK
        string kind "Quiz, Flashcards, Summary, StudyPlan"
        uuid booking_id FK
        string payload "JSON có schema"
        bool shared_with_booking
        string prompt_version
        string model
    }
    ai_quiz_attempts {
        uuid id PK
        uuid study_item_id FK
        uuid user_id FK
        string answers
        int score
        int total
    }
    ai_usage_daily {
        uuid user_id PK
        date day PK
        int chat
        int generate
        int transcribe
        int output_tokens
    }
    tutor_profile_embeddings {
        uuid tutor_profile_id PK
        string content_hash
        string model
        vector embedding "vector 768, HNSW cosine"
    }
```

Cột `embedding` là thuộc tính bóng của EF (Domain không phụ thuộc thư viện vector), xem `DocumentConfigurations.cs`. Chỉ mục duy nhất `(owner_id, booking_id, sha256)` của `learning_documents` được thêm ở migration `Phase8DocumentUniqueSha` (xem [DEPLOY-CHECKLIST.md](../DEPLOY-CHECKLIST.md) về việc áp lên DB dev).

## 5. Gamification, bài tập, mã giảm giá, blog, Quiz Battle

Thêm trong đợt hoàn thiện. Cột `discount_amount`, `coupon_id`, `coupon_code` của `bookings` và `discount_amount` của `booking_sessions` đã vẽ ở mục 1; tài khoản sổ cái `PromotionExpense` là một giá trị của `ledger_accounts.type` ở mục 2 (không có bảng mới, [ADR 0016](../adr/0016-ngu-nghia-tien-cua-coupon.md)). `quiz_battle_questions.subject_key` là slug môn, không có khoá ngoại tới `subjects`.

```mermaid
erDiagram
    users ||--o{ xp_events : "nhận XP"
    users ||--o{ user_badges : "có huy hiệu"
    bookings ||--o{ assignments : "có bài tập"
    tutor_profiles ||--o{ assignments : "giao"
    users ||--o{ assignments : "giao, nộp"
    coupons ||--o{ coupon_redemptions : "lượt dùng"
    users ||--o{ coupon_redemptions : "dùng mã"
    bookings ||--o| coupon_redemptions : "tối đa một lượt"
    coupons ||--o{ bookings : "áp cho"
    users ||--o{ blog_posts : "admin viết"
    users ||--o{ quiz_battle_matches : "chủ phòng"
    quiz_battle_matches ||--|{ quiz_battle_participants : "hai ghế"
    users ||--o{ quiz_battle_participants : "chơi"
    quiz_battle_matches ||--o{ quiz_battle_answers : "đáp án từng câu"
    quiz_battle_questions ||--o{ quiz_battle_answers : "câu được hỏi"
    users ||--o{ quiz_battle_answers : "trả lời"

    xp_events {
        uuid id PK
        uuid user_id FK
        string kind "SessionCompleted, ReviewGiven, AssignmentSubmitted, AssignmentGraded, QuizBattlePlayed, QuizBattleWon"
        int points
        uuid ref_id "UK với user_id, kind khi khác null: mỗi sự kiện cộng một lần"
        numeric score "chỉ AssignmentGraded của học viên"
        timestamptz created_at
    }
    user_badges {
        uuid id PK
        uuid user_id FK
        string code "UK với user_id: first_session, first_review, first_battle_win..."
        timestamptz awarded_at
    }
    assignments {
        uuid id PK
        uuid booking_id FK
        uuid tutor_profile_id FK
        uuid tutor_user_id FK
        uuid student_id FK
        string title
        string instructions
        timestamptz due_at
        string status "Open, Submitted, Graded"
        string submission_text
        timestamptz submitted_at
        numeric ai_score "0-10, chỉ tham khảo"
        string ai_feedback
        timestamptz ai_graded_at
        numeric final_score "0-10, gia sư chấm"
        string tutor_feedback
        timestamptz graded_at
    }
    coupons {
        uuid id PK
        string code UK
        string kind "Percent, Fixed"
        numeric value
        numeric max_discount
        numeric min_order_amount
        timestamptz valid_from
        timestamptz valid_until
        int max_redemptions
        int per_user_limit
        bool is_active
        int redeemed_count "lượt đang giữ"
    }
    coupon_redemptions {
        uuid id PK
        uuid coupon_id FK
        uuid user_id FK
        uuid booking_id FK "UK: mỗi lịch một lượt"
        numeric discount_amount
        timestamptz released_at "trả lượt khi lịch huỷ hoặc hết hạn chưa trả tiền"
    }
    blog_posts {
        uuid id PK
        string slug UK
        string title
        string summary
        string body_markdown "Markdown thuần, server không render HTML"
        string cover_image_url "chỉ https"
        string status "Draft, Published"
        timestamptz published_at
        uuid author_id FK
        string tags "mảng văn bản, tối đa 5, chỉ mục GIN"
    }
    quiz_battle_questions {
        uuid id PK
        string subject_key
        string grade_level_key
        string text UK
        string options "4 lựa chọn"
        int correct_index "0..3"
        string explanation
        bool is_active
    }
    quiz_battle_matches {
        uuid id PK
        string code UK "6 ký tự"
        string subject_key "null = trộn môn"
        int question_count
        string status "Waiting, InProgress, Finished, Abandoned"
        bool is_public "phòng ghép nhanh"
        uuid host_user_id FK
        timestamptz started_at
        timestamptz finished_at
        string end_reason "Completed, OpponentDisconnected, Expired, ServerError"
    }
    quiz_battle_participants {
        uuid id PK
        uuid match_id FK
        uuid user_id FK
        int seat "1 hoặc 2, UK với match_id"
        int score
        int correct_count
        int rank
        bool is_winner
    }
    quiz_battle_answers {
        uuid id PK
        uuid match_id FK
        uuid user_id FK
        int question_index "UK với match_id, user_id"
        uuid question_id FK
        int choice "null = hết giờ"
        bool is_correct
        int points
        int elapsed_ms
    }
```

Điểm đáng chú ý: `xp_events` chống cộng trùng bằng chỉ mục duy nhất `(user_id, kind, ref_id)`; `coupon_redemptions.booking_id` duy nhất nên mỗi lịch tối đa một mã; chỗ ngồi của `quiz_battle_participants` duy nhất `(match_id, seat)` nên cuộc đua vào ghế 2 do CSDL phân xử ([ADR 0018](../adr/0018-quiz-battle.md)).
