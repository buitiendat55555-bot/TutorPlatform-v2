# Sequence: bài tập, giao, nộp, AI chấm sơ bộ, chấm cuối, XP

Mã nguồn: `Api/Endpoints/AssignmentEndpoints.cs` (nhóm `/api/assignments`; giao bài ở `POST /api/bookings/{bookingId}/assignments`), `Application/Assignments/*`, `Domain/Gamification/GamificationRules.cs`. Điểm AI chỉ để tham khảo, **điểm chốt luôn do gia sư**.

```mermaid
sequenceDiagram
    autonumber
    actor GS as Gia sư
    actor HV as Học viên
    participant API as Endpoint
    participant H as Handler
    participant AI as IChatClient (Ollama cục bộ)
    participant DB as PostgreSQL
    participant X as XP và huy hiệu

    GS->>API: POST /api/bookings/{id}/assignments (title, instructions, dueAt)
    API->>H: kiểm gia sư sở hữu lịch (chống IDOR)
    H->>DB: INSERT assignments (Open)
    H-->>HV: thông báo realtime có bài mới

    HV->>API: PUT /api/assignments/{id}/submission (nội dung tối đa 8000 ký tự)
    API->>H: kiểm đúng học viên của bài, chưa chấm cuối
    H->>DB: UPDATE status Submitted, submitted_at
    H->>X: XP AssignmentSubmitted +20 (một lần mỗi bài)
    H-->>GS: thông báo bài đã nộp

    opt gia sư hoặc học viên gọi AI chấm sơ bộ
        GS->>API: POST /api/assignments/{id}/ai-grade
        API->>H: rate limit AI, kiểm đã nộp và chưa chấm cuối
        H->>H: AiInputGuard, hạn mức ngày
        H->>AI: prompt chấm, ép JSON có schema
        alt AI tắt hoặc ngoại tuyến
            H-->>GS: 503 ai.disabled hoặc ai.unavailable, không lưu gì
        else JSON sai schema sau khi thử lại
            H-->>GS: 502 ai.invalid_output
        else hợp lệ
            AI-->>H: điểm 0-10 và nhận xét ngắn
            H->>DB: ai_score, ai_feedback, ai_graded_at (không đổi trạng thái)
            H-->>GS: AssignmentDto kèm điểm AI tham khảo
        end
    end

    GS->>API: POST /api/assignments/{id}/grade (score 0-10 bước 0,5, feedback)
    API->>H: chỉ gia sư của bài, bài đã nộp
    H->>DB: final_score, tutor_feedback, status Graded (xmin chống ghi đè)
    H->>X: học viên +15 XP, +30 nếu điểm từ 8, gia sư +10 XP (một lần mỗi bài)
    X->>DB: INSERT xp_events (UK user_id, kind, ref_id), xét huy hiệu
    H-->>HV: thông báo đã có điểm
```

Chưa làm: chất lượng chấm của AI chưa có bộ đánh giá riêng (prompt chấm chưa eval với Ollama thật), vì vậy giao diện ghi rõ "chỉ tham khảo".
