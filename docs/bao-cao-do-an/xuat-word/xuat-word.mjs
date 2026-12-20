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
  ["Sơ đồ dưới chỉ giữ các thực thể", "Các sơ đồ dưới, chia bốn phần cho dễ đọc khi in, chỉ giữ các thực thể"],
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
    "Bốn lỗi do kịch bản demo trên máy ảo tìm ra",
    "Dung lượng APK theo cách build",
    "Kết quả đánh giá chất lượng trợ giảng AI",
    "Độ trễ token đầu tiên trước và sau tối ưu",
    "Các job CI trên GitHub Actions",
    "Kết quả chạy test trên máy dev thay cho CI (lần chạy cuối)",
  ],
  5: [],
  P: ["Công cụ cần có để chạy hệ thống"],
};
// Sơ đồ (khối mermaid thứ i của chương) → ảnh trong ../hinh và tên hình.
const diagramCaptions = {
  "3-1": [["so-do-3-1.png", "Sơ đồ use case tổng quát của hệ thống"]],
  "3-2": [
    ["so-do-3-2a.png", "Sơ đồ thực thể – liên kết (rút gọn): đặt lịch và thanh toán"],
    ["so-do-3-2b.png", "Sơ đồ thực thể – liên kết (rút gọn): sổ cái của ví escrow"],
    ["so-do-3-2c.png", "Sơ đồ thực thể – liên kết (rút gọn): lớp nhóm và lời giảng"],
    ["so-do-3-2d.png", "Sơ đồ thực thể – liên kết (rút gọn): trợ giảng AI và tự học"],
  ],
  "3-3": [["so-do-3-3.png", "Kiến trúc tổng thể của hệ thống"]],
  "3-4": [["so-do-3-4.png", "Sơ đồ tuần tự: lớp học (lời giảng, “Em chưa hiểu”, giải lao, kiểm tra nhanh)"]],
  "3-5": [["so-do-3-5.png", "Sơ đồ tuần tự: hỏi trợ giảng có RAG và gợi ý bài tập có máy kiểm"]],
  "3-6": [["so-do-3-6.png", "Sơ đồ tuần tự: thanh toán VNPay, IPN và ví escrow"]],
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
        runs.push(...inlineRuns(t.tokens, style));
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
function diagramParagraph(file) {
  const img = readImage(join(baoCao, "hinh", file));
  const maxW = 605; // 16 cm ở 96 dpi
  const maxH = 870; // 23 cm, chừa chỗ cho tên hình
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
  const widths = weights.map((w) => Math.floor((w / sum) * TEXT_WIDTH));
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
  for (const tok of tokens) {
    switch (tok.type) {
      case "heading": {
        const text = decode(tok.text).replace(/[*`]/g, "");
        if (tok.depth === 1) {
          let title;
          if (appendix) title = text.replace(/^Phụ lục\.\s*/, "PHỤ LỤC: ").toUpperCase();
          else title = text.replace(/^Chương (\d+)\.\s*/, "CHƯƠNG $1. ").toUpperCase();
          out.push(new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun(title)] }));
        } else {
          out.push(
            new Paragraph({
              heading: tok.depth === 2 ? HeadingLevel.HEADING_2 : HeadingLevel.HEADING_3,
              children: [new TextRun(text)],
            }),
          );
        }
        break;
      }
      case "paragraph": {
        out.push(bodyParagraph(inlineRuns(markTokens(tok.tokens))));
        for (const f of extraFigures) {
          if (tok.raw.includes(f.after)) {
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
          pendingGrid = screenshotGrid(items);
          out.push(pendingGrid);
        } else {
          const caption = tables[tableIdx++];
          if (!caption) throw new Error(`thiếu tên bảng thứ ${tableIdx} của chương ${chapter}`);
          out.push(tableCaption(caption), dataTable(tok), new Paragraph({ style: "AfterTable", children: [] }));
        }
        break;
      }
      case "blockquote": {
        const inner = tok.tokens.filter((t) => t.type !== "space");
        const first = inner[0];
        const capMatch = first?.type === "paragraph" && first.text.match(/^Hình (?:\d+|P)\.\d+\.\s*(.*)$/s);
        if (pendingGrid && capMatch) {
          out.push(figureCaption(capMatch[1]));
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
          for (const [file, cap] of imgs) out.push(diagramParagraph(file), figureCaption(cap));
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

function coverPage() {
  const info = (label, note) =>
    new Paragraph({
      spacing: { before: 60, after: 60, line: 300 },
      indent: { left: cm(1.5) },
      tabStops: [{ type: TabStopType.LEFT, position: cm(7) }],
      children: [new TextRun({ text: `${label}:`, bold: true }), new TextRun({ children: [new Tab()] }), canDien(note)],
    });
  return [
    center("BỘ GIÁO DỤC VÀ ĐÀO TẠO", { size: 28 }),
    center("TRƯỜNG ĐẠI HỌC CÔNG NGHỆ TP. HỒ CHÍ MINH", { bold: true, size: 28 }),
    center([canDien("tên khoa, ví dụ KHOA CÔNG NGHỆ THÔNG TIN")], { before: 60 }),
    center("———————————", { before: 60 }),
    center([canDien("logo HUTECH")], { before: 600, after: 600 }),
    center("ĐỒ ÁN CHUYÊN NGÀNH", { bold: true, size: 36, after: 360 }),
    center("NỀN TẢNG KẾT NỐI GIA SƯ TRỰC TUYẾN TÍCH HỢP ỨNG DỤNG DI ĐỘNG VÀ TRỢ GIẢNG AI CHẠY CỤC BỘ", {
      bold: true,
      size: 32,
      after: 120,
    }),
    center("(Ứng dụng “Gia Sư Việt”)", { size: 28, after: 900 }),
    info("Ngành", "Công nghệ thông tin"),
    info("Chuyên ngành", "tên chuyên ngành"),
    info("Giảng viên hướng dẫn", "học hàm, học vị, họ tên"),
    info("Sinh viên thực hiện", "họ tên — MSSV — lớp (mỗi người một dòng)"),
    center([new TextRun("TP. Hồ Chí Minh, "), canDien("tháng/năm")], { before: 1400 }),
  ];
}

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
  ["ABI", "Application Binary Interface — kiến trúc tập lệnh mà APK nhắm tới (arm64-v8a, x86_64…)"],
  ["ADR", "Architecture Decision Record — bản ghi quyết định kiến trúc"],
  ["AI", "Artificial Intelligence — trí tuệ nhân tạo"],
  ["API", "Application Programming Interface — giao diện lập trình ứng dụng"],
  ["APK", "Android Package — tệp cài đặt ứng dụng Android"],
  ["CI/CD", "Continuous Integration / Continuous Delivery — tích hợp và triển khai liên tục"],
  ["CQRS", "Command Query Responsibility Segregation — tách lệnh ghi và truy vấn đọc"],
  ["CSDL", "Cơ sở dữ liệu"],
  ["DTO", "Data Transfer Object — đối tượng truyền dữ liệu"],
  ["E2E", "End-to-End — kiểm thử đầu cuối"],
  ["ERD", "Entity–Relationship Diagram — sơ đồ thực thể – liên kết"],
  ["GPU", "Graphics Processing Unit — bộ xử lý đồ hoạ"],
  ["HNSW", "Hierarchical Navigable Small World — chỉ mục tìm lân cận gần đúng"],
  ["ICE", "Interactive Connectivity Establishment — cơ chế tìm đường kết nối của WebRTC"],
  ["IDOR", "Insecure Direct Object Reference — truy cập trực tiếp tài nguyên không kiểm quyền"],
  ["IPN", "Instant Payment Notification — thông báo kết quả thanh toán từ cổng"],
  ["JWT", "JSON Web Token"],
  ["LLM", "Large Language Model — mô hình ngôn ngữ lớn"],
  ["OWASP", "Open Worldwide Application Security Project"],
  ["PII", "Personally Identifiable Information — thông tin định danh cá nhân"],
  ["RAG", "Retrieval-Augmented Generation — sinh văn bản có truy xuất tài liệu"],
  ["SFU", "Selective Forwarding Unit — máy chủ chuyển tiếp media"],
  ["SSE", "Server-Sent Events — luồng sự kiện từ máy chủ"],
  ["STT", "Speech-to-Text — nhận dạng giọng nói thành văn bản"],
  ["STUN/TURN", "Giao thức hỗ trợ kết nối WebRTC qua NAT / chuyển tiếp media"],
  ["TTFT", "Time To First Token — thời gian tới token đầu tiên"],
  ["TTS", "Text-to-Speech — đọc văn bản thành giọng nói"],
  ["VRAM", "Video RAM — bộ nhớ của GPU"],
  ["VU", "Virtual User — người dùng ảo khi đo tải bằng k6"],
  ["WebRTC", "Web Real-Time Communication — truyền âm thanh, video thời gian thực"],
  ["XP", "Experience Points — điểm kinh nghiệm (gamification)"],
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
    rows: [row("Viết tắt", "Ý nghĩa", true), ...abbreviations.map(([a, b]) => row(a, b, false))],
  });
}

function frontMatter() {
  const pb = () => new Paragraph({ children: [new PageBreak()] });
  return [
    frontHeading("LỜI CAM ĐOAN"),
    bodyParagraph([canDien("lời cam đoan theo mẫu của khoa, nếu khoa yêu cầu; ký và ghi rõ họ tên")]),
    pb(),
    frontHeading("LỜI CẢM ƠN"),
    bodyParagraph([canDien("lời cảm ơn của nhóm gửi giảng viên hướng dẫn, khoa và những người đã hỗ trợ")]),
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
    pb(),
    frontHeading("MỤC LỤC"),
    new TableOfContents("Mục lục", { hyperlink: true, headingStyleRange: "1-3" }),
    pb(),
    frontHeadingToc("DANH MỤC TỪ VIẾT TẮT"),
    abbreviationTable(),
    pb(),
    frontHeadingToc("DANH MỤC HÌNH"),
    new TableOfContents("Danh mục hình", { hyperlink: true, stylesWithLevels: [new StyleLevel("CaptionHinh", 1)] }),
    pb(),
    frontHeadingToc("DANH MỤC BẢNG"),
    new TableOfContents("Danh mục bảng", { hyperlink: true, stylesWithLevels: [new StyleLevel("CaptionBang", 1)] }),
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
chapterLabel = "P";
counters.fig = 0;
counters.tab = 0;
const appendixMd = readFileSync(join(docsDir, "bao-cao/phu-luc-cai-dat.md"), "utf8");
body.push(...convert(appendixMd, { chapter: "P", tables: tableCaptions.P, appendix: true }));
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
    margin: { top: cm(2), bottom: cm(2), left: cm(3), right: cm(2), header: cm(1.2), footer: cm(1.2) },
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
      heading1: {
        run: { font: FONT, size: 28, bold: true, color: "000000" },
        paragraph: { alignment: AlignmentType.CENTER, spacing: { before: 0, after: 360, ...LINE_15 }, keepNext: true, pageBreakBefore: true },
      },
      heading2: {
        run: { font: FONT, size: BODY, bold: true, color: "000000" },
        paragraph: { spacing: { before: 240, after: 120, ...LINE_15 }, keepNext: true, keepLines: true },
      },
      heading3: {
        run: { font: FONT, size: BODY, bold: true, italics: true, color: "000000" },
        paragraph: { spacing: { before: 180, after: 60, ...LINE_15 }, keepNext: true, keepLines: true },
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
        run: { font: FONT, size: 24, italics: true },
        paragraph: { alignment: AlignmentType.CENTER, spacing: { before: 60, after: 240, line: 276 } },
      },
      {
        id: "CaptionBang",
        name: "CaptionBang",
        basedOn: "Normal",
        run: { font: FONT, size: 24, italics: true },
        paragraph: { alignment: AlignmentType.CENTER, keepNext: true, spacing: { before: 120, after: 60, line: 276 } },
      },
      {
        id: "FrontHeading",
        name: "Front Heading",
        basedOn: "Normal",
        run: { font: FONT, size: 28, bold: true },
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
    {
      properties: {
        ...pageProps({
          borders: {
            pageBorderTop: { style: BorderStyle.DOUBLE, size: 12, color: "000000", space: 24 },
            pageBorderBottom: { style: BorderStyle.DOUBLE, size: 12, color: "000000", space: 24 },
            pageBorderLeft: { style: BorderStyle.DOUBLE, size: 12, color: "000000", space: 24 },
            pageBorderRight: { style: BorderStyle.DOUBLE, size: 12, color: "000000", space: 24 },
          },
        }),
      },
      children: coverPage(),
    },
    {
      properties: { ...pageProps({ pageNumbers: { start: 1, formatType: NumberFormat.LOWER_ROMAN } }) },
      footers: { default: pageFooter() },
      children: frontMatter(),
    },
    {
      properties: { ...pageProps({ pageNumbers: { start: 1, formatType: NumberFormat.DECIMAL } }) },
      footers: { default: pageFooter() },
      children: body,
    },
  ],
});

const buf = await Packer.toBuffer(doc);
writeFileSync(outPath, buf);
console.log(`đã ghi ${outPath} (${(buf.length / 1024 / 1024).toFixed(1)} MB), ${figureList.length} hình, ${tableList.length} bảng`);
