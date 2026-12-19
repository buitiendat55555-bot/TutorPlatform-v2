// Sơ đồ use case tổng quát (cùng nội dung khối Mermaid đầu tiên của Chương 3) vẽ theo ký hiệu UML:
// tác nhân hình người, use case hình ellipse, khung hệ thống. Mermaid không có loại sơ đồ này, bản
// `flowchart` khi in A4 chữ chỉ còn khoảng 3 pt nên vẽ tay bằng SVG.
const W = 800;
const groups = [
  { title: "Tìm và đặt", items: [
    { id: "U1", t: "Gợi ý gia sư bằng mô tả tự nhiên", hv: 1, ai: 1 },
    { id: "U2", t: "Tìm, lọc, xem hồ sơ gia sư", hv: 1 },
    { id: "U3", t: "Đặt lịch và thanh toán", hv: 1, vnp: 1 },
  ] },
  { title: "Lớp học trực tuyến", items: [
    { id: "U4", t: "Vào lớp 1-1 / lớp nhóm: video, bảng trắng", hv: 1, gs: 1 },
    { id: "U5", t: "Ghi lời giảng", gs: 1, ai: 1 },
    { id: "U6", t: "Đặt đồng hồ giải lao", gs: 1 },
    { id: "U7", t: "Thả cảm xúc, báo mức hiểu bài", hv: 1 },
    { id: "U8", t: "Bấm “Em chưa hiểu”", hv: 1, ai: 1 },
    { id: "U9", t: "Mở kiểm tra nhanh", gs: 1, ai: 1 },
    { id: "U10", t: "Trả lời kiểm tra nhanh", hv: 1 },
  ] },
  { title: "Trợ giảng và ôn tập", items: [
    { id: "U11", t: "Hỏi trợ giảng (RAG, 3 chế độ)", hv: 1, ai: 1 },
    { id: "U12", t: "Chụp bài tập, xin gợi ý từng bước", hv: 1, ai: 1 },
    { id: "U13", t: "Hỏi bằng giọng nói", hv: 1, ai: 1 },
    { id: "U14", t: "Tạo bài ôn từ buổi học", hv: 1, gs: 1, ai: 1 },
    { id: "U15", t: "Ôn thẻ Leitner", hv: 1 },
    { id: "U16", t: "Học tập trung 25 phút", hv: 1 },
  ] },
  { title: "Quản trị", items: [{ id: "U17", t: "Duyệt gia sư, xử lý khiếu nại, đối soát", qt: 1 }] },
];

const cx = 400, rx = 165, ry = 19, step = 46;
const sysL = 205, sysR = 595;
let y = 40;
const out = [];
const lines = [];
const pos = {};
for (const g of groups) {
  const top = y;
  y += 50;
  const first = y;
  for (const it of g.items) {
    pos[it.id] = { ...it, cy: y };
    y += step;
  }
  const bottom = y - step + ry + 16;
  out.push(`<rect x="${sysL + 12}" y="${top}" width="${sysR - sysL - 24}" height="${bottom - top}" rx="6" fill="none" stroke="#999" stroke-dasharray="5 4"/>`);
  out.push(`<text x="${sysL + 24}" y="${top + 20}" font-size="15" font-style="italic" fill="#444">${g.title}</text>`);
  y = bottom + 14;
  void first;
}
const sysBottom = y;

function actor(x, ay, label, sub) {
  const s = [];
  s.push(`<circle cx="${x}" cy="${ay - 30}" r="10" fill="#fff" stroke="#222" stroke-width="1.6"/>`);
  s.push(`<line x1="${x}" y1="${ay - 20}" x2="${x}" y2="${ay + 6}" stroke="#222" stroke-width="1.6"/>`);
  s.push(`<line x1="${x - 16}" y1="${ay - 10}" x2="${x + 16}" y2="${ay - 10}" stroke="#222" stroke-width="1.6"/>`);
  s.push(`<line x1="${x}" y1="${ay + 6}" x2="${x - 12}" y2="${ay + 26}" stroke="#222" stroke-width="1.6"/>`);
  s.push(`<line x1="${x}" y1="${ay + 6}" x2="${x + 12}" y2="${ay + 26}" stroke="#222" stroke-width="1.6"/>`);
  s.push(`<text x="${x}" y="${ay + 46}" text-anchor="middle" font-size="16" font-weight="bold">${label}</text>`);
  if (sub) s.push(`<text x="${x}" y="${ay + 64}" text-anchor="middle" font-size="13" fill="#444">${sub}</text>`);
  return s.join("");
}

const P = Object.values(pos);
const avg = (arr) => arr.reduce((a, b) => a + b, 0) / arr.length;
const hvY = avg(P.filter((p) => p.hv).map((p) => p.cy));
const gsY = avg(P.filter((p) => p.gs).map((p) => p.cy));
const actors = [
  { key: "hv", x: 70, y: hvY, label: "Học viên", side: "L" },
  { key: "gs", x: 730, y: gsY, label: "Gia sư", side: "R" },
  { key: "vnp", x: 730, y: pos.U3.cy, label: "VNPay", sub: "(hoặc cổng giả lập)", side: "R" },
  { key: "qt", x: 730, y: pos.U17.cy, label: "Quản trị", side: "R" },
];
for (const a of actors) {
  for (const p of P.filter((p) => p[a.key])) {
    const ex = a.side === "L" ? cx - rx : cx + rx;
    const ax = a.side === "L" ? a.x + 18 : a.x - 18;
    lines.push(`<line x1="${ax}" y1="${a.y - 10}" x2="${ex}" y2="${p.cy}" stroke="#555" stroke-width="1.1"/>`);
  }
}
const ellipses = P.map((p) =>
  `<ellipse cx="${cx}" cy="${p.cy}" rx="${rx}" ry="${ry}" fill="${p.ai ? "#dcdcdc" : "#fff"}" stroke="#222" stroke-width="1.3"/>` +
  `<text x="${cx}" y="${p.cy + 5}" text-anchor="middle" font-size="15">${p.t}</text>`,
).join("");

const legendY = sysBottom + 26;
const H = legendY + 34;
export default `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}" font-family="Times New Roman, serif">
<rect width="${W}" height="${H}" fill="#fff"/>
<rect x="${sysL}" y="8" width="${sysR - sysL}" height="${sysBottom - 8}" fill="#fafafa" stroke="#222" stroke-width="1.6"/>
<text x="${(sysL + sysR) / 2}" y="30" text-anchor="middle" font-size="17" font-weight="bold">Hệ thống Gia Sư Việt</text>
${lines.join("\n")}
${out.join("\n")}
${ellipses}
${actors.map((a) => actor(a.x, a.y, a.label, a.sub)).join("\n")}
<ellipse cx="${40}" cy="${legendY}" rx="18" ry="9" fill="#dcdcdc" stroke="#222"/>
<text x="${66}" y="${legendY + 5}" font-size="14">Use case có tác nhân hệ thống Trợ giảng AI tham gia (Ollama, Whisper chạy cục bộ)</text>
</svg>`;
