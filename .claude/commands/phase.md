---
description: Thực hiện trọn một giai đoạn trong docs/ROADMAP.md (lập kế hoạch, code, test, review, cập nhật roadmap)
argument-hint: <số giai đoạn, ví dụ 1>
---
Thực hiện **giai đoạn $ARGUMENTS** trong @docs/ROADMAP.md, bám theo @docs/YEU-CAU.md và CLAUDE.md.

1. Đọc tiêu chí "xong" của giai đoạn. Kiểm tra giai đoạn trước đã ☑ chưa; nếu chưa, dừng và báo.
2. Tạo nhánh `phase-$ARGUMENTS-<ten-ngan>`.
3. Dùng skill `superpowers:writing-plans` lập kế hoạch chi tiết, lưu `docs/plans/phase-$ARGUMENTS.md`. Trình bày kế hoạch tóm tắt và **chờ tôi đồng ý** trước khi code.
4. Thực thi từng task (ưu tiên `superpowers:subagent-driven-development`), giao đúng subagent chuyên môn (backend-dotnet / web-react / mobile-flutter / ai-local). Mỗi task: test trước → code → test xanh → commit.
5. Gọi `qa-tester` bổ sung test thiếu, `code-reviewer` và `security-auditor` review toàn bộ thay đổi; sửa các mục Nghiêm trọng/High.
6. Chạy `/check`. Cập nhật trạng thái ☑ trong ROADMAP, ghi ADR nếu có quyết định kiến trúc.
7. Tóm tắt: đã làm gì, cách chạy thử, điều còn tồn đọng. Hỏi tôi trước khi push hoặc mở PR.
