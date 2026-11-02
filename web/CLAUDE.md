# web/ — React 19 + TypeScript + Vite
- Scripts: `dev`, `build`, `lint` (eslint), `test` (vitest), `gen:api` (sinh client từ http://localhost:5080/openapi/v1.json bằng openapi-typescript + openapi-fetch hoặc orval), `e2e` (Playwright).
- Thư mục: `src/app` (router, providers), `src/features/<feature>`, `src/components/ui` (shadcn), `src/lib`.
- Không sửa tay file trong `src/api/generated/`.
- Auth: access token trong bộ nhớ, refresh token ở cookie HttpOnly (backend set). Route bảo vệ theo vai trò.
