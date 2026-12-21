// Đợt 20: đo 5 bài "Chụp bài tập" của kịch bản demo trên stack demo đang chạy, để chọn sẵn bài ra "đã kiểm" nhanh nhất.
// Đăng nhập học viên demo bằng mật khẩu trong demo-local.env (chỉ đọc biến APP_DEMO_PASSWORD, không in ra).
//
//   node infra/scripts/demo-homework-pick.mjs [--runs 2] [--tag 7b] [--only chuyen-dong,hcn-chu-vi] [--gap 8]
//   DEMO_ENV_FILE=... DEMO_API=http://localhost:5081 node infra/scripts/demo-homework-pick.mjs
//
// Ghi kết quả vào docs/demo/chon-bai-chup-<tag>.json và in bảng tóm tắt.
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const repo = join(dirname(fileURLToPath(import.meta.url)), '..', '..')
const api = process.env.DEMO_API || 'http://localhost:5081'
const envFile = process.env.DEMO_ENV_FILE || 'C:/DoAn/keys/demo-local.env'
const email = process.env.DEMO_STUDENT_EMAIL || 'minhanh.nguyen@demo.tutorplatform.local'
const arg = (name, def) => {
  const i = process.argv.indexOf(name)
  return i > 0 ? process.argv[i + 1] : def
}
const runs = Number(arg('--runs', '2'))
const tag = arg('--tag', 'ket-qua')
const only = arg('--only', '')
  .split(',')
  .filter(Boolean)
const gapMs = Number(arg('--gap', '0')) * 1000

/** 5 bài của kịch bản demo + ảnh đề hình chữ nhật thêm ở Đợt 20 (docs/KICH-BAN-DEMO-HOI-DONG.md mục 5 và bài làm nóng của demo-preflight). */
const problems = [
  { id: 'anh-pt-bac-hai', photo: 'ai/samples/homework/phuong-trinh-bac-hai.jpg', note: 'ảnh mẫu trong kịch bản (đọc ảnh + gợi ý)' },
  {
    id: 'anh-hinh-chu-nhat',
    photo: 'ai/samples/homework/hinh-chu-nhat.jpg',
    note: 'Đợt 20: ảnh đề bài hình chữ nhật (bài lời văn máy thế lại kiểm được)',
  },
  { id: 'pt-x2-5x-6', problem: 'Giải phương trình x^2 - 5x + 6 = 0', note: 'bài làm nóng của demo-preflight' },
  {
    id: 'chuyen-dong',
    problem:
      'Một ô tô đi từ A đến B với vận tốc 50 km/h, lúc về đi với vận tốc 40 km/h. Tổng thời gian cả đi và về là 9 giờ. Tính quãng đường AB.',
    note: 'bài lời văn chuyển động lớp 8 (kịch bản mục 5)',
  },
  {
    id: 'ga-cho',
    problem: 'Vừa gà vừa chó có tất cả 36 con, đếm được 100 chân. Hỏi có bao nhiêu con gà, bao nhiêu con chó?',
    note: 'bài lời văn lớp 8',
  },
  {
    id: 'hcn-chu-vi',
    problem: 'Một hình chữ nhật có chu vi 30 cm, chiều dài hơn chiều rộng 3 cm. Tính diện tích hình chữ nhật.',
    note: 'bài lời văn lớp 8',
  },
]

function password() {
  const line = readFileSync(envFile, 'utf8')
    .split(/\r?\n/)
    .find((l) => l.startsWith('APP_DEMO_PASSWORD='))
  if (!line) throw new Error('Không thấy APP_DEMO_PASSWORD trong tệp môi trường demo.')
  return line.slice('APP_DEMO_PASSWORD='.length).trim().replace(/^["']|["']$/g, '')
}

async function login() {
  const res = await fetch(`${api}/api/auth/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password: password() }),
  })
  if (!res.ok) throw new Error(`Đăng nhập thất bại: HTTP ${res.status}`)
  return (await res.json()).accessToken
}

async function readPhoto(token, path) {
  const form = new FormData()
  form.append('image', new Blob([readFileSync(join(repo, path))], { type: 'image/jpeg' }), 'de-bai.jpg')
  const start = Date.now()
  const res = await fetch(`${api}/api/ai/homework/read`, { method: 'POST', headers: { Authorization: `Bearer ${token}` }, body: form })
  const body = await res.json().catch(() => ({}))
  if (!res.ok) throw new Error(`Đọc ảnh: HTTP ${res.status} ${body.code ?? ''}`)
  return { problem: body.problem, ms: Date.now() - start }
}

async function hints(token, problem) {
  const start = Date.now()
  const res = await fetch(`${api}/api/ai/homework/hints`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
    body: JSON.stringify({ problem }),
    signal: AbortSignal.timeout(400_000),
  })
  const body = await res.json().catch(() => ({}))
  return { status: res.status, ms: Date.now() - start, body }
}

const token = await login()
const results = []
for (let r = 1; r <= runs; r++) {
  for (const p of problems.filter((x) => !only.length || only.includes(x.id))) {
    // Giới hạn AI 10 lần/phút mỗi người: --gap giãn cách giữa các lần gọi khi đo nhiều lượt.
    if (gapMs) await new Promise((r) => setTimeout(r, gapMs))
    const row = { id: p.id, run: r, note: p.note }
    try {
      let problem = p.problem
      if (p.photo) {
        const read = await readPhoto(token, p.photo)
        problem = read.problem
        row.readMs = read.ms
      }
      row.problem = problem
      const h = await hints(token, problem)
      row.status = h.status
      row.hintsMs = h.ms
      row.totalMs = (row.readMs ?? 0) + h.ms
      row.checked = h.body.answerChecked ?? null
      row.answer = (h.body.answer ?? h.body.code ?? '').slice(0, 300)
      row.steps = h.body.steps?.length ?? 0
    } catch (e) {
      row.error = String(e.message ?? e)
    }
    results.push(row)
    const s = (ms) => (ms == null ? '-' : `${(ms / 1000).toFixed(1)} s`)
    console.log(
      `${r}/${runs} ${p.id.padEnd(15)} đọc ${s(row.readMs).padStart(7)}  gợi ý ${s(row.hintsMs).padStart(7)}  ${
        row.error ? 'LỖI ' + row.error : row.checked ? 'đã kiểm' : 'chưa chắc'
      }`
    )
  }
}

const dir = join(repo, 'docs', 'demo')
mkdirSync(dir, { recursive: true })
const out = join(dir, `chon-bai-chup-${tag}.json`)
writeFileSync(out, JSON.stringify({ api, runs, at: new Date().toISOString(), results }, null, 2))
console.log(`→ ${out}`)
