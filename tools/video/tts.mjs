// Đợt 19 — đọc lời thoại bằng edge-tts (giọng vi-VN), mỗi nhịp một tệp mp3, ghi thời lượng vào out/tts/durations.json.
// Cũng tạo âm thanh mẫu: lời giảng (loi-giang.wav) và câu hỏi giọng nói (cau-hoi.wav) — WAV PCM 16 kHz mono như micro.
//
//   node tools/video/tts.mjs [--force]
//
// Cần: Python có gói edge-tts (`python -m edge_tts`) và ffmpeg/ffprobe trong PATH. edge-tts gửi CÂU THOẠI (không có
// dữ liệu người dùng) tới dịch vụ đọc của Microsoft.
import { execFileSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { existsSync, mkdirSync, rmSync, statSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

import { MEDIA_SPEECH, NARRATOR, scenes } from './scenes.mjs'

const here = dirname(fileURLToPath(import.meta.url))
const out = join(here, 'out')
const force = process.argv.includes('--force')

const sleep = (ms) => Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms)

function tts(text, voice, rate, file) {
  if (existsSync(file) && statSync(file).size > 1000 && !force) return
  mkdirSync(dirname(file), { recursive: true })
  for (let attempt = 1; ; attempt++) {
    try {
      execFileSync('python', ['-m', 'edge_tts', '--voice', voice, `--rate=${rate}`, '--text', text, '--write-media', file], {
        stdio: ['ignore', 'ignore', 'pipe'],
      })
      return
    } catch (e) {
      // Dịch vụ đọc thỉnh thoảng đóng kết nối (giới hạn tần suất): xoá tệp dở, chờ rồi thử lại.
      rmSync(file, { force: true })
      if (attempt >= 10) throw new Error(`edge-tts lỗi: ${String(e.stderr).split('\n').slice(-2).join(' ')}`)
      sleep(3000 * attempt)
    }
  }
}

export function duration(file) {
  const s = execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', file])
  return Number.parseFloat(String(s).trim())
}

/** Tệp theo băm của câu + giọng: sửa câu nào thì chỉ đọc lại câu đó, thêm/bớt nhịp không làm lệch tệp. */
export function ttsFile(sceneId, text) {
  const h = createHash('sha1').update(`${NARRATOR.voice}|${NARRATOR.rate}|${text}`).digest('hex').slice(0, 12)
  return join(out, 'tts', sceneId, `${h}.mp3`)
}

const durations = {}
const files = {}
for (const scene of scenes) {
  scene.beats.forEach((beat, i) => {
    // Nhịp `choose`: đọc sẵn mọi phương án, lúc quay đạo diễn chọn câu đúng với màn hình.
    for (const [k, v] of (beat.choose ?? []).entries()) {
      const file = ttsFile(scene.id, v.say)
      tts(v.say, NARRATOR.voice, NARRATOR.rate, file)
      durations[`${scene.id}/${i}#${k}`] = duration(file)
      files[`${scene.id}/${i}#${k}`] = file
    }
    if (!beat.say) return
    const file = ttsFile(scene.id, beat.say)
    tts(beat.say, NARRATOR.voice, NARRATOR.rate, file)
    durations[`${scene.id}/${i}`] = duration(file)
    files[`${scene.id}/${i}`] = file
  })
}

for (const [name, spec] of Object.entries(MEDIA_SPEECH)) {
  const mp3 = join(out, 'media', `${name}.mp3`)
  tts(spec.text, spec.voice, spec.rate, mp3)
  const wav = join(out, 'media', `${name}.wav`)
  if (!existsSync(wav) || force) {
    // 0,4 s lặng ở đầu + cuối cho Whisper/VAD; PCM 16-bit 16 kHz mono như micro thật.
    execFileSync('ffmpeg', ['-y', '-v', 'error', '-i', mp3, '-af', 'adelay=400,apad=pad_dur=0.6', '-ar', '16000', '-ac', '1', '-c:a', 'pcm_s16le', wav])
  }
  durations[`media/${name}`] = duration(wav)
}

writeFileSync(join(out, 'tts', 'durations.json'), JSON.stringify(durations, null, 2))
writeFileSync(join(out, 'tts', 'files.json'), JSON.stringify(files, null, 2))
const total = Object.entries(durations)
  .filter(([k]) => !k.startsWith('media/'))
  .reduce((a, [, v]) => a + v, 0)
console.log(`Đã đọc ${Object.keys(durations).length} đoạn; tổng lời thoại ${(total / 60).toFixed(1)} phút.`)
for (const scene of scenes) {
  const s = scene.beats.reduce((a, _b, i) => a + (durations[`${scene.id}/${i}`] ?? durations[`${scene.id}/${i}#0`] ?? 0), 0)
  console.log(`  ${scene.id.padEnd(26)} ${s.toFixed(1)} s`)
}
