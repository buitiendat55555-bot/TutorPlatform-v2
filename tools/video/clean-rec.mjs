// Bỏ khung hình hỏng (sọc đen ngang) trong bản quay gRPC của máy ảo.
// Khi máy thiếu RAM, máy ảo (swiftshader) thỉnh thoảng trả khung vẽ dở: các dải đen xen kẽ nội dung.
// Cách làm: giải mã bản thu nhỏ xám để tìm khung hỏng, rồi dùng `select` bỏ chúng; `fps` lặp lại khung tốt liền trước.
// Dùng: node tools/video/clean-rec.mjs <file.mp4>  → in đường dẫn bản sạch (hoặc chính tệp nếu không có khung hỏng).
import { spawn, execFileSync } from 'node:child_process'
import { existsSync, statSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const FFMPEG = process.env.FFMPEG || 'ffmpeg'
const W = 180
const H = 800

/** Khung hỏng: các dải đen tuyền (sáng nhất < 16) xen kẽ nội dung, thường cắt chéo nên chỉ phủ một phần chiều ngang.
 *  Chia khung thành 6 cột; cột nào có ≥ 24 lần chuyển đen/không đen theo chiều dọc là hỏng.
 *  Giao diện tối (nền ~30) không có hàng đen tuyền; màn đen hẳn không có lần chuyển nào. */
export function isStriped(gray, w = W, h = H) {
  const cols = 6
  const cw = Math.floor(w / cols)
  for (let c = 0; c < cols; c++) {
    let flips = 0
    let pure = 0
    let prev = null
    for (let y = 0; y < h; y++) {
      let max = 0
      for (let x = c * cw; x < (c + 1) * cw; x++) if (gray[y * w + x] > max) max = gray[y * w + x]
      const d = max < 16
      if (d) pure++
      if (prev !== null && d !== prev) flips++
      prev = d
    }
    if (flips >= 40 && pure >= 24) return true
    // Khung gần như đen hẳn với vài vệt nội dung (máy ảo mới vẽ được vài dòng): app gia sư không có màn nào đen > 60%.
    if (pure >= h * 0.6 && flips >= 10) return true
  }
  return false
}

export function findBadFrames(file) {
  return new Promise((resolve, reject) => {
    const p = spawn(FFMPEG, ['-v', 'error', '-i', file, '-vf', `scale=${W}:${H},format=gray`, '-f', 'rawvideo', '-'])
    const size = W * H
    let buf = Buffer.alloc(0)
    let n = 0
    const bad = []
    p.stdout.on('data', (c) => {
      buf = Buffer.concat([buf, c])
      while (buf.length >= size) {
        if (isStriped(buf.subarray(0, size))) bad.push(n)
        buf = buf.subarray(size)
        n++
      }
    })
    p.on('error', reject)
    p.on('close', (code) => (code === 0 ? resolve({ bad, total: n }) : reject(new Error(`ffmpeg mã ${code}`))))
  })
}

export async function cleanRec(file) {
  const out = file.replace(/\.mp4$/, '.clean.mp4')
  if (existsSync(out) && statSync(out).mtimeMs > statSync(file).mtimeMs) return out
  const { bad, total } = await findBadFrames(file)
  if (!bad.length) return file
  // Gom các khung liền nhau thành đoạn để biểu thức ngắn.
  const ranges = []
  for (const i of bad) {
    const r = ranges.at(-1)
    if (r && i === r[1] + 1) r[1] = i
    else ranges.push([i, i])
  }
  const expr = ranges.map(([a, b]) => (a === b ? `eq(n\\,${a})` : `between(n\\,${a}\\,${b})`)).join('+')
  const fps = execFileSync(FFMPEG.replace(/ffmpeg(\.exe)?$/i, 'ffprobe$1'), ['-v', 'error', '-select_streams', 'v', '-show_entries', 'stream=r_frame_rate', '-of', 'csv=p=0', file]).toString().trim()
  execFileSync(FFMPEG, ['-v', 'error', '-y', '-i', file, '-vf', `select='not(${expr})',fps=${fps}`, '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '16', '-pix_fmt', 'yuv420p', out])
  console.log(`  ${file.split(/[\\/]/).pop()}: bỏ ${bad.length}/${total} khung hỏng`)
  return out
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
  const f = process.argv[2]
  if (process.argv.includes('--list')) console.log(JSON.stringify(await findBadFrames(f)))
  else console.log(await cleanRec(f))
}
