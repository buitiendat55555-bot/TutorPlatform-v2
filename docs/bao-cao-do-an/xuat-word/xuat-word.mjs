// Gộp 5 chương docs/bao-cao-do-an/chuong-*.md + tài liệu tham khảo + phụ lục thành một tệp Word
// theo định dạng đồ án chuyên ngành HUTECH: A4, Times New Roman 13, giãn dòng 1,5, lề trái 3 cm
// (trên 2, dưới 2, phải 2), mục lục / danh mục hình / danh mục bảng tự động, đánh số chương, mục,
// hình, bảng; ảnh chụp màn hình app chèn đúng chỗ. Chỗ nhóm phải tự điền ghi [CẦN ĐIỀN] tô vàng.
//
// Chạy: npm run so-do (vẽ sơ đồ, khi chương 3 đổi) rồi npm run build [-- <đường dẫn .docx ra>]
// Mặc định ghi ra C:\DoAn\BaoCao-GiaSuViet.docx (ngoài repo).
import { readFileSync, writeFileSync, existsSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { marked } from "marked";
import { imageSize } from "image-size";
import {
  AlignmentType,
  BorderStyle,
  Document,
  ExternalHyperlink,
  Footer,
  HeadingLevel,
  ImageRun,
  LevelFormat,
  LineRuleType,
  Packer,
  PageBreak,
  PageNumber,
  NumberFormat,
  Paragraph,
  ShadingType,
  StyleLevel,
  Tab,
  TabStopType,
  Table,
  TableCell,
  TableOfContents,
  TableRow,
  TextRun,
  VerticalAlign,
  WidthType,
} from "docx";
import { estimatePageNumbersWith } from "docx/layout";

const here = dirname(fileURLToPath(import.meta.url));
const baoCao = join(here, "..");
const docsDir = join(baoCao, "..");
const outPath = resolve(process.argv[2] ?? "C:/DoAn/BaoCao-GiaSuViet.docx");

// ---------- Định dạng ----------
const FONT = "Times New Roman";
const MONO = "Courier New";
const BODY = 26; // 13 pt (nửa điểm)
const cm = (v) => Math.round((v / 2.54) * 1440); // cm → DXA
const TEXT_WIDTH = cm(21 - 3 - 2); // 16 cm
const LINE_15 = { line: 360, lineRule: LineRuleType.AUTO };
const MARK = "\u2063CAN_DIEN\u2063"; // dấu tạm cho [CẦN ĐIỀN]

// ---------- Nội dung nguồn và các chỉnh cho bản Word ----------
const sources = [
  "chuong-1-tong-quan.md",
  "chuong-2-co-so-ly-thuyet.md",
  "chuong-3-phan-tich-thiet-ke.md",
  "chuong-4-cai-dat-kiem-thu.md",
  "chuong-5-ket-luan.md",
].map((f) => ({ chapter: Number(f.match(/\d/)[0]), md: readFileSync(join(baoCao, f), "utf8") }));

// Ghi chú dành cho bản nháp Markdown, không hợp với cuốn báo cáo in: bỏ hoặc viết lại.
const edits = [
  [/^> Bản nháp, cập nhật đến Đợt 13[^\n]*\n\n/m, ""],
  [
    " Số tham chiếu `[n]` trỏ tới danh mục tài liệu tham khảo (`docs/bao-cao/tai-lieu-tham-khao.md`, **[Nhóm bổ sung]** khi hoàn thiện).",
    " Số tham chiếu [n] trỏ tới danh mục Tài liệu tham khảo ở cuối báo cáo.",
  ],
  [" Mọi sơ đồ viết bằng Mermaid; tên bảng", " Tên bảng"],
  ["Mermaid không có loại sơ đồ use case riêng nên dùng `flowchart`. Hình bo tròn là tác nhân, hình chữ nhật bo góc là use case. ", "Hình 3.1 vẽ theo ký hiệu UML: hình người là tác nhân, hình ellipse là use case. "],
  ["Sơ đồ dưới chỉ giữ các thực thể", "Các sơ đồ, chia nhỏ cho dễ đọc khi in, chỉ giữ các thực thể"],
  [" Đường dẫn ảnh tính từ thư mục `docs/bao-cao-do-an/`.", ""],
  [
    "- Tài liệu tham khảo, phụ lục cài đặt (dùng lại `docs/bao-cao/phu-luc-cai-dat.md` và `docs/CHAY-DEMO-LOCAL.md`).",
    "- Tài liệu tham khảo và phụ lục hướng dẫn cài đặt, chạy hệ thống.",
  ],
  [/\n> \*\*\[Nhóm bổ sung\]\*\* Lời cảm ơn, tên giảng viên hướng dẫn, thông tin nhóm, ngày hoàn thành\.\n?/, "\n"],
];
for (const s of sources) {
  for (const [from, to] of edits) s.md = s.md.replace(from, to);
  if (s.md.includes("Bản nháp, cập nhật")) throw new Error("chưa bỏ ghi chú bản nháp");
}

// Ảnh chụp màn hình chèn thêm (sau đoạn văn có chứa chuỗi `after`), để minh hoạ đúng chỗ.
const extraFigures = [
  {
    after: "Web chỉ đồng bộ màu, font và logo.",
    caption: "Nhận diện “Vở ô li” ở chế độ sáng (giấy kẻ ô) và tối (bảng đen)",
    images: [
      ["screenshots/dot-12/may-ao/chung-01-dang-nhap-sang-sau.png", "Đăng nhập (sáng)"],
      ["screenshots/dot-12/may-ao/hs-01-trang-chu-sang-sau.png", "Trang chủ (sáng)"],
      ["screenshots/dot-12/may-ao/hs-01-trang-chu-toi-sau.png", "Trang chủ (tối)"],
      ["screenshots/dot-12/may-ao/gs-01-tong-quan-toi-sau.png", "Gia sư (tối)"],
    ],
  },
  {
    after: "Ảnh golden 360 dp của đồng hồ giải lao",
    caption: "Công cụ trong lớp học (ảnh golden 360 dp)",
    images: [
      ["screenshots/dot-12/sau/15-phong-hoc-dong-ho-phan-hoi-sang.png", "Đồng hồ và phản hồi"],
      ["screenshots/dot-12/sau/15b-phong-hoc-giai-lao-sang.png", "Giờ giải lao"],
      ["screenshots/dot-12/sau/16-phong-hoc-loi-giang-sang.png", "Lời giảng trực tiếp"],
      ["screenshots/dot-12/sau/17-kiem-tra-nhanh-sang.png", "Kiểm tra nhanh"],
    ],
  },
  {
    after: "Ảnh chế độ tối (bảng đen) dùng hậu tố",
    caption: "Chụp bài tập có gợi ý từng bước, tóm tắt buổi học và bài ôn",
    images: [
      ["screenshots/dot-12/sau/21-chup-bai-goi-y-sang.png", "Chụp bài, gợi ý"],
      ["screenshots/dot-12/may-ao/hs-12-tom-tat-sang-sau.png", "Tóm tắt buổi học"],
      ["screenshots/dot-12/may-ao/hs-11-bai-on-quiz-sang-sau.png", "Câu hỏi bài ôn"],
      ["screenshots/dot-12/may-ao/hs-10b-the-on-mat-sau-sang-sau.png", "Mặt sau thẻ ôn"],
    ],
  },
  {
    after: "Ảnh chụp ở `docs/screenshots/dot-13/release-lan/`",
    caption: "Bản release thử LAN chạy trên máy ảo Android",
    images: [
      ["screenshots/dot-13/release-lan/04-cong-thanh-toan.png", "Cổng thanh toán giả lập"],
      ["screenshots/dot-13/release-lan/05-ket-qua-thanh-toan.png", "Thanh toán thành công"],
      ["screenshots/dot-13/release-lan/07-phong-hoc.png", "Phòng học 1-1"],
      ["screenshots/dot-13/release-lan/08-gio-giai-lao.png", "Thông báo giải lao"],
    ],
  },
];

// Tên bảng theo thứ tự xuất hiện trong từng chương (bảng ảnh chụp màn hình không tính).
const tableCaptions = {
  1: ["Tác nhân và phạm vi sử dụng", "So sánh với một số sản phẩm hiện có (khảo sát ngày 21/12/2026)"],
  2: [
    "Bốn dự án backend theo Clean Architecture",
    "Thư viện chính của ứng dụng Flutter",
    "Các mô hình AI chạy cục bộ",
  ],
  3: [
    "Tác nhân của hệ thống",
    "Yêu cầu chức năng và trạng thái thực hiện",
    "Yêu cầu phi chức năng và kết quả đo",
    "Đặc tả rút gọn use case “Bấm ‘Em chưa hiểu’” (U8)",
    "Các quyết định kiến trúc chính",
    "Thiết kế bảo mật theo OWASP Top 10",
  ],
  4: [
    "Môi trường cài đặt và đo",
    "Chiến lược kiểm thử theo lớp",
    "Số lượng test tự động qua các đợt",
    "Kết quả đánh giá chất lượng trợ giảng AI",
    "Độ trễ token đầu tiên trước và sau tối ưu",
    "Kết quả chạy test trên máy dev thay cho CI (lần chạy cuối)",
  ],
  5: [],
  A: ["Công cụ cần có để chạy hệ thống"],
  B: [
    "Số lượng test tự động qua từng đợt (đầy đủ)",
    "Bốn lỗi do kịch bản demo trên máy ảo tìm ra",
    "Dung lượng APK theo cách build",
    "Các job CI trên GitHub Actions",
  ],
};
// Sơ đồ (khối mermaid thứ i của chương) → ảnh trong ../hinh và tên hình.
const diagramCaptions = {
  "3-1": [["so-do-3-1.png", "Sơ đồ use case tổng quát của hệ thống"]],
  "3-2": [
    ["so-do-3-2a.png", "Sơ đồ thực thể – liên kết (rút gọn): đặt lịch và thanh toán", 330],
    ["so-do-3-2b.png", "Sơ đồ thực thể – liên kết (rút gọn): sổ cái của ví escrow"],
  ],
  "3-3": [["so-do-3-3.png", "Kiến trúc tổng thể của hệ thống", 470]],
  "3-4": [["so-do-3-4.png", "Sơ đồ tuần tự: lớp học (lời giảng, “Em chưa hiểu”, kiểm tra nhanh)", 590]],
  "3-5": [["so-do-3-5.png", "Sơ đồ tuần tự: hỏi trợ giảng có RAG và gợi ý bài tập có máy kiểm"]],
};

// ---------- Tiện ích dựng đoạn văn ----------
const decode = (s) =>
  s
    .replace(/&quot;/g, '"')
    .replace(/&#39;/g, "'")
    .replace(/&lt;/g, "<")
    .replace(/&gt;/g, ">")
    .replace(/&amp;/g, "&");

const markCanDien = (s) => s.replace(/\*\*\[Nhóm bổ sung\]\*\*|\[Nhóm bổ sung\]|\[CẦN ĐIỀN\]/g, MARK);

/** Đổi chuỗi (đã có dấu MARK) thành các TextRun, phần [CẦN ĐIỀN] tô vàng. */
function textRuns(text, style = {}) {
  const runs = [];
  const parts = text.split(MARK);
  parts.forEach((p, i) => {
    if (p) runs.push(new TextRun({ text: p, ...style }));
    if (i < parts.length - 1) runs.push(canDien());
  });
  return runs;
}
const canDien = (note) =>
  new TextRun({ text: note ? `[CẦN ĐIỀN: ${note}]` : "[CẦN ĐIỀN]", bold: true, highlight: "yellow" });

/** Các token inline của marked → TextRun. */
function inlineRuns(tokens, style = {}) {
  const runs = [];
  for (const t of tokens ?? []) {
    switch (t.type) {
      case "text":
        if (t.tokens) runs.push(...inlineRuns(t.tokens, style));
        else runs.push(...textRuns(decode(t.text), style));
        break;
      case "escape":
        runs.push(...textRuns(decode(t.text), style));
        break;
      case "strong":
        runs.push(...inlineRuns(t.tokens, { ...style, bold: true }));
        break;
      case "em":
        runs.push(...inlineRuns(t.tokens, { ...style, italics: true }));
        break;
      case "codespan":
        runs.push(new TextRun({ text: decode(t.text), ...style, font: MONO, size: style.size ? style.size - 2 : 22 }));
        break;
      case "link":
        // Địa chỉ web bấm được trong Word và PDF.
        if (/^https?:\/\//.test(t.href ?? "")) runs.push(new ExternalHyperlink({ link: t.href, children: inlineRuns(t.tokens, style) }));
        else runs.push(...inlineRuns(t.tokens, style));
        break;
      case "br":
        runs.push(new TextRun({ break: 1 }));
        break;
      case "html":
        break;
      case "del":
        runs.push(...inlineRuns(t.tokens, { ...style, strike: true }));
        break;
      default:
        runs.push(...textRuns(decode(t.raw ?? ""), style));
    }
  }
  return runs;
}

function bodyParagraph(children, opts = {}) {
  return new Paragraph({ style: "Body", children, ...opts });
}

// ---------- Hình và bảng ----------
const counters = { fig: 0, tab: 0 };
const figureList = [];
const tableList = [];
let chapterLabel = "1";

function figureCaption(text) {
  counters.fig += 1;
  const label = `Hình ${chapterLabel}.${counters.fig}`;
  figureList.push(label);
  return new Paragraph({
    style: "CaptionHinh",
    children: [new TextRun({ text: `${label}: `, bold: true }), ...textRuns(markCanDien(text))],
  });
}
function tableCaption(text) {
  counters.tab += 1;
  const label = `Bảng ${chapterLabel}.${counters.tab}`;
  tableList.push(label);
  return new Paragraph({
    style: "CaptionBang",
    children: [new TextRun({ text: `${label}: `, bold: true }), ...textRuns(markCanDien(text))],
  });
}

function readImage(path) {
  if (!existsSync(path)) throw new Error(`thiếu ảnh ${path}`);
  const data = readFileSync(path);
  const { width, height } = imageSize(data);
  return { data, width, height };
}

/** Ảnh sơ đồ: rộng tối đa 16 cm, cao tối đa 23 cm, không phóng to quá cỡ vẽ (ảnh vẽ ở 3x). */
function diagramParagraph(file, maxHeight) {
  const img = readImage(join(baoCao, "hinh", file));
  const maxW = 605; // 16 cm ở 96 dpi
  const maxH = maxHeight ?? 870; // 23 cm, chừa chỗ cho tên hình; một số sơ đồ đặt thấp hơn để không đẩy sang trang sau, để lại khoảng trống
  let w = Math.min(maxW, img.width / 3);
  let h = (w * img.height) / img.width;
  if (h > maxH) {
    h = maxH;
    w = (h * img.width) / img.height;
  }
  return new Paragraph({
    alignment: AlignmentType.CENTER,
    keepNext: true,
    spacing: { before: 120, after: 60 },
    children: [new ImageRun({ type: "png", data: img.data, transformation: { width: Math.round(w), height: Math.round(h) } })],
  });
}

const noBorders = {
  top: { style: BorderStyle.NONE, size: 0, color: "FFFFFF" },
  bottom: { style: BorderStyle.NONE, size: 0, color: "FFFFFF" },
  left: { style: BorderStyle.NONE, size: 0, color: "FFFFFF" },
  right: { style: BorderStyle.NONE, size: 0, color: "FFFFFF" },
  insideHorizontal: { style: BorderStyle.NONE, size: 0, color: "FFFFFF" },
  insideVertical: { style: BorderStyle.NONE, size: 0, color: "FFFFFF" },
};

/** Lưới ảnh chụp màn hình điện thoại, mỗi ảnh có nhãn nhỏ bên dưới. */
function screenshotGrid(items) {
  const n = items.length;
  const colW = Math.floor(TEXT_WIDTH / n);
  const imgW = Math.round((colW / 1440) * 96 * 0.9); // px
  const cells = items.map(([path, label]) => {
    const img = readImage(path);
    const h = Math.round((imgW * img.height) / img.width);
    return new TableCell({
      width: { size: colW, type: WidthType.DXA },
      borders: noBorders,
      verticalAlign: VerticalAlign.TOP,
      children: [
        new Paragraph({
          alignment: AlignmentType.CENTER,
          keepNext: true,
          children: [new ImageRun({ type: "png", data: img.data, transformation: { width: imgW, height: h } })],
        }),
        new Paragraph({
          alignment: AlignmentType.CENTER,
          keepNext: true,
          spacing: { before: 40, after: 0, line: 240 },
          children: [new TextRun({ text: label, italics: true, size: 22 })],
        }),
      ],
    });
  });
  return new Table({
    width: { size: colW * n, type: WidthType.DXA },
    columnWidths: Array(n).fill(colW),
    alignment: AlignmentType.CENTER,
    borders: noBorders,
    rows: [new TableRow({ cantSplit: true, children: cells })],
  });
}

function singleImage(path) {
  const img = readImage(path);
  const scale = Math.min(590 / img.width, 520 / img.height);
  return new Paragraph({
    alignment: AlignmentType.CENTER,
    keepNext: true,
    spacing: { before: 120, after: 60 },
    children: [
      new ImageRun({ type: "png", data: img.data, transformation: { width: Math.round(img.width * scale), height: Math.round(img.height * scale) } }),
    ],
  });
}

const cellText = (cell) => cell.text.replace(/[*`]/g, "");

/** Bảng dữ liệu: độ rộng cột theo độ dài chữ, hàng đầu in đậm nền xám, cỡ chữ 12. */
function dataTable(token) {
  const cols = token.header.length;
  const lens = Array(cols).fill(0);
  for (const row of [token.header, ...token.rows]) {
    row.forEach((c, i) => {
      lens[i] = Math.max(lens[i], Math.min(60, cellText(c).length));
    });
  }
  const weights = lens.map((l) => Math.max(8, l));
  const sum = weights.reduce((a, b) => a + b, 0);
  // Mỗi cột ít nhất đủ chỗ cho từ dài nhất (cỡ 12), để "Preply" hay "Integration" không bị cắt giữa từ.
  const minW = lens.map((_, i) =>
    Math.max(
      ...[token.header, ...token.rows].map((row) =>
        Math.max(...cellText(row[i]).split(/[\s/]+/).map((x) => Math.min(17, x.length) * (row[i].text.includes("`") ? 145 : 130) + 200)),
      ),
    ),
  );
  let widths = weights.map((w, i) => Math.max(minW[i], Math.floor((w / sum) * TEXT_WIDTH)));
  const slack = widths.map((w, i) => w - minW[i]);
  const over = widths.reduce((a, b) => a + b, 0) - TEXT_WIDTH;
  const totalSlack = slack.reduce((a, b) => a + b, 0);
  if (over > 0 && totalSlack > 0) widths = widths.map((w, i) => Math.floor(w - (slack[i] / totalSlack) * Math.min(over, totalSlack)));
  widths[cols - 1] += TEXT_WIDTH - widths.reduce((a, b) => a + b, 0);
  const border = { style: BorderStyle.SINGLE, size: 4, color: "000000" };
  const borders = { top: border, bottom: border, left: border, right: border };
  const mkRow = (cells, header) =>
    new TableRow({
      tableHeader: header,
      cantSplit: true,
      children: cells.map(
        (c, i) =>
          new TableCell({
            width: { size: widths[i], type: WidthType.DXA },
            borders,
            shading: header ? { type: ShadingType.CLEAR, color: "auto", fill: "E7E6E6" } : undefined,
            margins: { top: 40, bottom: 40, left: 80, right: 80 },
            verticalAlign: VerticalAlign.CENTER,
            children: [
              new Paragraph({
                style: "TableText",
                alignment: header ? AlignmentType.CENTER : AlignmentType.LEFT,
                children: inlineRuns(markTokens(c.tokens), header ? { bold: true } : {}),
              }),
            ],
          }),
      ),
    });
  return new Table({
    width: { size: TEXT_WIDTH, type: WidthType.DXA },
    columnWidths: widths,
    rows: [mkRow(token.header, true), ...token.rows.map((r) => mkRow(r, false))],
  });
}

/** Thay [Nhóm bổ sung] trong cây token inline bằng dấu MARK. */
function markTokens(tokens) {
  return (tokens ?? []).map((t) => {
    if (t.type === "strong" && /^\[Nhóm bổ sung\]$/.test(t.text)) return { type: "text", text: MARK };
    const copy = { ...t };
    if (copy.tokens) copy.tokens = markTokens(copy.tokens);
    else if (typeof copy.text === "string" && (copy.type === "text" || copy.type === "escape")) copy.text = markCanDien(copy.text);
    return copy;
  });
}

// ---------- Danh sách ----------
let listInstance = 0;
function listParagraphs(token, level = 0, out = []) {
  listInstance += 1;
  const instance = listInstance;
  for (const item of token.items) {
    let first = true;
    for (const t of item.tokens) {
      if (t.type === "list") {
        listParagraphs(t, level + 1, out);
      } else if (t.type === "text" || t.type === "paragraph") {
        const runs = inlineRuns(markTokens(t.tokens ?? [{ type: "text", text: t.text }]));
        out.push(
          new Paragraph({
            style: "ListBody",
            numbering: first
              ? { reference: token.ordered ? "so" : "cham", level, instance: token.ordered ? instance : undefined }
              : undefined,
            indent: first ? undefined : { left: 567 * (level + 1) },
            children: runs,
          }),
        );
        first = false;
      } else if (t.type === "space") {
        // bỏ qua
      } else {
        throw new Error(`token lạ trong danh sách: ${t.type}`);
      }
    }
  }
  return out;
}

// ---------- Chuyển một tệp Markdown ----------
function convert(md, { chapter, tables, appendix = false }) {
  const tokens = marked.lexer(md);
  const out = [];
  let tableIdx = 0;
  let mermaidIdx = 0;
  let pendingGrid = null; // bảng ảnh chờ chú thích "Hình x.y." ở khối trích dẫn ngay sau
  // Hướng dẫn khoa: khi đề cập tới bảng/hình phải nêu rõ số. Số do bộ xuất tự đánh, nên lời dẫn cũng tự chèn:
  // đoạn văn ngay trước có "bảng dưới"/"sơ đồ dưới"... thì thay bằng số; không thì thêm "(Bảng x.y)" cuối câu;
  // ngay trước không phải đoạn văn (tiêu đề, danh sách, bảng khác) thì thêm một câu dẫn ngắn.
  let lastPara = null; // { idx, raw } của đoạn văn vừa đẩy vào out
  const nextLabel = (kind, k = 1) => `${kind} ${chapterLabel}.${(kind === "Hình" ? counters.fig : counters.tab) + k}`;
  const renderPara = (raw) => bodyParagraph(inlineRuns(markTokens(marked.lexer(raw)[0].tokens)));
  function refer(labels, kind, caption) {
    const lab = labels.join(" và ");
    if (lastPara && !labels.some((l) => lastPara.raw.includes(l))) {
      let raw = lastPara.raw.trimEnd();
      const re = kind === "Bảng" ? /\b[Bb]ảng (dưới|sau)( đây)?/ : /\b([Ss]ơ đồ|[Hh]ình|[Ảả]nh) (dưới|sau)( đây)?/;
      if (re.test(raw)) raw = raw.replace(re, lab);
      else if (/[.:]\**$/.test(raw)) raw = raw.replace(/([.:])(\**)$/, ` (${lab})$1$2`);
      else raw = `${raw} (${lab}).`;
      out[lastPara.idx] = renderPara(raw);
    } else if (!lastPara) {
      const c = caption.replace(/[.\s]+$/, "");
      const lead = `${lab} ${kind === "Bảng" ? "trình bày" : "minh hoạ"} ${c.charAt(0).toLowerCase()}${c.slice(1)}.`;
      out.push(bodyParagraph(textRuns(markCanDien(lead))));
    }
    lastPara = null;
  }
  for (const tok of tokens) {
    if (!(["paragraph", "space", "table"].includes(tok.type) || (tok.type === "code" && tok.lang === "mermaid"))) lastPara = null;
    switch (tok.type) {
      case "heading": {
        const text = decode(tok.text).replace(/[*`]/g, "");
        if (tok.depth === 1) {
          let title;
          if (appendix) title = text.replace(/^Phụ lục( [A-Z])?\.\s*/, (_, l) => `PHỤ LỤC${l ?? ""}. `).toUpperCase();
          else title = text.replace(/^Chương (\d+)\.\s*/, "CHƯƠNG $1. ").toUpperCase();
          out.push(new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun(title)] }));
        } else {
          out.push(
            new Paragraph({
              heading:
                tok.depth === 2 ? HeadingLevel.HEADING_2 : tok.depth === 3 ? HeadingLevel.HEADING_3 : HeadingLevel.HEADING_4,
              children: [new TextRun(text)],
            }),
          );
        }
        break;
      }
      case "paragraph": {
        // Phương trình: "EQ: <công thức> | (2.1)" → công thức giữa dòng, số trong ngoặc đơn sát lề phải (hướng dẫn khoa 2.3).
        const eq = tok.raw.trim().match(/^EQ: (.+) \| \((\d+\.\d+)\)$/);
        if (eq) {
          out.push(
            new Paragraph({
              spacing: { before: 60, after: 60, ...LINE_15 },
              tabStops: [
                { type: TabStopType.CENTER, position: Math.round(TEXT_WIDTH / 2) },
                { type: TabStopType.RIGHT, position: TEXT_WIDTH },
              ],
              children: [new TextRun({ children: [new Tab()] }), new TextRun(decode(eq[1])), new TextRun({ children: [new Tab(), `(${eq[2]})`] })],
            }),
          );
          break;
        }
        out.push(bodyParagraph(inlineRuns(markTokens(tok.tokens))));
        lastPara = { idx: out.length - 1, raw: tok.raw };
        for (const f of extraFigures) {
          if (tok.raw.includes(f.after)) {
            refer([nextLabel("Hình")], "Hình", f.caption);
            out.push(screenshotGrid(f.images.map(([p, l]) => [join(docsDir, p), l])), figureCaption(f.caption));
            f.used = true;
          }
        }
        break;
      }
      case "list":
        out.push(...listParagraphs(tok));
        break;
      case "table": {
        const hasImages = tok.rows.some((r) => r.some((c) => c.tokens.some((t) => t.type === "image")));
        if (hasImages) {
          const items = tok.rows[0].map((c, i) => {
            const img = c.tokens.find((t) => t.type === "image");
            return [resolve(baoCao, img.href), cellText(tok.header[i])];
          });
          // Câu dẫn lấy theo chú thích "> Hình x.y. ..." ngay sau lưới ảnh (bỏ phần sau dấu chấm đầu tiên).
          const capTok = tokens.slice(tokens.indexOf(tok) + 1).find((t) => t.type !== "space");
          const capText = capTok?.type === "blockquote" ? (capTok.tokens.find((t) => t.type === "paragraph")?.text ?? "") : "";
          const capShort = capText.replace(/^Hình (?:\d+|[A-Z])\.\d+\.\s*/, "").split(/\.\s/)[0].replace(/`/g, "");
          refer([nextLabel("Hình")], "Hình", capShort || items.map(([, l]) => l).join(", "));
          // Một ảnh thì dùng đoạn văn thường (không phải bảng) để ảnh luôn đi liền với tên hình.
          pendingGrid = items.length === 1 ? singleImage(items[0][0]) : screenshotGrid(items);
          out.push(pendingGrid);
        } else {
          const caption = tables[tableIdx++];
          if (!caption) throw new Error(`thiếu tên bảng thứ ${tableIdx} của chương ${chapter}`);
          refer([nextLabel("Bảng")], "Bảng", caption);
          out.push(tableCaption(caption), dataTable(tok), new Paragraph({ style: "AfterTable", children: [] }));
        }
        break;
      }
      case "blockquote": {
        const inner = tok.tokens.filter((t) => t.type !== "space");
        const first = inner[0];
        const capMatch = first?.type === "paragraph" && first.text.match(/^Hình (?:\d+|[A-Z])\.\d+\.\s*(.*)$/s);
        if (pendingGrid && capMatch) {
          // Tên hình chỉ lấy câu đầu (danh mục hình gọn), phần giải thích để thành đoạn văn dưới hình.
          const [, name, note] = capMatch[1].replace(/`/g, "").match(/^(.*?)(?:\.\s+(?=\p{Lu})(.*))?$/su);
          out.push(figureCaption(name.replace(/\.\s*$/, "")));
          if (note) out.push(bodyParagraph(textRuns(markCanDien(note))));
          for (const t of inner.slice(1)) {
            if (t.type === "list") out.push(...listParagraphs(t));
            else out.push(bodyParagraph(inlineRuns(markTokens(t.tokens))));
          }
          pendingGrid = null;
        } else {
          // Ghi chú cho nhóm ([Nhóm bổ sung] / CHƯA CÓ ảnh): tô vàng cả đoạn.
          for (const t of inner) {
            let raw = markCanDien(t.text ?? "");
            raw = raw.replace(/^\[(Hình P\.\d+): ([^\]]+)\] — tệp: CHƯA CÓ.*$/s, `${MARK} $1: chụp $2.`);
            const runs = textRuns(raw.replace(/[*`]/g, ""), { highlight: "yellow" });
            out.push(bodyParagraph(runs));
          }
        }
        break;
      }
      case "code": {
        if (tok.lang === "mermaid") {
          mermaidIdx += 1;
          const imgs = diagramCaptions[`${chapter}-${mermaidIdx}`];
          if (!imgs) throw new Error(`thiếu ảnh cho sơ đồ ${chapter}-${mermaidIdx}`);
          refer(imgs.map((_, k) => nextLabel("Hình", k + 1)), "Hình", imgs.map(([, c]) => c).join("; "));
          for (const [file, cap, maxH] of imgs) out.push(diagramParagraph(file, maxH), figureCaption(cap));
        } else {
          const lines = tok.text.split("\n");
          lines.forEach((l, i) =>
            out.push(
              new Paragraph({
                style: "Code",
                spacing: { before: i === 0 ? 60 : 0, after: i === lines.length - 1 ? 120 : 0 },
                children: [new TextRun({ text: l || " " })],
              }),
            ),
          );
        }
        break;
      }
      case "space":
      case "hr":
        break;
      default:
        throw new Error(`token chưa hỗ trợ: ${tok.type}`);
    }
  }
  if (tables.length !== tableIdx) throw new Error(`chương ${chapter}: có ${tableIdx} bảng nhưng ${tables.length} tên bảng`);
  return out;
}

// ---------- Trang bìa và phần đầu ----------
const center = (text, opts = {}) =>
  new Paragraph({
    alignment: AlignmentType.CENTER,
    spacing: { before: opts.before ?? 0, after: opts.after ?? 0, line: 300 },
    children: Array.isArray(text) ? text : [new TextRun({ text, bold: opts.bold, size: opts.size ?? BODY, allCaps: opts.caps })],
  });

const frontHeading = (text) =>
  new Paragraph({ style: "FrontHeading", children: [new TextRun(text)] });
const frontHeadingToc = (text) =>
  new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun(text)] });

function dottedLines(n) {
  return Array.from(
    { length: n },
    () =>
      new Paragraph({
        tabStops: [{ type: TabStopType.RIGHT, position: TEXT_WIDTH, leader: "dot" }],
        spacing: { before: 0, after: 0, ...LINE_15 },
        children: [new TextRun({ children: [new Tab()] })],
      }),
  );
}

const abbreviations = [
  ["ABI", "Application Binary Interface — giao diện nhị phân ứng dụng (arm64-v8a, x86_64…)"],
  ["ADR", "Architecture Decision Record — bản ghi quyết định kiến trúc"],
  ["AI", "Artificial Intelligence — trí tuệ nhân tạo"],
  ["ANN", "Approximate Nearest Neighbor — tìm lân cận gần đúng"],
  ["AOT", "Ahead-Of-Time — biên dịch trước"],
  ["API", "Application Programming Interface — giao diện lập trình ứng dụng"],
  ["APK", "Android Package — tệp cài đặt ứng dụng Android"],
  ["CI/CD", "Continuous Integration / Continuous Delivery — tích hợp và triển khai liên tục"],
  ["CORS", "Cross-Origin Resource Sharing — chia sẻ tài nguyên khác nguồn"],
  ["CPU", "Central Processing Unit — bộ xử lý trung tâm"],
  ["CQRS", "Command Query Responsibility Segregation — tách lệnh ghi và truy vấn đọc"],
  ["CSDL", "Cơ sở dữ liệu"],
  ["CSP", "Content Security Policy — chính sách bảo mật nội dung"],
  ["DLL", "Dynamic-Link Library — thư viện liên kết động"],
  ["DOM", "Document Object Model — mô hình đối tượng tài liệu"],
  ["DTLS-SRTP", "Datagram Transport Layer Security – Secure Real-time Transport Protocol"],
  ["DTO", "Data Transfer Object — đối tượng truyền dữ liệu"],
  ["E2E", "End-to-End — kiểm thử đầu cuối"],
  ["EF Core", "Entity Framework Core — thư viện ánh xạ đối tượng – quan hệ của .NET"],
  ["ERD", "Entity–Relationship Diagram — sơ đồ thực thể – liên kết"],
  ["FCM", "Firebase Cloud Messaging — dịch vụ đẩy thông báo"],
  ["FLEURS", "Few-shot Learning Evaluation of Universal Representations of Speech — bộ dữ liệu giọng nói"],
  ["GPU", "Graphics Processing Unit — bộ xử lý đồ hoạ"],
  ["HMAC", "Hash-based Message Authentication Code — mã xác thực thông điệp dựa trên hàm băm"],
  ["HNSW", "Hierarchical Navigable Small World — chỉ mục tìm lân cận gần đúng"],
  ["HTTP/HTTPS", "Hypertext Transfer Protocol / HTTP Secure — giao thức truyền siêu văn bản"],
  ["ICE", "Interactive Connectivity Establishment — cơ chế tìm đường kết nối của WebRTC"],
  ["IDOR", "Insecure Direct Object Reference — truy cập trực tiếp tài nguyên không kiểm quyền"],
  ["IETF", "Internet Engineering Task Force — tổ chức chuẩn hoá Internet"],
  ["IP", "Internet Protocol — giao thức Internet"],
  ["IPN", "Instant Payment Notification — thông báo kết quả thanh toán tức thời"],
  ["JIT", "Just-In-Time — biên dịch tức thời"],
  ["JSON", "JavaScript Object Notation — định dạng dữ liệu văn bản"],
  ["JWT", "JSON Web Token"],
  ["LAN", "Local Area Network — mạng nội bộ"],
  ["LLM", "Large Language Model — mô hình ngôn ngữ lớn"],
  ["LTS", "Long-Term Support — phiên bản hỗ trợ dài hạn"],
  ["MSW", "Mock Service Worker — thư viện giả lập API khi kiểm thử web"],
  ["MVC", "Model–View–Controller"],
  ["NAT", "Network Address Translation — chuyển đổi địa chỉ mạng"],
  ["NDK", "Native Development Kit — bộ công cụ mã gốc Android"],
  ["OWASP", "Open Worldwide Application Security Project"],
  ["P2P", "Peer-to-Peer — kết nối ngang hàng"],
  ["PCM", "Pulse-Code Modulation — điều chế mã xung (âm thanh thô)"],
  ["PR", "Pull Request — yêu cầu hợp nhất mã"],
  ["QR", "Quick Response — mã vạch hai chiều"],
  ["RAG", "Retrieval-Augmented Generation — truy xuất tăng cường sinh"],
  ["RAM", "Random Access Memory — bộ nhớ trong"],
  ["REST", "Representational State Transfer"],
  ["RFC", "Request for Comments — loạt tài liệu chuẩn của IETF"],
  ["RPC", "Remote Procedure Call — gọi hàm từ xa"],
  ["SDK", "Software Development Kit — bộ công cụ phát triển"],
  ["SDP", "Session Description Protocol — giao thức mô tả phiên"],
  ["SFU", "Selective Forwarding Unit — máy chủ chuyển tiếp media"],
  ["SHA", "Secure Hash Algorithm — họ hàm băm an toàn"],
  ["SMTP", "Simple Mail Transfer Protocol — giao thức gửi thư"],
  ["SQL", "Structured Query Language — ngôn ngữ truy vấn có cấu trúc"],
  ["SSE", "Server-Sent Events — luồng sự kiện từ máy chủ"],
  ["SSRF", "Server-Side Request Forgery — giả mạo yêu cầu phía máy chủ"],
  ["STT", "Speech-to-Text — nhận dạng giọng nói thành văn bản"],
  ["STUN", "Session Traversal Utilities for NAT"],
  ["TCP", "Transmission Control Protocol"],
  ["TTFT", "Time To First Token — thời gian tới token đầu tiên"],
  ["TTS", "Text-to-Speech — chuyển văn bản thành giọng nói"],
  ["TURN", "Traversal Using Relays around NAT"],
  ["URI/URL", "Uniform Resource Identifier / Locator — định danh, đường dẫn tài nguyên"],
  ["UTC", "Coordinated Universal Time — giờ phối hợp quốc tế"],
  ["VAD", "Voice Activity Detection — phát hiện có giọng nói"],
  ["VRAM", "Video RAM — bộ nhớ của GPU"],
  ["VU", "Virtual User — người dùng ảo khi đo tải bằng k6"],
  ["WebRTC", "Web Real-Time Communication — truyền âm thanh, video thời gian thực"],
  ["WER", "Word Error Rate — tỉ lệ lỗi từ"],
  ["XP", "Experience Points — điểm kinh nghiệm"],
];
function abbreviationTable() {
  const widths = [cm(3), TEXT_WIDTH - cm(3)];
  const border = { style: BorderStyle.SINGLE, size: 4, color: "000000" };
  const borders = { top: border, bottom: border, left: border, right: border };
  const row = (a, b, header) =>
    new TableRow({
      tableHeader: header,
      children: [a, b].map(
        (t, i) =>
          new TableCell({
            width: { size: widths[i], type: WidthType.DXA },
            borders,
            shading: header ? { type: ShadingType.CLEAR, color: "auto", fill: "E7E6E6" } : undefined,
            margins: { top: 40, bottom: 40, left: 80, right: 80 },
            children: [
              new Paragraph({
                style: "TableText",
                alignment: header ? AlignmentType.CENTER : AlignmentType.LEFT,
                children: [new TextRun({ text: t, bold: header || i === 0 })],
              }),
            ],
          }),
      ),
    });
  return new Table({
    width: { size: TEXT_WIDTH, type: WidthType.DXA },
    columnWidths: widths,
    rows: [row("Viết tắt", "Ý nghĩa", true), ...[...abbreviations].sort(([a], [b]) => a.localeCompare(b, "vi", { sensitivity: "base" })).map(([a, b]) => row(a, b, false))],
  });
}

const rightLine = (text, o = {}) =>
  new Paragraph({
    alignment: AlignmentType.RIGHT,
    spacing: { before: o.before ?? 0, after: 0, ...LINE_15 },
    children: [new TextRun({ text, italics: o.italics, bold: o.bold })],
  });

/** Ba ô ký tên ngang hàng: chừa khoảng trống để ký, họ tên ở dưới. */
function signatureTable(names) {
  // Cột theo độ dài họ tên để tên dài không bị xuống dòng.
  const total = names.reduce((a, n) => a + n.length + 6, 0);
  const ws = names.map((n) => Math.floor((TEXT_WIDTH * (n.length + 6)) / total));
  return new Table({
    width: { size: ws.reduce((a, b) => a + b, 0), type: WidthType.DXA },
    columnWidths: ws,
    borders: noBorders,
    rows: [
      new TableRow({
        children: names.map(
          (n, i) =>
            new TableCell({
              width: { size: ws[i], type: WidthType.DXA },
              borders: noBorders,
              children: [
                new Paragraph({ spacing: { before: 1200, after: 0, ...LINE_15 }, alignment: AlignmentType.CENTER, children: [new TextRun({ text: n, bold: true })] }),
              ],
            }),
        ),
      }),
    ],
  });
}

const LOI_CAM_ON = [
  "Để hoàn thành đồ án chuyên ngành này, nhóm chúng tôi xin gửi lời cảm ơn chân thành tới Ban Giám hiệu Trường Đại học Công nghệ TP. Hồ Chí Minh (HUTECH) và quý thầy cô Khoa Công nghệ Thông tin đã truyền đạt kiến thức nền tảng và tạo điều kiện để nhóm được học tập, nghiên cứu trong suốt thời gian qua.",
  "Đặc biệt, nhóm xin bày tỏ lòng biết ơn sâu sắc tới ThS. Võ Phạm Thành Luân, người đã tận tình hướng dẫn, định hướng đề tài và góp ý cho nhóm trong từng giai đoạn. Những nhận xét của thầy đã giúp nhóm tập trung vào ứng dụng di động và trợ giảng AI chạy cục bộ, đồng thời rèn cho nhóm thói quen đo đạc, kiểm thử và trình bày trung thực kết quả.",
  "Nhóm cũng xin cảm ơn gia đình và bạn bè đã luôn động viên, dành thời gian dùng thử ứng dụng và góp ý về giao diện, cách dùng, giúp sản phẩm ngày càng hoàn thiện hơn.",
  "Do thời gian và kinh nghiệm còn hạn chế, đồ án khó tránh khỏi những thiếu sót. Nhóm rất mong nhận được ý kiến đóng góp của quý thầy cô để đề tài được hoàn thiện hơn.",
  "Nhóm xin chân thành cảm ơn!",
];

function frontMatter() {
  const pb = () => new Paragraph({ children: [new PageBreak()] });
  return [
    frontHeading("LỜI CAM ĐOAN"),
    bodyParagraph([
      new TextRun(
        "Chúng tôi xin cam đoan đồ án chuyên ngành “Xây dựng nền tảng kết nối gia sư trực tuyến tích hợp ứng dụng di động và trợ giảng AI chạy cục bộ” là kết quả thực hiện của nhóm dưới sự hướng dẫn của ThS. Võ Phạm Thành Luân. Các số liệu, kết quả trong đồ án là trung thực, các tài liệu tham khảo đều được trích dẫn rõ nguồn. Nếu có sai phạm, chúng tôi xin chịu hoàn toàn trách nhiệm.",
      ),
    ]),
    rightLine("TP. Hồ Chí Minh, ngày …… tháng …… năm 2026", { italics: true, before: 360 }),
    rightLine("Nhóm sinh viên thực hiện", { bold: true }),
    rightLine("(Ký và ghi rõ họ tên)", { italics: true }),
    signatureTable(["Bùi Tiến Đạt", "Võ Minh Huân", "Nguyễn Nhật Minh Khang"]),
    pb(),
    frontHeading("LỜI CẢM ƠN"),
    ...LOI_CAM_ON.map((t) => bodyParagraph([new TextRun(t)])),
    rightLine("TP. Hồ Chí Minh, ngày …… tháng …… năm 2026", { italics: true, before: 240 }),
    rightLine("Nhóm thực hiện", { bold: true }),
    pb(),
    frontHeading("NHẬN XÉT CỦA GIẢNG VIÊN HƯỚNG DẪN"),
    ...dottedLines(16),
    new Paragraph({
      alignment: AlignmentType.RIGHT,
      spacing: { before: 240, after: 0, ...LINE_15 },
      children: [new TextRun({ text: "TP. Hồ Chí Minh, ngày …… tháng …… năm ……", italics: true })],
    }),
    new Paragraph({
      alignment: AlignmentType.RIGHT,
      spacing: { before: 0, after: 0, ...LINE_15 },
      indent: { right: cm(1) },
      children: [new TextRun({ text: "Giảng viên hướng dẫn", bold: true })],
    }),
    new Paragraph({
      alignment: AlignmentType.RIGHT,
      spacing: { before: 0, after: 0, ...LINE_15 },
      indent: { right: cm(0.6) },
      children: [new TextRun({ text: "(Ký và ghi rõ họ tên)", italics: true })],
    }),
  ];
}

/** Mục lục và các danh mục: theo mẫu bố cục của khoa, đánh số trang Ả Rập từ 1 bắt đầu ở Mục lục, liền mạch tới hết. */
function listsMatter() {
  // Tiêu đề các danh mục tự sang trang mới (Heading 1), không chèn thêm ngắt trang để khỏi sinh trang trắng.
  return [
    frontHeading("MỤC LỤC"),
    // Word không nhận các style tiêu đề do thư viện docx sinh là "heading 1–3" dựng sẵn khi chỉ dùng \\o, nên chỉ rõ tên style (\\t).
    new TableOfContents("Mục lục", {
      hyperlink: true,
      stylesWithLevels: [new StyleLevel("Heading 1", 1), new StyleLevel("Heading 2", 2), new StyleLevel("Heading 3", 3)],
    }),
    frontHeadingToc("DANH MỤC CHỮ VIẾT TẮT"),
    abbreviationTable(),
    frontHeadingToc("DANH MỤC BẢNG"),
    new TableOfContents("Danh mục bảng", { hyperlink: true, stylesWithLevels: [new StyleLevel("CaptionBang", 1)] }),
    frontHeadingToc("DANH MỤC HÌNH"),
    new TableOfContents("Danh mục hình", { hyperlink: true, stylesWithLevels: [new StyleLevel("CaptionHinh", 1)] }),
  ];
}

// ---------- Tài liệu tham khảo và phụ lục ----------
function references() {
  const md = readFileSync(join(docsDir, "bao-cao/tai-lieu-tham-khao.md"), "utf8");
  const entries = md.split("\n").filter((l) => /^\[\d+\]/.test(l));
  const out = [new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun("TÀI LIỆU THAM KHẢO")] })];
  for (const e of entries) {
    const tokens = marked.lexer(e)[0].tokens;
    const runs = inlineRuns(tokens);
    // Nguồn trực tuyến chưa ghi ngày truy cập thì để chỗ tô vàng cho nhóm điền.
    if (e.includes("[Online]") && !e.includes("Accessed:"))
      runs.push(new TextRun(" Accessed: "), canDien("ngày truy cập"), new TextRun("."));
    out.push(new Paragraph({ style: "Reference", children: runs }));
  }
  return out;
}

// ---------- Ghép tài liệu ----------
const body = [];
for (const s of sources) {
  chapterLabel = String(s.chapter);
  counters.fig = 0;
  counters.tab = 0;
  body.push(...convert(s.md, { chapter: s.chapter, tables: tableCaptions[s.chapter] }));
}
body.push(...references());
// Phụ lục A: hướng dẫn cài đặt; Phụ lục B: chi tiết đã chuyển khỏi phần chính (Chương 3–4) để phần chính 40–50 trang.
for (const [label, file] of [
  ["A", join(docsDir, "bao-cao/phu-luc-cai-dat.md")],
  ["B", join(baoCao, "phu-luc-b-chi-tiet.md")],
]) {
  chapterLabel = label;
  counters.fig = 0;
  counters.tab = 0;
  body.push(...convert(readFileSync(file, "utf8"), { chapter: label, tables: tableCaptions[label], appendix: true }));
}
for (const f of extraFigures) if (!f.used) throw new Error(`không tìm thấy chỗ chèn hình: ${f.after}`);

const fontFiles = ["times.ttf", "timesbd.ttf", "timesi.ttf", "timesbi.ttf", "cour.ttf", "courbd.ttf", "couri.ttf"]
  .map((f) => join("C:/Windows/Fonts", f))
  .filter((p) => existsSync(p))
  .map((p) => ({ data: readFileSync(p) }));

const pageFooter = () =>
  new Footer({
    children: [
      new Paragraph({
        alignment: AlignmentType.CENTER,
        children: [new TextRun({ children: [PageNumber.CURRENT], size: 24 })],
      }),
    ],
  });

const pageProps = (extra = {}) => ({
  page: {
    size: { width: cm(21), height: cm(29.7) },
    margin: { top: cm(2), bottom: cm(2.5), left: cm(3), right: cm(2), header: cm(1.2), footer: cm(1.2) },
    ...extra,
  },
});

const doc = new Document({
  creator: "Nhóm thực hiện đồ án",
  title: "Nền tảng kết nối gia sư trực tuyến tích hợp ứng dụng di động và trợ giảng AI chạy cục bộ",
  description: "Báo cáo đồ án chuyên ngành",
  features: { updateFields: true },
  pageNumbers: estimatePageNumbersWith({ fonts: fontFiles, guess: true }),
  styles: {
    default: {
      document: { run: { font: FONT, size: BODY }, paragraph: { spacing: { ...LINE_15 } } },
      // Hướng dẫn khoa: chương 16 đậm, mục 14 đậm, tiểu mục 14 nghiêng, tiểu mục con 13 gạch chân.
      heading1: {
        run: { font: FONT, size: 32, bold: true, color: "000000" },
        paragraph: { alignment: AlignmentType.CENTER, spacing: { before: 0, after: 360, ...LINE_15 }, keepNext: true, pageBreakBefore: true },
      },
      heading2: {
        run: { font: FONT, size: 28, bold: true, color: "000000" },
        paragraph: { spacing: { before: 240, after: 120, ...LINE_15 }, keepNext: true, keepLines: true },
      },
      heading3: {
        run: { font: FONT, size: 28, bold: false, italics: true, color: "000000" },
        paragraph: { spacing: { before: 180, after: 60, ...LINE_15 }, keepNext: true, keepLines: true },
      },
      heading4: {
        run: { font: FONT, size: BODY, bold: false, italics: false, underline: { type: "single" }, color: "000000" },
        paragraph: { spacing: { before: 120, after: 60, ...LINE_15 }, keepNext: true, keepLines: true },
      },
    },
    paragraphStyles: [
      {
        id: "Body",
        name: "Body",
        basedOn: "Normal",
        quickFormat: true,
        run: { font: FONT, size: BODY },
        paragraph: { alignment: AlignmentType.JUSTIFIED, spacing: { before: 0, after: 120, ...LINE_15 }, indent: { firstLine: cm(1) } },
      },
      {
        id: "ListBody",
        name: "List Body",
        basedOn: "Normal",
        run: { font: FONT, size: BODY },
        paragraph: { alignment: AlignmentType.JUSTIFIED, spacing: { before: 0, after: 60, ...LINE_15 } },
      },
      {
        id: "TableText",
        name: "Table Text",
        basedOn: "Normal",
        run: { font: FONT, size: 24 },
        paragraph: { spacing: { before: 0, after: 0, line: 276, lineRule: LineRuleType.AUTO } },
      },
      {
        id: "AfterTable",
        name: "After Table",
        basedOn: "Normal",
        run: { size: 12 },
        paragraph: { spacing: { before: 0, after: 120, line: 240 } },
      },
      {
        id: "CaptionHinh",
        name: "CaptionHinh",
        basedOn: "Normal",
        run: { font: FONT, size: BODY, italics: true },
        paragraph: { alignment: AlignmentType.CENTER, spacing: { before: 60, after: 240, line: 276 } },
      },
      {
        id: "CaptionBang",
        name: "CaptionBang",
        basedOn: "Normal",
        run: { font: FONT, size: BODY, italics: true },
        paragraph: { alignment: AlignmentType.CENTER, keepNext: true, spacing: { before: 120, after: 60, line: 276 } },
      },
      {
        id: "FrontHeading",
        name: "Front Heading",
        basedOn: "Normal",
        run: { font: FONT, size: 32, bold: true },
        paragraph: { alignment: AlignmentType.CENTER, spacing: { before: 0, after: 360, ...LINE_15 } },
      },
      {
        id: "Code",
        name: "Code",
        basedOn: "Normal",
        run: { font: MONO, size: 18 },
        paragraph: {
          spacing: { line: 240 },
          indent: { left: cm(0.5) },
          shading: { type: ShadingType.CLEAR, color: "auto", fill: "F2F2F2" },
          keepLines: true,
        },
      },
      {
        id: "Reference",
        name: "Reference",
        basedOn: "Normal",
        run: { font: FONT, size: BODY },
        paragraph: { alignment: AlignmentType.LEFT, spacing: { before: 0, after: 120, ...LINE_15 }, indent: { left: cm(1), hanging: cm(1) } },
      },
    ],
  },
  numbering: {
    config: [
      {
        reference: "cham",
        levels: ["•", "–", "+"].map((ch, level) => ({
          level,
          format: LevelFormat.BULLET,
          text: ch,
          alignment: AlignmentType.LEFT,
          style: { paragraph: { indent: { left: cm(1) + level * cm(0.75), hanging: cm(0.5) } } },
        })),
      },
      {
        reference: "so",
        levels: [
          { level: 0, format: LevelFormat.DECIMAL, text: "%1." },
          { level: 1, format: LevelFormat.LOWER_LETTER, text: "%2)" },
          { level: 2, format: LevelFormat.LOWER_ROMAN, text: "%3." },
        ].map((l) => ({
          ...l,
          alignment: AlignmentType.LEFT,
          style: { paragraph: { indent: { left: cm(1) + l.level * cm(0.75), hanging: cm(0.6) } } },
        })),
      },
    ],
  },
  sections: [
    // Bìa và phụ bìa: chỉ để dấu; ghep-bia.mjs thay bằng nguyên văn mẫu C:/DoAn/bieu-mau/Trang-bia-DACN.docx
    // (cả thuộc tính trang và viền của mẫu).
    { properties: { ...pageProps() }, children: [new Paragraph({ children: [new TextRun("§BIA_MAU_1§")] })] },
    { properties: { ...pageProps() }, children: [new Paragraph({ children: [new TextRun("§BIA_MAU_2§")] })] },
    // Lời cam đoan, lời cảm ơn, nhận xét: không đánh số trang (hướng dẫn khoa không dùng số La Mã).
    { properties: { ...pageProps() }, footers: { default: new Footer({ children: [new Paragraph("")] }) }, children: frontMatter() },
    {
      properties: { ...pageProps({ pageNumbers: { start: 1, formatType: NumberFormat.DECIMAL } }) },
      footers: { default: pageFooter() },
      children: listsMatter(),
    },
    {
      properties: { ...pageProps({ pageNumbers: { formatType: NumberFormat.DECIMAL } }) },
      footers: { default: pageFooter() },
      children: body,
    },
  ],
});

const buf = await Packer.toBuffer(doc);
writeFileSync(outPath, buf);
console.log(`đã ghi ${outPath} (${(buf.length / 1024 / 1024).toFixed(1)} MB), ${figureList.length} hình, ${tableList.length} bảng`);
