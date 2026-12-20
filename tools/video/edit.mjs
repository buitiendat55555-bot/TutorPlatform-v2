// Đợt 19 — dựng video giới thiệu từ bản quay (out/rec), dòng thời gian (out/timeline) và lời đọc (out/tts).
//
//   node tools/video/edit.mjs                 dựng mọi cảnh rồi ghép
//   node tools/video/edit.mjs 03-phong-hoc-1-1 chỉ dựng lại một cảnh (rồi ghép)
//
// Mỗi cảnh dựng trên trục giờ máy (giờ lúc quay), rồi mới cắt bớt khoảng lặng dài (AI đang chạy, đồng hồ
// giải lao...) — chỗ cắt có nhãn ghi thời gian thật. Hai bản: có lời đọc + phụ đề, và bản không lời đọc
// (giữ tiếng mẫu trong app, bỏ phụ đề) để nhóm tự đọc theo tệp .srt.
//
// Chữ trên hình (nền Vở ô li, tiêu đề, thẻ, phụ đề, nhãn) vẽ bằng HTML + Playwright để dùng đúng font
// Be Vietnam Pro / Patrick Hand của app, không phụ thuộc fontconfig của ffmpeg trên Windows.

import { execFileSync } from 'node:child_process'
import { createRequire } from 'node:module'
import { existsSync, mkdirSync, readFileSync, writeFileSync, statSync, copyFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { scenes, TEAM, TESTS } from './scenes.mjs'
import { cleanRec } from './clean-rec.mjs'

const here = dirname(fileURLToPath(import.meta.url))
const root = join(here, '..', '..')
const out = join(here, 'out')
const edit = join(out, 'edit')
const img = join(edit, 'img')
mkdirSync(img, { recursive: true })
const FINAL_DIR = process.env.VIDEO_OUT ?? 'C:\\DoAn\\video-gioi-thieu'
const ffmpeg = process.env.FFMPEG ?? 'ffmpeg'
const W = 1920
const H = 1080
const FPS = 30

const durations = JSON.parse(readFileSync(join(out, 'tts', 'durations.json'), 'utf8'))
const files = JSON.parse(readFileSync(join(out, 'tts', 'files.json'), 'utf8'))

// ───────────────────────────── Bố cục ─────────────────────────────

/** Cắt thanh trạng thái (đồng hồ máy ảo đứng hình khi máy quá tải). */
// Thanh trạng thái tính theo điểm ảnh của màn thật (SRC); tệp quay nhỏ hơn thì cắt theo tỉ lệ.
const CROP_TOP = { A: 128, B: 64, G: 0, P: 0 }
const SRC = { A: [1080, 2400], B: [1080, 2400], G: [780, 1688], P: [1920, 1080] }
const PHONE_H = 800
const TOP = 150

function srcSize(dev) {
  const [w, h] = SRC[dev]
  return [w, h - CROP_TOP[dev]]
}
function fitH(dev, h) {
  const [w, sh] = srcSize(dev)
  const ww = Math.round((w * h) / sh / 2) * 2
  return { w: ww, h }
}

function slots(layout) {
  if (layout === 'one') {
    const a = fitH('A', PHONE_H)
    return { A: { ...a, x: Math.round((W - a.w) / 2), y: TOP } }
  }
  if (layout === 'two') {
    const b = fitH('B', PHONE_H)
    const a = fitH('A', PHONE_H)
    const gap = 110
    const x0 = Math.round((W - b.w - a.w - gap) / 2)
    return { B: { ...b, x: x0, y: TOP }, A: { ...a, x: x0 + b.w + gap, y: TOP } }
  }
  if (layout === 'web') {
    const b = fitH('B', PHONE_H)
    const g = fitH('G', PHONE_H)
    const pw = 880
    const ph = Math.round((pw * 9) / 16 / 2) * 2
    const gap = 50
    const x0 = Math.round((W - b.w - g.w - pw - 2 * gap) / 2)
    return {
      B: { ...b, x: x0, y: TOP },
      G: { ...g, x: x0 + b.w + gap, y: TOP },
      P: { w: pw, h: ph, x: x0 + b.w + g.w + 2 * gap, y: TOP + Math.round((PHONE_H - ph) / 2) - 40 },
    }
  }
  return {}
}

const LABELS = {
  '03-phong-hoc-1-1': { B: 'Gia sư · thầy Bùi Quang Huy', A: 'Học viên · Nguyễn Minh Anh' },
  '04-loi-giang-whisper': { B: 'Gia sư · thầy Bùi Quang Huy', A: 'Học viên · Nguyễn Minh Anh' },
  '06-lop-nhom': { B: 'Gia sư · cô Nguyễn Thị Lan', A: 'Học viên · Trần Gia Bảo' },
  '07-khach-qr': { B: 'Gia sư · cô Nguyễn Thị Lan', G: 'Khách · điện thoại (trang web)', P: 'Màn trình chiếu (máy chiếu)' },
}
const labelFor = (id, dev) => LABELS[id]?.[dev] ?? (dev === 'A' ? 'Học viên · Nguyễn Minh Anh' : '')

// ───────────────────────────── Vẽ hình bằng HTML ─────────────────────────────

const fontDir = pathToFileURL(join(root, 'mobile', 'assets', 'fonts')).href
const logoSvg = readFileSync(join(root, 'docs', 'brand', 'logo.svg'), 'utf8')
const CSS = `
@font-face { font-family: BVP; src: url('${fontDir}/be_vietnam_pro/BeVietnamPro-Regular.ttf'); font-weight: 400 }
@font-face { font-family: BVP; src: url('${fontDir}/be_vietnam_pro/BeVietnamPro-Medium.ttf'); font-weight: 500 }
@font-face { font-family: BVP; src: url('${fontDir}/be_vietnam_pro/BeVietnamPro-SemiBold.ttf'); font-weight: 600 }
@font-face { font-family: BVP; src: url('${fontDir}/be_vietnam_pro/BeVietnamPro-Bold.ttf'); font-weight: 700 }
@font-face { font-family: BVP; src: url('${fontDir}/be_vietnam_pro/BeVietnamPro-ExtraBold.ttf'); font-weight: 800 }
@font-face { font-family: Hand; src: url('${fontDir}/patrick_hand/PatrickHand-Regular.ttf') }
* { box-sizing: border-box; margin: 0; padding: 0 }
html, body { width: ${W}px; height: ${H}px; font-family: BVP, sans-serif; color: #14201B }
body.transparent { background: transparent }
.paper {
  position: absolute; inset: 0; background-color: #F4F6F3;
  background-image:
    linear-gradient(to right, #E2E0F0 1.5px, transparent 1.5px),
    linear-gradient(to bottom, #E2E0F0 1.5px, transparent 1.5px);
  background-size: 40px 40px;
}
.margin { position: absolute; top: 0; bottom: 0; left: 132px; width: 3px; background: #F0B9B0 }
.brand { position: absolute; left: 40px; top: 30px; display: flex; align-items: center; gap: 14px; font-weight: 800; font-size: 30px; color: #0B6B55 }
.brand svg { width: 58px; height: 58px }
.title { position: absolute; left: 330px; right: 200px; top: 36px; text-align: center; font-weight: 800; font-size: 42px; white-space: nowrap; letter-spacing: -0.5px }
.title span { background: linear-gradient(transparent 62%, #FFE28A 62%); padding: 0 10px }
.step { position: absolute; right: 48px; top: 40px; font-family: Hand; font-size: 34px; color: #5B3FC4 }
.phone { position: absolute; border-radius: 34px; background: #14201B; box-shadow: 0 18px 40px rgba(20,32,27,.25) }
.screen { position: absolute; border-radius: 22px; background: #fff; overflow: hidden }
.label { position: absolute; text-align: center; font-weight: 700; font-size: 24px; color: #0B6B55 }
.label b { display: inline-block; background: #DDF0E8; border: 2px solid #0B6B55; border-radius: 999px; padding: 6px 18px }
.proj { position: absolute; border-radius: 14px; background: #14201B; box-shadow: 0 18px 40px rgba(20,32,27,.25) }
.card { position: absolute; inset: 0; display: flex; flex-direction: column; align-items: center; justify-content: center; text-align: center; padding: 0 220px }
.card h1 { font-weight: 800; font-size: 96px; color: #0B6B55; letter-spacing: -1px }
.card h2 { font-weight: 700; font-size: 44px; margin-top: 20px }
.card p { font-size: 34px; color: #566660; margin-top: 18px; line-height: 1.35 }
.card .hand { font-family: Hand; color: #5B3FC4; font-size: 46px; margin-top: 26px }
.card .logo svg { width: 220px; height: 220px; filter: drop-shadow(0 12px 24px rgba(11,107,85,.25)) }
.names { margin-top: 34px; display: flex; flex-direction: column; gap: 22px; align-items: center }
.names div { font-weight: 800; font-size: 60px; padding: 8px 40px; border-radius: 20px; background: #fff; border: 3px solid #14201B; box-shadow: 0 6px 0 #14201B }
.names div.ghost { visibility: hidden }
.bul { margin-top: 36px; display: flex; flex-direction: column; gap: 22px; text-align: left }
.bul div { font-size: 38px; font-weight: 600; background: #fff; border: 3px solid #14201B; border-radius: 18px; padding: 16px 30px; box-shadow: 0 6px 0 #14201B }
.bul div em { font-style: normal; color: #0B6B55 }
.grid { margin-top: 40px; display: grid; grid-template-columns: repeat(5, 260px); gap: 22px }
.grid div { background: #fff; border: 3px solid #14201B; border-radius: 18px; padding: 22px 10px; box-shadow: 0 6px 0 #14201B }
.grid b { display: block; font-size: 62px; font-weight: 800; color: #0B6B55 }
.grid span { font-size: 24px; color: #566660 }
.sub { position: absolute; left: 0; right: 0; bottom: 26px; display: flex; justify-content: center }
.sub div { max-width: 1500px; background: rgba(20,32,27,.86); color: #fff; font-weight: 600; font-size: 34px; line-height: 1.32; padding: 12px 28px; border-radius: 14px; text-align: center }
.tag { position: absolute; right: 40px; top: 112px; background: #F5B300; color: #14201B; font-weight: 700; font-size: 28px; padding: 10px 22px; border-radius: 14px; border: 3px solid #14201B; box-shadow: 0 5px 0 #14201B }
.note { position: absolute; left: 40px; top: 112px; font-family: Hand; font-size: 32px; color: #5B3FC4; max-width: 460px }
`

let page = null
let browser = null
async function render(name, body, { transparent = false } = {}) {
  const file = join(img, `${name}.png`)
  if (!page) {
    const { chromium } = createRequire(join(root, 'web', 'package.json'))('playwright')
    browser = await chromium.launch()
    page = await browser.newPage({ viewport: { width: W, height: H } })
  }
  const html = join(edit, 'render.html')
  writeFileSync(
    html,
    `<!doctype html><html><head><meta charset="utf-8"><style>${CSS}</style></head><body class="${transparent ? 'transparent' : ''}">${body}</body></html>`,
  )
  await page.goto(pathToFileURL(html).href)
  await page.evaluate(() => document.fonts.ready)
  if (!transparent) {
    await page.screenshot({ path: file })
    return { file, x: 0, y: 0 }
  }
  // Ảnh phủ: chỉ chụp đúng khung nội dung (ffmpeg phủ ảnh nhỏ nhanh hơn nhiều so với cả khung 1080p).
  const box = await page.evaluate(() => {
    const r = document.body.firstElementChild.firstElementChild?.getBoundingClientRect() ?? document.body.firstElementChild.getBoundingClientRect()
    return { x: Math.floor(r.x) - 8, y: Math.floor(r.y) - 4, w: Math.ceil(r.width) + 16, h: Math.ceil(r.height) + 14 }
  })
  const clip = { x: Math.max(0, box.x), y: Math.max(0, box.y), width: Math.min(W, box.w), height: Math.min(H, box.h) }
  clip.width -= clip.width % 2
  clip.height -= clip.height % 2
  await page.screenshot({ path: file, omitBackground: true, clip })
  return { file, x: clip.x, y: clip.y }
}

const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
const paper = `<div class="paper"></div><div class="margin"></div>`
const brand = `<div class="brand">${logoSvg}<span>Gia Sư Việt</span></div>`

async function renderSceneBg(scene, index) {
  const sl = slots(scene.layout)
  let frames = ''
  for (const [dev, s] of Object.entries(sl)) {
    const pad = dev === 'P' ? 14 : 16
    frames += `<div class="${dev === 'P' ? 'proj' : 'phone'}" style="left:${s.x - pad}px;top:${s.y - pad}px;width:${s.w + 2 * pad}px;height:${s.h + 2 * pad}px"></div>`
    frames += `<div class="screen" style="left:${s.x}px;top:${s.y}px;width:${s.w}px;height:${s.h}px;border-radius:${dev === 'P' ? 6 : 22}px"></div>`
    const lab = labelFor(scene.id, dev)
    if (lab) {
      // Nhãn đặt cạnh máy (dải dưới cùng dành cho phụ đề).
      const devs = Object.keys(sl)
      const right = dev === 'A' || (dev === 'G' && devs.length === 3)
      let style
      if (dev === 'P') style = `left:${s.x}px;width:${s.w}px;top:${s.y + s.h + 30}px;text-align:center`
      else if (dev === 'G') style = `left:${sl.P.x}px;width:${sl.P.w}px;top:${sl.P.y + sl.P.h + 92}px;text-align:center`
      else if (right && devs.length > 1) style = `left:${s.x + s.w + 40}px;width:440px;top:${s.y + 30}px;text-align:left`
      // Không đủ chỗ bên trái (bố cục 3 khung): đặt nhãn ngay trên máy.
      else if (s.x - 480 < 10) style = `left:${s.x - 60}px;width:${s.w + 120}px;top:${s.y - 64}px;text-align:center`
      else style = `left:${s.x - 480}px;width:440px;top:${s.y + 30}px;text-align:right`
      frames += `<div class="label" style="${style}"><b>${esc(dev === 'G' ? '← ' + lab : lab)}</b></div>`
    }
  }
  return (await render(
    `bg-${scene.id}`,
    `${paper}${brand}<div class="title"${scene.title.length > 52 ? ' style="font-size:35px;top:42px"' : ''}><span>${esc(scene.title)}</span></div><div class="step">${index}/9</div>${frames}`,
  )).file
}

function cardBody(name) {
  const logo = `<div class="logo">${logoSvg}</div>`
  switch (name) {
    case 'intro':
      return `${logo}<h1>Gia Sư Việt</h1><p>Nền tảng kết nối gia sư trực tuyến, tích hợp ứng dụng di động<br>và trợ giảng AI chạy cục bộ</p><div class="hand">Đồ án chuyên ngành</div>`
    case 'intro-gvhd':
      return `${logo}<h1>Gia Sư Việt</h1><h2>Nhóm lớp 23DTHA7 · Trường Đại học Công nghệ TP.HCM (HUTECH)</h2><p>Giảng viên hướng dẫn: <b>ThS. Võ Phạm Thành Luân</b></p>`
    case 'diff':
      return `<h2 style="font-size:58px">Điểm khác biệt</h2><div class="bul">
        <div>Trợ giảng AI chạy <em>trên máy của lớp</em> (Ollama, mô hình Qwen 2.5)</div>
        <div>Nhận dạng giọng nói Whisper <em>cục bộ</em>, không gửi ra Internet</div>
        <div>Ứng dụng Flutter cho học viên, gia sư · web cho khách và máy chiếu</div></div>`
    case 'tests':
      return `<h2 style="font-size:58px">Kiểm thử tự động</h2><div class="grid">
        <div><b>${TESTS.unit}</b><span>đơn vị (backend)</span></div>
        <div><b>${TESTS.integration}</b><span>tích hợp, PostgreSQL thật</span></div>
        <div><b>${TESTS.aiEval}</b><span>đánh giá AI</span></div>
        <div><b>${TESTS.mobile}</b><span>ứng dụng di động</span></div>
        <div><b>${TESTS.web}</b><span>web</span></div></div>
        <div class="hand">+ kịch bản demo chạy tự động trên máy ảo Android</div>`
    case 'end':
      return `${logo}<h1>Gia Sư Việt</h1><h2>Cảm ơn thầy cô và các bạn đã theo dõi</h2><p>${TEAM.map(esc).join(' · ')}<br>Lớp 23DTHA7 · HUTECH · GVHD ThS. Võ Phạm Thành Luân</p>`
  }
  const m = /^team-(\d)$/.exec(name)
  if (m) {
    const k = Number(m[1])
    return `<h2 style="font-size:58px">Thành viên nhóm</h2><p>Lớp 23DTHA7 · HUTECH</p><div class="names">${TEAM.map(
      (n, i) => `<div class="${i < k ? '' : 'ghost'}">${esc(n)}</div>`,
    ).join('')}</div>`
  }
  throw new Error(`thẻ lạ ${name}`)
}

// ───────────────────────────── Dòng thời gian ─────────────────────────────

/** Cảnh thẻ chữ không quay: tự dựng dòng thời gian từ độ dài lời đọc. */
function cardTimeline(scene) {
  let t = 0.8
  const beats = scene.beats.map((b, i) => {
    const dur = (durations[`${scene.id}/${i}`] ?? 0) / TEMPO
    const x = { i, say: b.say, card: b.card ?? scene.card, start: t, speechStart: t, speechDur: dur, waits: [], highlights: [] }
    t += dur + 0.55 + (b.hold ?? 0)
    x.end = t
    return x
  })
  return { scene: scene.id, start: 0, end: t + 0.6, beats, devices: {} }
}

/** Các mốc âm thanh (trục giờ máy). */
const TEMPO = Number(process.env.VIDEO_TEMPO ?? 1.07)
/** Độ dài lời đọc của một nhịp sau khi tăng tốc (theo tệp mp3 hiện có, không theo lúc quay). */
const speechLen = (scene, b) => (durations[b.variant != null ? `${scene.id}/${b.i}#${b.variant}` : `${scene.id}/${b.i}`] ?? b.speechDur ?? 0) / TEMPO
function audioEvents(scene, tl, { narration }) {
  const ev = []
  tl.beats.forEach((b, i) => {
    const sb = scene.beats[i] ?? {}
    if (b.audio || sb.audio) {
      const name = b.audio ?? sb.audio
      // audioAtTap: luồng ghi lời giảng bắt đầu đúng lúc gia sư bấm ở nhịp trước.
      const at = sb.audioAtTap ? (tl.beats[i - 1]?.tapAt ?? b.speechStart) : b.speechStart
      ev.push({ file: join(out, 'media', `${name}.mp3`), at, dur: durations[`media/${name}`] ?? 0, media: true })
    } else if (narration && b.say) {
      const f = files[b.variant != null ? `${scene.id}/${i}#${b.variant}` : `${scene.id}/${i}`]
      // Lời đọc phát nhanh hơn TEMPO lần khi dựng (giữ cao độ), để video gọn 9–10 phút mà không phải đọc lại.
      const d = durations[b.variant != null ? `${scene.id}/${i}#${b.variant}` : `${scene.id}/${i}`] ?? b.speechDur
      if (f) ev.push({ file: f, at: b.speechStart, dur: d / TEMPO })
    }
  })
  return ev
}

/** Khoảng giữ lại sau khi cắt khoảng lặng (> MAX_GAP s không lời đọc): giữ KEEP_A s sau câu (thấy bấm) và KEEP_B s
 *  trước câu kế (thấy kết quả). Đoạn chờ AI chỉ còn ~2 s kèm chữ "AI đang xử lý…", ghi thời gian thật. */
const MAX_GAP = Number(process.env.VIDEO_MAX_GAP ?? 1.2)
const KEEP_A = Number(process.env.VIDEO_KEEP_A ?? 0.25)
const KEEP_B = Number(process.env.VIDEO_KEEP_B ?? 0.25)
const TAP_PRE = Number(process.env.VIDEO_TAP_PRE ?? 0.3)
const TAP_POST = Number(process.env.VIDEO_TAP_POST ?? 0.7)
function keepSegments(scene, tl, t0, t1) {
  const speech = audioEvents(scene, tl, { narration: true })
    .map((e) => [e.at, e.at + e.dur])
    .sort((a, b) => a[0] - b[0])
  const cuts = []
  let cursor = t0
  for (const [s, e] of [...speech, [t1, t1]]) {
    if (s - cursor > MAX_GAP) {
      const wait = tl.beats.flatMap((b) => b.waits ?? []).find((w) => w.to > cursor + 1 && w.from < s - 1)
      // Giữ lại khoảnh khắc bấm (vòng chạm + phản hồi) nếu nó rơi vào giữa khoảng cắt.
      const from = cursor + KEEP_A
      const to = s - KEEP_B
      const taps = tl.beats.map((b) => b.tapAt).filter((x) => typeof x === 'number' && x - TAP_PRE > from + 0.3 && x + TAP_POST < to - 0.3).sort((x, y) => x - y)
      const keepIn = []
      for (const x of taps) {
        const last = keepIn.at(-1)
        if (last && x - TAP_PRE <= last[1]) last[1] = x + TAP_POST
        else keepIn.push([x - TAP_PRE, x + TAP_POST])
      }
      let f = from
      for (const [ka, kb] of keepIn) {
        cuts.push({ from: f, to: ka, real: ka - f, label: '', ai: false })
        f = kb
      }
      cuts.push({ from: f, to, real: s - cursor, label: wait?.label ?? '', ai: !!wait })
    }
    cursor = Math.max(cursor, e)
  }
  const segs = []
  let a = t0
  for (const c of cuts) {
    segs.push([a, c.from])
    a = c.to
  }
  segs.push([a, t1])
  return { segs, cuts }
}

// ───────────────────────────── Dựng một cảnh ─────────────────────────────

function run(args, cwd = edit) {
  execFileSync(ffmpeg, ['-hide_banner', '-loglevel', 'error', '-y', ...args], { cwd, stdio: ['ignore', 'inherit', 'inherit'], maxBuffer: 1 << 26 })
}

const f3 = (x) => Number(x).toFixed(3)

async function buildScene(scene, index) {
  const isCard = scene.layout === 'card'
  const tlFile = join(out, 'timeline', `${scene.id}.json`)
  if (!isCard && !existsSync(tlFile)) throw new Error(`chưa quay cảnh ${scene.id}`)
  const tl = isCard ? cardTimeline(scene) : JSON.parse(readFileSync(tlFile, 'utf8'))
  const t0 = isCard ? 0 : tl.start - 0.6
  const t1 = tl.end + 0.2
  const D = t1 - t0
  const sl = slots(scene.layout)

  // Ảnh: nền, thẻ, phụ đề, nhãn tua nhanh.
  const overlays = [] // { file, from, to, x, y }  — thời gian theo trục cảnh (0 = t0)
  let bgFile
  if (isCard) {
    bgFile = (await render(`bg-card`, `${paper}`)).file
    const seen = new Map()
    tl.beats.forEach((b, i) => {
      const name = b.card
      const from = i === 0 ? 0 : b.start - t0
      const to = i === tl.beats.length - 1 ? D : tl.beats[i + 1].start - t0
      seen.set(name, [...(seen.get(name) ?? []), [from, to]])
    })
    for (const [name, ranges] of seen) {
      const f = await render(`card-${name}`, `${paper}${name === 'intro' || name === 'end' ? '' : brand}<div class="card">${cardBody(name)}</div>`)
      for (const [from, to] of ranges) overlays.push({ ...f, from, to, card: true })
    }
  } else {
    bgFile = await renderSceneBg(scene, index)
  }
  const subs = []
  for (const b of tl.beats) {
    if (!b.say) continue
    const from = b.speechStart - t0
    const to = from + speechLen(scene, b) + 0.25
    const f = await render(`sub-${scene.id}-${b.i}`, `<div class="sub"><div>${esc(b.say)}</div></div>`, { transparent: true })
    subs.push({ ...f, from, to, sub: true, text: b.say })
  }
  for (const b of tl.beats) {
    if (b.caption) {
      const f = await render(`cap-${scene.id}-${b.i}`, `<div class="tag" style="top:112px">${esc(b.caption)}</div>`, { transparent: true })
      overlays.push({ ...f, from: (b.speechStart ?? b.start) - t0, to: (b.speechStart ?? b.start) - t0 + Math.max(4, speechLen(scene, b)) })
    }
  }
  const { segs, cuts } = keepSegments(scene, tl, t0, t1)
  for (const [k, c] of cuts.entries()) {
    // Chỉ đoạn chờ AI (> 8 s) mới có chữ; khoảng lặng ngắn giữa các thao tác cắt thẳng.
    if (!c.ai || c.real < 8) continue
    const isAi = /AI|Whisper|model|Mô hình|Trợ giảng/.test(c.label)
    const text = isAi
      ? `AI đang xử lý… · thời gian thật ${Math.round(c.real)} giây · ${c.label}`
      : `Tua nhanh · thời gian thật ${Math.round(c.real)} giây${c.label ? ` · ${c.label}` : ''}`
    const f = await render(`cut-${scene.id}-${k}`, `<div class="tag">${esc(text)}</div>`, { transparent: true })
    overlays.push({ ...f, from: c.from - t0 - KEEP_A + 0.3, to: c.to - t0 + 0.6 })
  }

  // Khung highlight (trục cảnh).
  const boxes = []
  const mapRect = (dev, r) => {
    const s = sl[dev]
    if (!s || !r) return null
    const [sw] = srcSize(dev)
    const k = s.w / sw
    const x = Math.round(s.x + r.x * k) - 8
    const y = Math.round(s.y + (r.y - CROP_TOP[dev]) * k) - 8
    const w = Math.round(r.w * k) + 16
    const h = Math.round(r.h * k) + 16
    const yy = Math.max(s.y - 6, y)
    return { x: Math.max(s.x - 6, x), y: yy, w: Math.min(w, s.w + 12), h: Math.max(20, Math.min(h, s.y + s.h + 6 - yy)) }
  }
  for (const b of tl.beats) {
    for (const h of b.highlights ?? []) {
      const r = mapRect(h.dev, h.rect)
      if (r) boxes.push({ ...r, from: h.from - t0, to: (h.to ?? h.from + 2) - t0, tap: h.kind === 'tap' })
    }
    if (b.tapAt && b.tapRect && b.tapDev) {
      const r = mapRect(b.tapDev, b.tapRect)
      if (r) boxes.push({ ...r, from: b.tapAt - t0 - 0.2, to: b.tapAt - t0 + 0.7, tap: true })
    }
  }

  // Làm mờ (đường dẫn máy chiếu có khoá trên app gia sư).
  const blurs = []
  tl.beats.forEach((b, i) => {
    if (!b.blur) return
    const prevTap = tl.beats[i - 1]?.tapAt
    const from = (prevTap ?? b.start) - t0 - 0.5
    const endBeat = tl.beats.find((x) => x.i > i && x.unblur)
    const to = endBeat ? endBeat.start - t0 + 2.5 : D
    blurs.push({ dev: b.blur.dev, rect: b.blur.rect, from, to })
  })

  // ── ffmpeg ──
  const inputs = []
  const add = (args) => inputs.push(args) - 1
  const bgIdx = add(['-loop', '1', '-framerate', String(FPS), '-t', f3(D), '-i', bgFile])
  const lines = []
  let last = `[${bgIdx}:v]`
  lines.push(`${last}format=yuv420p,setsar=1[bg0]`)
  last = '[bg0]'
  let n = 0
  // Bản quay máy ảo (A/B) có thể lẫn khung vẽ dở khi máy thiếu RAM: thay bằng khung tốt liền trước.
  for (const [dev, info] of Object.entries(tl.devices ?? {})) {
    // Chỉ màn ảo của gia sư (B) bị khung vẽ dở; màn học viên chưa từng gặp, mà nền launcher tối dễ bị nhận nhầm.
    if (dev !== 'B') continue
    for (const c of info.chunks) if (existsSync(c.file) && c.file.endsWith('.mp4')) c.file = await cleanRec(c.file)
  }
  for (const [dev, info] of Object.entries(tl.devices ?? {})) {
    const s = sl[dev]
    if (!s) continue
    const [sw, sh] = SRC[dev]
    let devLast = null
    const baseIdx = n++
    lines.push(`color=c=white:s=${s.w}x${s.h}:r=${FPS}:d=${f3(D)}[d${baseIdx}]`)
    devLast = `[d${baseIdx}]`
    for (const c of info.chunks) {
      if (!existsSync(c.file)) continue
      const off = c.t0 - t0
      const idx = add(['-itsoffset', f3(off), '-i', c.file])
      const id = n++
      lines.push(
        `[${idx}:v]${dev === 'G' ? 'crop=iw/2:ih/2:0:0,' : ''}crop=iw:ih-ih*${CROP_TOP[dev]}/${sh}:0:ih*${CROP_TOP[dev]}/${sh},scale=${s.w}:${s.h}:flags=lanczos,setsar=1,fps=${FPS}[c${id}]`,
      )
      lines.push(`${devLast}[c${id}]overlay=0:0:eof_action=repeat:repeatlast=1[o${id}]`)
      devLast = `[o${id}]`
    }
    for (const bl of blurs.filter((x) => x.dev === dev)) {
      const k = s.w / sw
      const y = Math.max(0, Math.round((bl.rect.y - CROP_TOP[dev]) * k) - 60) // rộng hơn phần tử: hộp thoại xê dịch khi có khách vào
      const h = Math.min(s.h - y, Math.round(bl.rect.h * k) + 120)
      const id = n++
      lines.push(`${devLast}split[bs${id}][bt${id}]`)
      lines.push(`[bt${id}]crop=${s.w}:${h}:0:${y},boxblur=18:3[bb${id}]`)
      lines.push(`[bs${id}][bb${id}]overlay=0:${y}:enable='between(t,${f3(bl.from)},${f3(bl.to)})'[bo${id}]`)
      devLast = `[bo${id}]`
    }
    const id = n++
    lines.push(`${last}${devLast}overlay=${s.x}:${s.y}:shortest=1[v${id}]`)
    last = `[v${id}]`
  }
  // Khung highlight: viền vàng mai dày + lớp phủ mờ khi bấm.
  for (const bx of boxes) {
    const id = n++
    const en = `enable='between(t,${f3(Math.max(0, bx.from))},${f3(Math.max(0, bx.to))})'`
    if (bx.tap) lines.push(`${last}drawbox=x=${bx.x}:y=${bx.y}:w=${bx.w}:h=${bx.h}:color=0xF5B300@0.28:t=fill:${en}[h${id}]`)
    else lines.push(`${last}drawbox=x=${bx.x - 3}:y=${bx.y - 3}:w=${bx.w + 6}:h=${bx.h + 6}:color=0x14201B@0.9:t=3:${en},drawbox=x=${bx.x}:y=${bx.y}:w=${bx.w}:h=${bx.h}:color=0xF5B300:t=7:${en}[h${id}]`)
    last = `[h${id}]`
  }
  const baseVideo = last
  // Hai nhánh: có phụ đề (bản lồng tiếng) và không phụ đề (bản để nhóm tự đọc).
  const ov = (src, list, tag) => {
    let cur = src
    for (const o of list) {
      // Ảnh chỉ tồn tại trong khoảng của nó (itsoffset + eof_action=pass) thay vì cả cảnh.
      const from = Math.max(0, o.from)
      const to = Math.min(D, o.to)
      if (to - from < 0.05) continue
      const idx = add(['-loop', '1', '-framerate', String(FPS), '-t', f3(to - from), '-itsoffset', f3(from), '-i', o.file])
      const id = n++
      lines.push(`${cur}[${idx}:v]overlay=${o.x}:${o.y}:eof_action=pass:repeatlast=0[${tag}${id}]`)
      cur = `[${tag}${id}]`
    }
    return cur
  }
  const cardsFirst = overlays.filter((o) => o.card)
  const others = overlays.filter((o) => !o.card)
  let common = ov(baseVideo, [...cardsFirst, ...others], 'k')
  lines.push(`${common}split[vs][vn]`)
  const withSubs = ov('[vs]', subs, 's')

  // Âm thanh.
  const mix = (events, tag) => {
    if (!events.length) {
      lines.push(`anullsrc=r=48000:cl=stereo,atrim=0:${f3(D)}[${tag}]`)
      return `[${tag}]`
    }
    const parts = []
    for (const e of events) {
      const idx = add(['-i', e.file])
      const id = n++
      const ms = Math.max(0, Math.round((e.at - t0) * 1000))
      lines.push(`[${idx}:a]aresample=48000,aformat=channel_layouts=stereo,${e.media ? 'volume=0.85' : `atempo=${TEMPO}`},adelay=${ms}|${ms}[a${id}]`)
      parts.push(`[a${id}]`)
    }
    lines.push(`${parts.join('')}amix=inputs=${parts.length}:normalize=0:dropout_transition=0,apad,atrim=0:${f3(D)}[${tag}]`)
    return `[${tag}]`
  }
  const aFull = mix(audioEvents(scene, tl, { narration: true }), 'af')
  const aMedia = mix(audioEvents(scene, tl, { narration: false }), 'am')

  // Cắt khoảng lặng dài rồi ghép, mờ dần đầu/cuối cảnh.
  const L = segs.reduce((s, [a, b]) => s + (b - a), 0)
  const cutJoin = (v, a, tag) => {
    const k = segs.length
    lines.push(`${v}split=${k}${segs.map((_, i) => `[${tag}v${i}]`).join('')}`)
    lines.push(`${a}asplit=${k}${segs.map((_, i) => `[${tag}a${i}]`).join('')}`)
    const pairs = segs.map(([a0, b0], i) => {
      lines.push(`[${tag}v${i}]trim=${f3(a0 - t0)}:${f3(b0 - t0)},setpts=PTS-STARTPTS[${tag}tv${i}]`)
      lines.push(`[${tag}a${i}]atrim=${f3(a0 - t0)}:${f3(b0 - t0)},asetpts=PTS-STARTPTS[${tag}ta${i}]`)
      return `[${tag}tv${i}][${tag}ta${i}]`
    })
    lines.push(`${pairs.join('')}concat=n=${k}:v=1:a=1[${tag}cv][${tag}ca]`)
    lines.push(`[${tag}cv]fade=t=in:st=0:d=0.45,fade=t=out:st=${f3(L - 0.5)}:d=0.5,format=yuv420p[${tag}V]`)
    lines.push(`[${tag}ca]afade=t=in:st=0:d=0.3,afade=t=out:st=${f3(L - 0.5)}:d=0.5[${tag}A]`)
  }
  cutJoin(withSubs, aFull, 'x')
  cutJoin('[vn]', aMedia, 'y')

  const script = join(edit, `${scene.id}.filter`)
  writeFileSync(script, lines.join(';\n'))
  const enc = ['-c:v', 'libx264', '-preset', 'medium', '-crf', '22', '-maxrate', '5M', '-bufsize', '10M', '-r', String(FPS), '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k', '-ar', '48000']
  run([
    ...inputs.flat(),
    '-/filter_complex',
    script,
    '-map', '[xV]', '-map', '[xA]', ...enc, join(edit, `${scene.id}.mp4`),
    '-map', '[yV]', '-map', '[yA]', ...enc, join(edit, `${scene.id}-khong-tieng.mp4`),
  ])

  // Phụ đề theo trục đã cắt.
  const mapT = (t) => {
    let acc = 0
    for (const [a, b] of segs) {
      if (t < a) return acc
      if (t <= b) return acc + (t - a)
      acc += b - a
    }
    return acc
  }
  const srt = subs.map((s) => ({ from: mapT(s.from + t0), to: mapT(s.to + t0), text: s.text }))
  writeFileSync(join(edit, `${scene.id}.json`), JSON.stringify({ id: scene.id, length: L, srt, cuts: cuts.map((c) => ({ real: c.real, label: c.label })) }, null, 2))
  console.log(`  ${scene.id}: ${L.toFixed(1)} s (quay ${D.toFixed(1)} s, cắt ${cuts.length} khoảng lặng)`)
}

// ───────────────────────────── Ghép ─────────────────────────────

const ts = (t) => {
  const ms = Math.round(t * 1000)
  const h = Math.floor(ms / 3600000)
  const m = Math.floor((ms % 3600000) / 60000)
  const s = Math.floor((ms % 60000) / 1000)
  return `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')},${String(ms % 1000).padStart(3, '0')}`
}

function concatAll() {
  mkdirSync(FINAL_DIR, { recursive: true })
  for (const [suffix, outName] of [
    ['', 'GiaSuViet-gioi-thieu.mp4'],
    ['-khong-tieng', 'GiaSuViet-khong-tieng.mp4'],
  ]) {
    const list = join(edit, `list${suffix}.txt`)
    writeFileSync(list, scenes.map((s) => `file '${join(edit, `${s.id}${suffix}.mp4`).replace(/\\/g, '/')}'`).join('\n'))
    run(['-f', 'concat', '-safe', '0', '-i', list, '-c', 'copy', '-movflags', '+faststart', join(FINAL_DIR, outName)])
  }
  let acc = 0
  let k = 1
  const lines = []
  for (const s of scenes) {
    const meta = JSON.parse(readFileSync(join(edit, `${s.id}.json`), 'utf8'))
    for (const x of meta.srt) lines.push(`${k++}\n${ts(acc + x.from)} --> ${ts(acc + x.to)}\n${x.text}\n`)
    acc += meta.length
  }
  writeFileSync(join(FINAL_DIR, 'GiaSuViet-gioi-thieu.srt'), lines.join('\n'))
  for (const f of ['GiaSuViet-gioi-thieu.mp4', 'GiaSuViet-khong-tieng.mp4']) {
    const mb = statSync(join(FINAL_DIR, f)).size / 1048576
    console.log(`${f}: ${mb.toFixed(1)} MB`)
  }
  console.log(`tổng: ${(acc / 60).toFixed(2)} phút`)
}

const only = process.argv.slice(2)
try {
  for (const [i, s] of scenes.entries()) {
    if (only.length && !only.includes(s.id)) continue
    await buildScene(s, i)
  }
} finally {
  await browser?.close()
}
if (!only.includes('--no-concat')) {
  const missing = scenes.filter((s) => !existsSync(join(edit, `${s.id}.mp4`)))
  if (missing.length) console.log('chưa ghép, thiếu:', missing.map((s) => s.id).join(', '))
  else concatAll()
}
export { copyFileSync }
