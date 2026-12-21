# web/ — React 19 + TypeScript + Vite
- Scripts: `dev`, `build`, `lint` (eslint), `test` (vitest), `gen:api` (sinh client từ http://localhost:5080/openapi/v1.json bằng openapi-typescript + openapi-fetch hoặc orval), `e2e` (Playwright).
- Thư mục: `src/app` (router, providers), `src/features/<feature>`, `src/components/ui` (shadcn), `src/lib`.
- Không sửa tay file trong `src/api/generated/`.
- Auth: access token trong bộ nhớ, refresh token trong `localStorage` (`tp.rt`) vì API trả refresh token trong body (ADR 0002, ADR 0010). Route bảo vệ theo vai trò.
- **Giao diện**: bắt buộc theo skill `ui-design-system` (token màu/chữ trong `src/styles/tokens.css`, một họ font Be Vietnam Pro, tiêu đề dùng lớp `font-display` + `font-extrabold`; Patrick Hand (`font-hand`) chỉ cho lời nhắn ngắn; icon Phosphor; logo `BrandMark` trong `src/app/layouts/Brand.tsx`). Không gradient tím, không để shadcn mặc định. Mỗi trang mới: chụp màn hình bằng MCP playwright (1440px + 390px, sáng + tối) và tự soi trước khi báo xong.
