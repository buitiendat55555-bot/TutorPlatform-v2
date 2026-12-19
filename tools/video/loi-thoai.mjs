// Đợt 19 — xuất lời thoại (docs/video/loi-thoai.md) từ chính kịch bản quay (scenes.mjs), để chữ trong
// tài liệu, giọng đọc và phụ đề luôn là một.  node tools/video/loi-thoai.mjs
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'
import { MEDIA_SPEECH, NARRATOR, scenes } from './scenes.mjs'

const here = dirname(fileURLToPath(import.meta.url))
const root = join(here, '..', '..')
const durFile = join(here, 'out', 'tts', 'durations.json')
const durations = existsSync(durFile) ? JSON.parse(readFileSync(durFile, 'utf8')) : {}

const who = { A: 'học viên', B: 'gia sư', G: 'khách', P: 'máy chiếu' }
function target(t) {
  if (!t) return ''
  if (typeof t === 'string') return `«${t}»`
  return `«${t.value}»`
}
function action(cmd) {
  if (!cmd) return ''
  const d = who[cmd.dev] ?? cmd.dev
  switch (cmd.op) {
    case 'tap':
      return `${d} bấm ${target(cmd.target)}`
    case 'locate':
      return `khoanh ${target(cmd.target)} (${d})`
    case 'type':
      return `${d} gõ "${cmd.text}"`
    case 'hold':
      return `${d} giữ ${target(cmd.target)}`
    case 'tab':
      return `${d} mở tab «${cmd.label}»`
    case 'webTap':
      return `${d} bấm «${cmd.text}» (cổng giả lập)`
    case 'wait':
      return `chờ ${cmd.any.map(target).join(' / ')}`
    case 'idle':
    case 'toShell':
      return ''
    case 'home':
      return `${d} về trang chủ`
    case 'back':
      return `${d} quay lại`
    default:
      return `${d}: ${cmd.op}`
  }
}

const fmt = (s) => `${Math.floor(s / 60)}:${String(Math.round(s % 60)).padStart(2, '0')}`
let total = 0
const out = [
  '# Lời thoại video giới thiệu Gia Sư Việt (Đợt 19)',
  '',
  '> Tệp này **sinh tự động** từ `tools/video/scenes.mjs` (`node tools/video/loi-thoai.mjs`) — sửa lời ở đó rồi xuất lại.',
  `> Giọng đọc: \`${NARRATOR.voice}\` (${NARRATOR.rate}), edge-tts. Mỗi câu gắn một bước thao tác: nói xong câu mới bấm.`,
  '> Trình tự mỗi tính năng: vấn đề → đang bấm gì → kết quả hiện ra → điểm khác biệt.',
  '',
]
for (const s of scenes) {
  const secs = s.beats.reduce((a, _, i) => a + (durations[`${s.id}/${i}`] ?? durations[`${s.id}/${i}#0`] ?? 0), 0)
  total += secs
  out.push(`## ${s.id} — ${s.title}${secs ? ` (~${fmt(secs)} lời đọc)` : ''}`, '')
  out.push('| # | Lời thoại | Thao tác trên màn hình |', '|---|---|---|')
  s.beats.forEach((b, i) => {
    const acts = []
    if (b.card) acts.push(`thẻ chữ \`${b.card}\``)
    for (const c of b.pre ?? []) acts.push(`(trước) ${action(c)}`)
    for (const c of b.run ?? []) acts.push(action(c))
    if (b.show) acts.push(action(b.show))
    if (b.tap) acts.push(`→ sau câu: ${b.tap === true ? action({ ...b.show, op: 'tap' }) : action(b.tap)}`)
    for (const c of b.then ?? []) acts.push(action(c))
    const say =
      b.say ||
      (b.choose
        ? `*Chọn theo màn hình:* ${b.choose.map((v, k) => `**(${k + 1}${v.if ? ` nếu thấy ${target(v.if.target)}` : ', còn lại'})** ${v.say}`).join(' ')}`
        : b.audio
          ? `*(âm thanh mẫu: ${MEDIA_SPEECH[b.audio]?.text ?? b.audio})*`
          : '')
    out.push(`| ${i + 1} | ${say.replace(/\|/g, '\\|')} | ${acts.filter((x) => x && !x.endsWith(' ')).join('; ').replace(/\|/g, '\\|')} |`)
  })
  out.push('')
}
out.push(`**Tổng lời đọc:** ~${fmt(total)} (chưa tính thời gian thao tác và chờ AI; phần chờ AI dài được tua nhanh khi dựng, có ghi thời gian thật).`, '')
out.push('## Âm thanh mẫu (chỉ ở chế độ quay video)', '')
for (const [k, v] of Object.entries(MEDIA_SPEECH)) out.push(`- \`${k}\` (${v.voice}): ${v.text}`)
out.push('')
const file = join(root, 'docs', 'video', 'loi-thoai.md')
mkdirSync(dirname(file), { recursive: true })
writeFileSync(file, out.join('\n'))
console.log(`đã ghi ${file} (~${fmt(total)})`)
