-- Phóng to DỮ LIỆU (không đổi schema) của CSDL đo hiệu năng để số đo không chỉ phản ánh bộ demo ~14 gia sư.
-- CHỈ chạy trên CSDL đo riêng (project `tpperf`), tuyệt đối không chạy trên CSDL dev/production.
--   psql -v student_email="'minhanh.nguyen@demo.tutorplatform.local'" -f perf/sql/scale-data.sql
-- Sinh: 3000 gia sư đã duyệt (user không đăng nhập được: password_hash NULL), môn/cấp ngẫu nhiên lấy từ cặp đã có,
-- 5000 thông báo, 600 lịch đặt, 300 hội thoại AI, 200 tài liệu ghi chú cho học viên đo.
BEGIN;

CREATE TEMP TABLE _ctx AS
SELECT u.id AS student_id FROM users u WHERE u.normalized_email = upper(:student_email);

-- 1) Gia sư
INSERT INTO users (id, full_name, created_at, user_name, normalized_user_name, email, normalized_email, email_confirmed,
                   password_hash, security_stamp, concurrency_stamp, phone_number_confirmed, two_factor_enabled,
                   lockout_enabled, access_failed_count)
SELECT gen_random_uuid(), 'Gia sư thử tải ' || g, now() - (random() * interval '365 days'),
       'perf' || g || '@perf.local', upper('perf' || g || '@perf.local'),
       'perf' || g || '@perf.local', upper('perf' || g || '@perf.local'), true,
       NULL, gen_random_uuid()::text, gen_random_uuid()::text, false, false, true, 0
FROM generate_series(1, 3000) g;

INSERT INTO tutor_profiles (id, user_id, bio, hourly_rate, years_of_experience, teaching_mode, area, status, created_at,
                            rating_average, review_count, embedding_stale)
SELECT gen_random_uuid(), u.id,
       'Giới thiệu mẫu của gia sư thử tải số ' || row_number() OVER (),
       (100 + floor(random() * 50) * 10000)::numeric(18,2), floor(random() * 15)::int,
       (ARRAY['Online','Offline','Both'])[1 + floor(random() * 3)::int],
       (ARRAY['Quận 1','Quận 3','Thủ Đức','Cầu Giấy','Hải Châu',NULL])[1 + floor(random() * 6)::int],
       'Approved', u.created_at,
       round((1 + random() * 4)::numeric, 2), floor(random() * 80)::int, false
FROM users u WHERE u.email LIKE 'perf%@perf.local';

INSERT INTO tutor_subjects (tutor_profile_id, subject_id, grade_level_id)
SELECT tp.id, p.subject_id, p.grade_level_id
FROM tutor_profiles tp
JOIN users u ON u.id = tp.user_id AND u.email LIKE 'perf%@perf.local'
CROSS JOIN LATERAL (
    SELECT DISTINCT ts.subject_id, ts.grade_level_id FROM (SELECT * FROM tutor_subjects ORDER BY random() LIMIT 2) ts
) p
ON CONFLICT DO NOTHING;

-- 2) Thông báo
INSERT INTO notifications (id, user_id, type, title, body, created_at, read_at, updated_at)
SELECT gen_random_uuid(), c.student_id, 'BookingConfirmed', 'Thông báo mẫu ' || g, 'Nội dung thông báo thử tải ' || g,
       now() - (g * interval '10 minutes'),
       CASE WHEN random() < 0.7 THEN now() - (g * interval '5 minutes') END, now() - (g * interval '10 minutes')
FROM _ctx c, generate_series(1, 5000) g;

-- 3) Lịch đặt (nhân bản cấu trúc từ một lịch có sẵn của học viên, đổi gia sư/trạng thái/thời điểm)
INSERT INTO bookings (id, student_id, tutor_profile_id, subject_id, grade_level_id, type, mode, status, hourly_rate,
                      total_amount, created_at)
SELECT gen_random_uuid(), c.student_id, t.id, ts.subject_id, ts.grade_level_id, 'Single',
       (ARRAY['Online','Offline'])[1 + floor(random() * 2)::int],
       (ARRAY['Pending','Confirmed','Completed','Cancelled'])[1 + floor(random() * 4)::int],
       t.hourly_rate, t.hourly_rate, now() - (g * interval '1 hour')
FROM _ctx c
CROSS JOIN generate_series(1, 600) g
CROSS JOIN LATERAL (SELECT id, hourly_rate FROM tutor_profiles WHERE status = 'Approved' ORDER BY random() LIMIT 1) t
CROSS JOIN LATERAL (SELECT subject_id, grade_level_id FROM tutor_subjects WHERE tutor_profile_id = t.id LIMIT 1) ts
WHERE g > 0;

-- 4) Hội thoại AI + tài liệu ghi chú
INSERT INTO ai_conversations (id, owner_id, title, message_count, last_message_at, created_at)
SELECT gen_random_uuid(), c.student_id, 'Hội thoại thử tải ' || g, 0, now() - (g * interval '30 minutes'),
       now() - (g * interval '30 minutes')
FROM _ctx c, generate_series(1, 300) g;

INSERT INTO learning_documents (id, owner_id, kind, title, size_bytes, sha256, note_text, status, page_count, chunk_count,
                                attempts, next_attempt_at, created_at, processed_at)
SELECT gen_random_uuid(), c.student_id, 'Note', 'Ghi chú thử tải ' || g, 100, md5(g::text) || md5((g + 1)::text),
       'Nội dung ghi chú ' || g, 'Ready', 1, 0, 0, now(), now() - (g * interval '1 hour'), now()
FROM _ctx c, generate_series(1, 200) g;

COMMIT;
ANALYZE;
