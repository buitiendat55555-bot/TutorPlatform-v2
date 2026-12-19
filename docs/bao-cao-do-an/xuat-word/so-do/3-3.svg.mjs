// Kiến trúc tổng thể (cùng nội dung khối Mermaid thứ ba của Chương 3), vẽ tay thành các tầng để
// in vừa khổ A4: bản `flowchart` tự dàn trang rộng gấp 2,5 lần khổ giấy.
const W = 800;
const parts = [];
const esc = (s) => s.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");

function box(x, y, w, h, lines, { fill = "#efefef", bold = false, title, dashed = false, rounded = false } = {}) {
  parts.push(
    `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${rounded ? 10 : 3}" fill="${fill}" stroke="#333" stroke-width="1.3"${dashed ? ' stroke-dasharray="6 4"' : ""}/>`,
  );
  if (title) {
    parts.push(`<text x="${x + 10}" y="${y + 20}" font-size="15" font-weight="bold">${esc(title)}</text>`);
  }
  const lh = 18;
  const start = y + h / 2 - ((lines.length - 1) * lh) / 2 + 5;
  lines.forEach((l, i) => {
    parts.push(
      `<text x="${x + w / 2}" y="${start + i * lh}" text-anchor="middle" font-size="15"${bold && i === 0 ? ' font-weight="bold"' : ""}>${esc(l)}</text>`,
    );
  });
}
function cylinder(x, y, w, h, lines) {
  const e = 9;
  parts.push(
    `<path d="M${x} ${y + e} A${w / 2} ${e} 0 0 1 ${x + w} ${y + e} V${y + h - e} A${w / 2} ${e} 0 0 1 ${x} ${y + h - e} Z" fill="#efefef" stroke="#333" stroke-width="1.3"/>`,
    `<path d="M${x} ${y + e} A${w / 2} ${e} 0 0 0 ${x + w} ${y + e}" fill="none" stroke="#333" stroke-width="1.3"/>`,
  );
  lines.forEach((l, i) =>
    parts.push(`<text x="${x + w / 2}" y="${y + h / 2 + 8 + (i - (lines.length - 1) / 2) * 18}" text-anchor="middle" font-size="15">${esc(l)}</text>`),
  );
}
function arrow(x1, y1, x2, y2, { dashed = false, label, lx, ly, anchor = "start" } = {}) {
  parts.push(
    `<line x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" stroke="#333" stroke-width="1.4" marker-end="url(#a)"${dashed ? ' stroke-dasharray="6 4"' : ""}/>`,
  );
  if (label) parts.push(`<text x="${lx}" y="${ly}" font-size="14" font-style="italic" text-anchor="${anchor}">${esc(label)}</text>`);
}

// Tầng 1: ứng dụng khách
box(20, 10, 560, 120, [], { fill: "#fafafa", title: "Ứng dụng khách" });
box(35, 38, 300, 80, ["App Flutter (Android)", "Riverpod · go_router · dio", "signalr_netcore · flutter_webrtc · record"], { bold: true });
box(350, 38, 215, 80, ["Web React (cơ bản)", "TanStack Query", "client sinh từ OpenAPI"], { bold: true });
box(600, 40, 180, 78, ["STUN/TURN", "media WebRTC", "P2P / mesh"]);
parts.push(`<polyline points="185,38 185,24 690,24 690,40" fill="none" stroke="#333" stroke-width="1.3" stroke-dasharray="6 4"/>`);

arrow(300, 130, 300, 172, { label: "HTTPS + JWT · WebSocket (SignalR) · SSE", lx: 310, ly: 156 });

// Tầng 2: Api
box(20, 172, 760, 112, [], { fill: "#fafafa", title: "TutorPlatform.Api — ASP.NET Core 10" });
box(35, 200, 260, 72, ["Minimal API endpoints", "RequireAuthorization + policy", "ProblemDetails · rate limit"], { bold: true });
box(305, 200, 270, 72, ["SignalR hubs", "/hubs/chat · /hubs/notifications", "/hubs/classroom"], { bold: true });
box(585, 200, 180, 72, ["SSE", "luồng trả lời AI"], { bold: true });

arrow(400, 284, 400, 322);

// Tầng 3: Application
box(20, 322, 760, 100, [], { fill: "#fafafa", title: "TutorPlatform.Application" });
box(35, 350, 340, 60, ["Mediator: Command/Query + Handler", "FluentValidation · Result<T>"], { bold: true });
box(400, 350, 365, 60, ["Trợ giảng: RAG, bài ôn, kiểm tra nhanh,", "gợi ý bài tập + bộ giải C#"], { bold: true });

// Tầng 4: Infrastructure (trái) và Domain (phải)
const infY = 478;
box(20, infY, 560, 170, [], { fill: "#fafafa", title: "TutorPlatform.Infrastructure (cài đặt các interface)" });
box(35, infY + 30, 160, 56, ["Whisper.net"]);
box(205, infY + 30, 365, 56, ["IFileStorage · IEmailSender · IPushSender"]);
box(35, infY + 98, 160, 56, ["EF Core + Npgsql", "+ pgvector"]);
box(205, infY + 98, 165, 56, ["IPaymentGateway:", "VNPay / Simulated"]);
box(380, infY + 98, 190, 56, ["IChatClient · IEmbedding-", "Generator · LocalOnlyGuard"]);
box(610, infY + 40, 170, 90, ["TutorPlatform.Domain", "entity · value object", "sự kiện miền"], { bold: true });

arrow(560, 422, 660, infY + 40);
arrow(300, infY, 300, 424, { dashed: true, label: "cài đặt interface", lx: 310, ly: 455 });

// Tầng 5: hệ thống ngoài, ngay dưới phần cài đặt tương ứng
const extY = infY + 205;
cylinder(35, extY, 160, 66, ["PostgreSQL 17", "+ pgvector"]);
box(205, extY + 5, 165, 56, ["VNPay sandbox"], { rounded: true });
box(380, extY, 290, 66, ["Ollama cục bộ", "qwen2.5 7B/3B · qwen2.5vl:3b", "nomic-embed-text"], { rounded: true });
arrow(115, infY + 154, 115, extY);
arrow(287, infY + 154, 287, extY + 5);
arrow(475, infY + 154, 475, extY);

const H = extY + 80;
export default `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}" font-family="Times New Roman, serif">
<defs><marker id="a" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="8" markerHeight="8" orient="auto-start-reverse"><path d="M0 0 L10 5 L0 10 z" fill="#333"/></marker></defs>
<rect width="${W}" height="${H}" fill="#fff"/>
${parts.join("\n")}
</svg>`;
