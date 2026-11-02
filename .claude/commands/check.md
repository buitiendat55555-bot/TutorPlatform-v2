---
description: Chạy toàn bộ build, lint, test của backend, web, mobile và báo kết quả
allowed-tools: Bash(dotnet *), Bash(npm *), Bash(npx *), Bash(flutter *), Bash(dart *), Bash(git status)
---
Chạy lần lượt (bỏ qua phần chưa tồn tại) và tổng hợp bảng kết quả Pass/Fail kèm số test:
1. `dotnet build backend/TutorPlatform.slnx -warnaserror` và `dotnet test backend/TutorPlatform.slnx --filter "Category!=AI"`
2. `cd web && npm run lint && npx tsc --noEmit && npm run test -- --run`
3. `cd mobile && flutter analyze && flutter test`
Nếu có lỗi: chỉ ra nguyên nhân gốc và đề xuất sửa; không tự sửa trừ khi tôi yêu cầu.
