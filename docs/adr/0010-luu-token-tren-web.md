# ADR 0010 — Lưu token trên web: access token trong bộ nhớ, refresh token trong localStorage

- Trạng thái: Chấp nhận
- Ngày: 2026-11-08
- Giai đoạn: 5 (Web React) — quyết định W1, W2 trong `docs/plans/phase-5.md`

## Bối cảnh
ADR 0002 chọn refresh token mờ **gửi trong body** (không cookie) vì web (Cloudflare Pages) khác domain với API (Render) và mobile không có cookie jar tự nhiên. Web vì vậy phải tự giữ cả hai token. `web/CLAUDE.md` ban đầu ghi "refresh token ở cookie HttpOnly (backend set)" — không khớp API thật: backend không set cookie nào. Yêu cầu: giữ phiên khi tải lại trang và khi mở tab mới, refresh không gây đăng xuất oan khi nhiều request/nhiều tab cùng gặp 401 (backend có ân hạn 30 s, ADR 0002), giảm thiểu rủi ro XSS.

## Quyết định
1. **Access token chỉ trong bộ nhớ** (biến module trong `features/auth/authStore.ts`), không đưa vào React state toàn cục; component đọc trạng thái phiên (`unknown | authenticated | anonymous`, người dùng, vai trò đang dùng) qua `useSyncExternalStore`. Tải lại trang thì mất access token — khôi phục bằng refresh.
2. **Refresh token trong `localStorage['tp.rt']`.** Khởi động app: có `tp.rt` ⇒ gọi `/api/auth/refresh` trước khi render route bảo vệ (hiện khung chờ), không có ⇒ khách. Vai trò đang dùng của người nhiều vai trò lưu `localStorage['tp.role']` (chỉ là tiện lợi giao diện).
3. **Refresh tự động trong wrapper `fetch` của openapi-fetch** (`api/client.ts`): gắn `Authorization`; chủ động refresh khi access token còn < 60 s; gặp 401 thì refresh **một lần** rồi gửi lại request (clone). **Single-flight**: một Promise dùng chung trong tab; giữa các tab xếp hàng bằng `navigator.locks.request('tp-refresh')`, tab xong trước phát phiên mới qua `BroadcastChannel('tp-auth')` và tab đang chờ thấy `tp.rt` đã đổi thì dùng luôn thay vì gửi refresh token cũ. Đăng xuất cũng phát qua kênh này.
4. **Refresh bị từ chối (4xx) ⇒ xoá phiên cục bộ**; route bảo vệ chuyển `/dang-nhap?next=<đường dẫn>` (chỉ nhận `next` nội bộ: bắt đầu `/`, không `//`, `/\`, ký tự điều khiển). Lỗi mạng/5xx khi refresh ⇒ giữ `tp.rt`.
5. **Đăng xuất**: `POST /api/auth/logout` (thu hồi cả chuỗi ở server, bỏ qua lỗi) ⇒ xoá `tp.rt`, `queryClient.clear()`, phát `logout` sang tab khác (GĐ4/Task 9: ngắt mọi hub SignalR).

## Phương án đã cân nhắc
- **Cookie HttpOnly + `SameSite=None; Secure`** cho refresh token: chống đọc token qua XSS tốt hơn, nhưng cần đổi backend (set/xoá cookie, endpoint refresh đọc cookie), thêm chống CSRF cho endpoint refresh/logout, và cookie bên thứ ba ngày càng bị trình duyệt chặn (web và API khác site). Để backlog GĐ8 nếu triển khai cùng site (vd. API dưới subdomain của web).
- **`sessionStorage`**: mất phiên khi mở link trong tab mới — trải nghiệm kém.
- **Cả hai token trong bộ nhớ**: mất phiên mỗi lần tải lại trang.

## Hệ quả / giảm thiểu rủi ro
- XSS đọc được `tp.rt` ⇒ chiếm phiên tới khi refresh token bị xoay/thu hồi. Giảm thiểu: cấm `dangerouslySetInnerHTML` (ESLint, W13), mọi nội dung người dùng render dạng text, không thư viện render HTML; CSP chặt `script-src 'self'` ở Cloudflare Pages (GĐ8; script chống nháy theme vì thế là file tĩnh `public/theme-init.js`, không inline); backend xoay vòng refresh token và thu hồi cả chuỗi khi phát hiện dùng lại (ADR 0002).
- Không log token, không đặt token lên URL (trừ `access_token` của SignalR WebSocket do thư viện tự thêm).
- `web/CLAUDE.md` sửa dòng Auth cho khớp quyết định này.
