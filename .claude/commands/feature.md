---
description: Thêm một tính năng nhỏ/lẻ xuyên suốt backend → web → mobile
argument-hint: <mô tả tính năng>
---
Tính năng cần làm: $ARGUMENTS

1. Nếu yêu cầu chưa rõ, dùng `superpowers:brainstorming` hỏi tôi tối đa 3 câu, rồi viết đặc tả ngắn (tác nhân, luồng chính, luồng lỗi, dữ liệu).
2. Backend trước (skill `dotnet-api-feature`, subagent `backend-dotnet`), sau đó `npm run gen:api`, rồi web (`web-react`) và mobile (`mobile-flutter`) nếu tính năng có giao diện.
3. Test ở mọi tầng, chạy `/check`, nhờ `code-reviewer` review, commit theo Conventional Commits tiếng Việt.
