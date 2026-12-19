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
// Mỗi khung có mốc thời gian (giây) ở góc để đối chiếu với phụ đề .srt.
execFileSync(
  ffmpeg,
  [
    '-hide_banner', '-loglevel', 'error', '-y', '-i', video,
    '-vf', "fps=1/5,scale=480:-1,drawtext=fontfile='C\\:/Windows/Fonts/arial.ttf':text='%{pts\\:hms}':x=8:y=8:fontsize=22:fontcolor=white:box=1:boxcolor=black@0.6,tile=4x4",
    join(dir, 'to-%02d.png'),
  ],
  { stdio: 'inherit' },
)
console.log(readdirSync(dir).map((f) => join(dir, f)).join('\n'))
