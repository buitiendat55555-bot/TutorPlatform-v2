// Vẽ các sơ đồ Mermaid trong các chương thành ảnh PNG (../hinh/so-do-<chương>-<thứ tự>.png)
// bằng Chromium của Playwright (dùng bản đã cài trong web/node_modules), không cần mạng.
// Sơ đồ nào quá rộng để in trên A4 có bản dàn lại ở so-do/<chương>-<thứ tự>[a|b|...].mmd (cùng
// nội dung, chỉ đổi bố cục hoặc tách nhỏ), hoặc bản vẽ SVG tay so-do/<...>.svg.mjs; có bản đó thì
// vẽ bản đó thay cho khối trong chương.
// Chạy: npm run so-do
import { readFileSync, writeFileSync, mkdirSync, readdirSync } from "node:fs";
import { createRequire } from "node:module";
import { dirname, join } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const baoCao = join(here, "..");
const outDir = join(baoCao, "hinh");
mkdirSync(outDir, { recursive: true });

const require = createRequire(join(here, "../../../web/package.json"));
const { chromium } = require("playwright");
const mermaidJs = readFileSync(join(here, "node_modules/mermaid/dist/mermaid.min.js"), "utf8");

const overrideFiles = readdirSync(join(here, "so-do"));
const overridePattern = /^(\d+-\d+)([a-z]?)\.(mmd|svg\.mjs)$/;
const chapters = readdirSync(baoCao).filter((f) => /^chuong-\d.*\.md$/.test(f)).sort();
const jobs = [];
for (const f of chapters) {
  const chapter = f.match(/^chuong-(\d)/)[1];
  const md = readFileSync(join(baoCao, f), "utf8");
  const blocks = [...md.matchAll(/```mermaid\r?\n([\s\S]*?)```/g)].map((m) => m[1]);
  blocks.forEach((code, i) => {
    const key = `${chapter}-${i + 1}`;
    const overrides = overrideFiles.filter((o) => o.match(overridePattern)?.[1] === key).sort();
    // Bản in bỏ số thứ tự tự động: vòng tròn số đè lên chữ khi sơ đồ thu nhỏ vừa khổ giấy.
    if (overrides.length === 0) jobs.push({ code: code.replace(/^\s*autonumber\s*$/m, ""), file: `so-do-${key}.png` });
    for (const o of overrides) {
      const [, k, suffix, ext] = o.match(overridePattern);
      const file = `so-do-${k}${suffix}.png`;
      const path = join(here, "so-do", o);
      if (ext === "svg.mjs") jobs.push({ svgModule: path, file });
      else jobs.push({ code: readFileSync(path, "utf8"), file });
    }
  });
}

const browser = await chromium.launch();
const page = await browser.newPage({ deviceScaleFactor: 3, viewport: { width: 1400, height: 1000 } });
await page.setContent(`<!doctype html><html><head><meta charset="utf-8"><style>
  body { margin: 0; background: #fff; font-family: "Times New Roman", serif; }
  #out { display: inline-block; padding: 12px; background: #fff; }
</style></head><body><div id="out"></div></body></html>`);
await page.addScriptTag({ content: mermaidJs });
await page.evaluate(() => {
  window.mermaid.initialize({
    startOnLoad: false,
    theme: "neutral",
    themeVariables: { fontFamily: '"Times New Roman", serif', fontSize: "15px" },
    flowchart: { htmlLabels: true, useMaxWidth: false },
    sequence: {
      useMaxWidth: false,
      mirrorActors: false,
      wrap: true,
      width: 120,
      actorMargin: 36,
      messageMargin: 28,
      boxMargin: 6,
      noteMargin: 6,
      messageFontSize: 18,
      actorFontSize: 18,
      noteFontSize: 17,
    },
    er: { useMaxWidth: false },
  });
});

for (const { code, svgModule, file } of jobs) {
  if (svgModule) {
    const svg = (await import(pathToFileURL(svgModule).href)).default;
    await page.evaluate((s) => {
      document.getElementById("out").innerHTML = s;
    }, svg);
  } else {
    await page.evaluate(async (src) => {
      const { svg } = await window.mermaid.render("d" + Math.random().toString(36).slice(2), src);
      document.getElementById("out").innerHTML = svg;
    }, code);
  }
  const el = await page.$("#out");
  writeFileSync(join(outDir, file), await el.screenshot({ type: "png" }));
  const box = await el.boundingBox();
  // Cỡ chữ 15 px (pt) khi ảnh được thu cho vừa khổ ngang 16 cm (605 px ở 96 dpi).
  const pt = (15 * Math.min(1, 605 / box.width) * 0.75).toFixed(1);
  console.log("đã vẽ", file, `${Math.round(box.width)}x${Math.round(box.height)}`, "chữ in ≈", pt, "pt");
}
await browser.close();
