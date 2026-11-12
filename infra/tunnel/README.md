# Cloudflare Tunnel + Caddy cho Ollama

Dòng chảy: API (Render) -> `https://ollama.<domain>` (Cloudflare Tunnel) -> Caddy kiểm `X-Tunnel-Key` -> Ollama trên máy.

1. `cp .env.example .env`, điền `TUNNEL_SECRET` (`openssl rand -hex 32`) và `TUNNEL_TOKEN`.
2. Cloudflare Zero Trust -> Networks -> Tunnels -> tạo tunnel, public hostname trỏ `http://caddy:8080`.
3. `docker compose up -d`. Tự kiểm: `curl -i http://127.0.0.1:8088/api/tags` (401) và thêm `-H "X-Tunnel-Key: $TUNNEL_SECRET"` (200 khi Ollama chạy).
4. Trên Render: `AI__Endpoint=https://ollama.<domain>`, `AI__AllowRemoteEndpoint=true`, `AI__EndpointHeaders__X-Tunnel-Key=<TUNNEL_SECRET>`.

Laptop tắt thì API báo trợ giảng ngoại tuyến, các chức năng khác vẫn chạy. Đổi `TUNNEL_SECRET` định kỳ.
