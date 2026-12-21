// Đợt 19 — tự xem lại video: trích 1 khung hình mỗi 5 giây, ghép thành tờ 4×4 (mỗi tờ 80 giây video)
// để soát lỗi hiển thị, lộ bí mật (mật khẩu, khoá máy chiếu, tệp bí mật) và tiếng khớp hình (đối chiếu .srt).
//   node tools/video/review.mjs [đường-dẫn-video]
import { execFileSync } from 'node:child_process'
import { mkdirSync, readdirSync, rmSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const video = process.argv[2] ?? 'C:\\DoAn\\video-gioi-thieu\\GiaSuViet-gioi-thieu.mp4'
const dir = join(here, 'out', 'review')
rmSync(dir, { recursive: true, force: true })
mkdirSync(dir, { recursive: true })
const ffmpeg = process.env.FFMPEG ?? 'ffmpeg'
// Đợt 21: trước đây dùng `fps=1/5,tile` một lượt — tờ cuối mất ~10 ô (9:20–10:05 không được soát). Nay trích TỪNG
// khung bằng tua chính xác rồi mới ghép tờ, mỗi khung có mốc thời gian ở góc để đối chiếu với phụ đề .srt.
const probe = ffmpeg.replace(/ffmpeg(\.exe)?$/i, 'ffprobe$1')
const dur = Number(execFileSync(probe, ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', video]).toString().trim())
const frames = join(dir, 'khung')
mkdirSync(frames, { recursive: true })
let k = 0
for (let t = 0; t < dur - 0.2; t += 5, k++) {
  const hms = new Date(t * 1000).toISOString().slice(11, 19)
  execFileSync(ffmpeg, [
    '-hide_banner', '-loglevel', 'error', '-y', '-ss', String(t), '-i', video, '-frames:v', '1',
    '-vf', `scale=480:-1,drawtext=fontfile='C\\:/Windows/Fonts/arial.ttf':text='${hms.replace(/:/g, '\\:')}':x=8:y=8:fontsize=22:fontcolor=white:box=1:boxcolor=black@0.6`,
    join(frames, `k-${String(k).padStart(3, '0')}.png`),
  ])
}
execFileSync(ffmpeg, ['-hide_banner', '-loglevel', 'error', '-y', '-framerate', '1', '-i', join(frames, 'k-%03d.png'), '-vf', 'tile=4x4', join(dir, 'to-%02d.png')], { stdio: 'inherit' })
rmSync(frames, { recursive: true, force: true })
console.log(`${k} khung`)
console.log(readdirSync(dir).map((f) => join(dir, f)).join('\n'))
