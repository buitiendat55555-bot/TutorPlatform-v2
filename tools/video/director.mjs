// Đợt 19 — bộ đạo diễn quay video: điều khiển app trên 2 máy ảo (tác tử integration_test/video_agent_test.dart) và
// web khách/màn trình chiếu (Playwright), quay màn hình, ghi dòng thời gian từng nhịp để khi dựng khớp tiếng với hình.
//
//   node tools/video/director.mjs            # chạy nền; điều khiển qua http://127.0.0.1:7700
//     POST /run    {"dev":"A","op":"dump"}  — một lệnh (thăm dò màn hình, đăng nhập trước khi quay…)
//     POST /scene  {"id":"03-phong-hoc-1-1"} — quay trọn một cảnh (trả về khi xong), ghi out/timeline/<id>.json
//     GET  /status
//
// Một máy ảo, hai màn hình (RAM máy dev không đủ cho hai máy ảo): A = học viên (package …tutorplatform.va, màn hình 0),
// B = gia sư (…tutorplatform.vb, màn hình phụ). `adb reverse tcp:7777` → bộ đạo diễn; tác tử gửi kèm tên package.
// KHÔNG quay lúc đăng nhập: lệnh login chỉ chạy ngoài /scene (lúc không quay).
import { execFile, execFileSync, spawn } from 'node:child_process'
import { existsSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { createServer } from 'node:http'
import { createRequire } from 'node:module'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'


const here = dirname(fileURLToPath(import.meta.url))
const root = join(here, '..', '..')
const out = join(here, 'out')
const adb = process.env.ADB ?? join(process.env.LOCALAPPDATA ?? '', 'Android/Sdk/platform-tools/adb.exe')
const WEB = process.env.VIDEO_WEB ?? 'http://localhost:5174'
const SERIAL = process.env.DEV_SERIAL ?? 'emulator-5554'
const SERIALS = { A: SERIAL, B: SERIAL }
const PACKAGES = { A: 'vn.edu.tutorplatform.va', B: 'vn.edu.tutorplatform.vb' }
/** Màn hình của từng vai (id màn hình phụ đọc từ dumpsys lúc chạy). */
const DISPLAYS = { A: 0, B: Number(process.env.DISPLAY_B ?? 2) }
const sleep = (ms) => new Promise((r) => setTimeout(r, ms))
const now = () => Date.now() / 1000

const durations = JSON.parse(readFileSync(join(out, 'tts', 'durations.json'), 'utf8'))

function log(...a) {
  console.log(new Date().toISOString().slice(11, 19), ...a)
}

// ───────────────────────────── Tác tử trên máy ảo ─────────────────────────────

class Agent {
  constructor(name) {
    this.name = name
    this.queue = []
    this.waiter = null // { res, timer } của GET /cmd đang chờ
    this.pending = new Map() // id → { resolve, sentAt }
    this.inflight = null // lệnh đã gửi, chưa có /done
    this.lastSeen = 0
    this.seq = 0
  }

  handle(req, res, url) {
    {
      this.lastSeen = now()
      if (req.method === 'GET' && url.pathname === '/cmd') {
        if (this.waiter) this.flush(this.waiter.res, null)
        // Tác tử làm từng lệnh một và chỉ hỏi lệnh mới khi đã xong lệnh cũ. Còn lệnh đã gửi mà chưa có /done
        // nghĩa là phản hồi long-poll bị rớt (máy thiếu RAM) và tác tử chưa nhận: gửi lại, không thì đạo diễn chờ mãi.
        // Chờ 3 s để /done tới muộn hơn lần hỏi kế tiếp không làm chạy lệnh hai lần.
        const sent = this.inflight && this.pending.get(this.inflight.id)?.sentAt
        if (sent && now() - sent > 3) {
          log(`  ! máy ${this.name}: gửi lại lệnh ${this.inflight.id} (${this.inflight.op}) — lần gửi trước bị rớt`)
          return this.flush(res, this.inflight)
        }
        if (this.queue.length) return this.deliver(res)
        const timer = setTimeout(() => {
          if (this.waiter?.res === res) {
            this.waiter = null
            this.flush(res, null)
          }
        }, 25_000)
        this.waiter = { res, timer }
        return
      }
      if (req.method === 'POST' && url.pathname === '/done') {
        let body = ''
        req.on('data', (c) => (body += c))
        req.on('end', () => {
          res.end('ok')
          const r = JSON.parse(body)
          const p = this.pending.get(r.id)
          if (!p) return
          this.pending.delete(r.id)
          if (this.inflight?.id === r.id) this.inflight = null
          r.sentAt = p.sentAt
          r.doneAt = now()
          if (typeof r.actAt === 'number') r.actHost = p.sentAt + r.actAt / 1000
          p.resolve(r)
        })
        return
      }
      res.statusCode = 404
      res.end()
    }
  }

  flush(res, cmd) {
    res.setHeader('content-type', 'application/json')
    res.end(cmd ? JSON.stringify(cmd) : '{}')
  }

  deliver(res) {
    const cmd = this.queue.shift()
    this.inflight = cmd
    this.pending.get(cmd.id).sentAt = now()
    this.flush(res, cmd)
  }

  send(cmd) {
    const id = `${this.name}${++this.seq}`
    const full = { ...cmd, id }
    delete full.dev
    return new Promise((resolve) => {
      this.pending.set(id, { resolve, sentAt: 0 })
      this.queue.push(full)
      if (this.waiter) {
        clearTimeout(this.waiter.timer)
        const { res } = this.waiter
        this.waiter = null
        this.deliver(res)
      }
    })
  }
}

const agents = { A: new Agent('A'), B: new Agent('B') }
createServer((req, res) => {
  const url = new URL(req.url, 'http://x')
  const pkg = url.searchParams.get('pkg') ?? ''
  const role = Object.keys(PACKAGES).find((k) => PACKAGES[k] === pkg)
  if (!role) {
    res.statusCode = 404
    return res.end()
  }
  agents[role].handle(req, res, url)
}).listen(7777, '127.0.0.1')

function adbArgs(dev, ...args) {
  return ['-s', SERIALS[dev], ...args]
}

function adbSync(dev, ...args) {
  return execFileSync(adb, adbArgs(dev, ...args), { stdio: ['ignore', 'pipe', 'pipe'] }).toString()
}
/** Bản bất đồng bộ: dùng khi đang quay, để vòng lặp không bị chặn (bộ quay gRPC phải ghi khung đều 30 fps). */
function adbAsync(dev, ...args) {
  return new Promise((resolve, reject) =>
    execFile(adb, adbArgs(dev, ...args), { maxBuffer: 1 << 24 }, (e, out) => (e ? reject(e) : resolve(String(out)))),
  )
}

// ───────────────────────────── Web (Playwright) ─────────────────────────────

const requireWeb = createRequire(join(root, 'web', 'package.json'))
const { chromium } = requireWeb('playwright')
let browser = null
const web = { G: null, P: null, W: null } // { context, page, t0, dsf, file }
const state = { invite: null } // { code, joinUrl, presentUrl }

async function openWeb(dev, sceneId) {
  browser ??= await chromium.launch({ headless: true })
  const phone = dev === 'G'
  // W (Đợt 21) = web quản trị trên máy tính: phiên đăng nhập nạp từ ADMIN_STATE (đăng nhập ngoài lúc quay, không quay màn đăng nhập).
  const viewport = phone ? { width: 390, height: 844 } : dev === 'W' ? { width: 1600, height: 900 } : { width: 1920, height: 1080 }
  const dsf = phone ? 2 : 1
  const dir = join(out, 'rec', sceneId, dev)
  mkdirSync(dir, { recursive: true })
  const context = await browser.newContext({
    viewport,
    deviceScaleFactor: dsf,
    isMobile: phone,
    hasTouch: phone,
    locale: 'vi-VN',
    timezoneId: 'Asia/Ho_Chi_Minh',
    colorScheme: 'light',
    ...(dev === 'W' ? { storageState: process.env.ADMIN_STATE } : {}),
    recordVideo: { dir, size: { width: viewport.width * dsf, height: viewport.height * dsf } },
  })
  if (process.env.VIDEO_API_REWRITE) {
    // Đợt 21: image web demo build trỏ API :5080 (dev) → chuyển sang API demo (vd. 5080=5081).
    const [from, to] = process.env.VIDEO_API_REWRITE.split('=')
    await context.route(new RegExp(`^http://localhost:${from}/`), async (route) => {
      const res = await route.fetch({ url: route.request().url().replace(`localhost:${from}`, `localhost:${to}`) })
      await route.fulfill({ response: res })
    })
  }
  const page = await context.newPage()
  web[dev] = { context, page, t0: now(), dsf }
  await page.goto(`${WEB}/`, { waitUntil: 'domcontentloaded' }).catch(() => {})
  return web[dev]
}

async function closeWeb(dev) {
  const w = web[dev]
  if (!w) return null
  const video = w.page.video()
  // Refresh token xoay vòng: lưu lại phiên mới cho lần quay sau.
  if (dev === 'W' && process.env.ADMIN_STATE) await w.context.storageState({ path: process.env.ADMIN_STATE }).catch(() => {})
  await w.context.close()
  const file = await video.path()
  web[dev] = null
  return { file, t0: w.t0, dsf: w.dsf }
}

async function webRect(dev, locator) {
  const w = web[dev]
  await locator.first().scrollIntoViewIfNeeded().catch(() => {})
  const b = await locator.first().boundingBox()
  if (!b) return null
  return { x: Math.round(b.x * w.dsf), y: Math.round(b.y * w.dsf), w: Math.round(b.width * w.dsf), h: Math.round(b.height * w.dsf) }
}

/** Bộ chọn đặt tên cho trang khách/trình chiếu (dùng ở `show`/`tap`). */
function webTarget(dev, name) {
  const p = web[dev].page
  switch (name) {
    case 'join':
      return p.getByRole('button', { name: 'Vào lớp' })
    case 'answer0':
      return p.locator('ol li button, ol li [role=button]').first()
    case 'qnaSend':
      return p.getByRole('button', { name: /Gửi/ })
    case 'poll1':
      return p.getByRole('radio').first()
    case 'chart':
      return p.locator('section:has(svg[role=img])').first()
    case 'firstRow':
      return p.locator('main a[href*="/quan-tri/gia-su/"], table tbody tr').first()
    default:
      return p.getByText(name, { exact: false })
  }
}

async function typeSlow(locator, text) {
  await locator.click()
  await locator.pressSequentially(text, { delay: 90 })
}

async function webOp(cmd) {
  const dev = cmd.dev
  const w = web[dev]
  const p = w?.page
  const t0 = now()
  const res = { ok: true, sentAt: t0 }
  switch (cmd.op) {
    case 'goto':
      await p.goto(`${WEB}${cmd.path}`, { waitUntil: 'networkidle' }).catch(() => {})
      if (new URL(p.url()).pathname.startsWith('/dang-nhap')) throw new Error('phiên quản trị hết hạn: chạy lại admin-login.mjs (không quay màn đăng nhập)')
      break
    case 'openPresenter':
      await p.goto(state.invite.presentUrl, { waitUntil: 'networkidle' })
      break
    case 'openGuest':
      await p.goto(state.invite.joinUrl, { waitUntil: 'networkidle' })
      break
    case 'typeName':
      await typeSlow(p.getByLabel('Tên của bạn'), cmd.text)
      break
    case 'typeQuestion':
      await typeSlow(p.locator('textarea, input[type=text]').last(), cmd.text)
      break
    case 'openQna':
      await p.getByText(/Hỏi đáp/).first().scrollIntoViewIfNeeded().catch(() => {})
      break
    case 'likeFirst': {
      const like = p.getByRole('button', { name: /thích|tim|lượt/i }).first()
      res.actHost = now()
      await like.click().catch(() => {})
      break
    }
    case 'waitText':
      await p.getByText(cmd.text, { exact: false }).first().waitFor({ timeout: (cmd.timeout ?? 30) * 1000 })
      break
    case 'waitPoll':
      await p.getByRole('radio').first().waitFor({ timeout: (cmd.timeout ?? 30) * 1000 })
      break
    case 'locate':
      res.rect = await webRect(dev, webTarget(dev, cmd.target))
      break
    case 'tap': {
      const loc = webTarget(dev, cmd.target)
      res.rect = await webRect(dev, loc)
      res.actHost = now()
      await loc.first().click()
      break
    }
    case 'idle':
      await sleep(cmd.ms ?? 500)
      break
    case 'eval':
      res.value = await p.evaluate(cmd.js)
      break
    case 'texts':
      res.texts = (await p.locator('body').innerText()).split('\n').filter(Boolean).slice(0, 80)
      break
    default:
      throw new Error(`lệnh web lạ: ${cmd.op}`)
  }
  res.doneAt = now()
  return res
}

// ───────────────────────────── Lệnh ghép (macro) ─────────────────────────────

const tx = (value, extra = {}) => ({ by: 'text', value, ...extra })
const tip = (value, extra = {}) => ({ by: 'tooltip', value, ...extra })

async function agentOp(cmd) {
  const r = await agents[cmd.dev].send(cmd)
  if (!r.ok) {
    const e = new Error(`[${cmd.dev}] ${cmd.op} hỏng: ${r.error}\n  màn: ${(r.texts ?? []).slice(0, 40).join(' | ')}`)
    e.result = r
    throw e
  }
  return r
}

const macros = {
  async ensureFreeSlot(dev) {
    for (let i = 0; i < 4; i++) {
      const r = await agentOp({ dev, op: 'exists', target: { by: 'semRegex', value: 'còn trống$' } })
      if (r.exists) return {}
      await agentOp({ dev, op: 'tap', target: tip('Tuần sau') })
      await agentOp({ dev, op: 'idle', ms: 1500 })
    }
    return {}
  },
  async tapUntilGone(dev, cmd) {
    for (let i = 0; i < 12; i++) {
      const r = await agentOp({ dev, op: 'exists', target: cmd.target })
      if (!r.exists) return {}
      await agentOp({ dev, op: 'tap', target: cmd.target })
      await agentOp({ dev, op: 'idle', ms: cmd.ms ?? 1100 })
    }
    return {}
  },
  async home(dev) {
    // Màn kết quả thanh toán không có nút quay lại, chỉ có "Xem lịch học".
    const paid = await agentOp({ dev, op: 'exists', target: { by: 'text', value: 'Xem lịch học' } })
    if (paid.exists) await agentOp({ dev, op: 'tap', target: { by: 'text', value: 'Xem lịch học' } })
    await agentOp({ dev, op: 'toShell' })
    // Tab đầu: học viên "Khám phá", gia sư "Tổng quan".
    const tutor = (await agentOp({ dev, op: 'exists', target: { by: 'text', value: 'Tổng quan' } })).exists
    await agentOp({ dev, op: 'tab', label: tutor ? 'Tổng quan' : 'Khám phá' })
    // Kéo từng đoạn ngắn, dừng khi thấy lời chào (kéo dài gây quán tính, chạm kế tiếp bị nuốt).
    for (let i = 0; i < 10; i++) {
      const r = await agentOp({ dev, op: 'exists', target: { by: 'textContains', value: 'Chào' } })
      if (r.exists) break
      await agentOp({ dev, op: 'scroll', dy: 900 })
    }
    return agentOp({ dev, op: 'idle', ms: 700 })
  },
  async webTap(dev, cmd) {
    // Nút trong WebView (cổng thanh toán giả lập): Flutter không thấy, dò qua cây trợ năng của Android.
    const display = dev === 'A' ? 0 : DISPLAYS[dev]
    const deadline = now() + (cmd.timeout ?? 30)
    while (now() < deadline) {
      // uiautomator chỉ dump cửa sổ đang focus: chạm một chỗ trống (nền trắng dưới các nút) cho màn này focus.
      await adbAsync(dev, 'shell', 'input', '-d', String(display), 'tap', '540', String(cmd.focusY ?? 1900))
      await sleep(600)
      await adbAsync(dev, 'shell', 'uiautomator', 'dump', '/data/local/tmp/ui.xml')
      const xml = await adbAsync(dev, 'shell', 'cat', '/data/local/tmp/ui.xml')
      const esc = cmd.text.replace(/[.*+?^${}()|[\]\\]/g, (c) => '\\' + c)
      const m = xml.match(new RegExp(`(?:text|content-desc)="${esc}"[^>]*?bounds="\\[(\\d+),(\\d+)\\]\\[(\\d+),(\\d+)\\]"`))
      if (m) {
        const [x1, y1, x2, y2] = m.slice(1).map(Number)
        const at = now()
        await adbAsync(dev, 'shell', 'input', '-d', String(display), 'tap', String((x1 + x2) >> 1), String((y1 + y2) >> 1))
        return { rect: { x: x1, y: y1, w: x2 - x1, h: y2 - y1 }, actHost: at }
      }
      await sleep(1500)
    }
    throw new Error(`[${dev}] webTap: không thấy "${cmd.text}"`)
  },
  async tapIf(dev, cmd) {
    // Chạm nếu có (vd. hộp đồng ý chỉ hiện lần đầu); không có thì bỏ qua.
    const r = await agentOp({ dev, op: 'exists', target: cmd.target })
    if (r.exists) return agentOp({ dev, op: 'tap', target: cmd.target })
    return { ok: true, skipped: true }
  },
  async recCut(dev) {
    // Màn giải lao bật luồng báo thức (đánh thức màn hình): screenrecord trong máy ngừng nhận khung từ lúc đó.
    // Cắt sang đoạn quay mới thì khung chạy lại.
    activeRecs[dev]?.cut?.() // GrpcRecorder không cần cắt
    return agentOp({ dev, op: 'idle', ms: 1200 })
  },
  async toLobby(dev, cmd) {
    // Vào sảnh chờ (chưa vào lớp), tắt camera — làm trước khi quay, không lên hình.
    const tap = (target, extra = {}) => agentOp({ dev, op: 'tap', target, ...extra })
    await macros.home(dev)
    if (cmd.group) {
      await agentOp({ dev, op: 'tab', label: 'Tài khoản' })
      await tap({ by: 'text', value: 'Lớp học nhóm' }, { scroll: true })
      if (dev === 'A') await tap({ by: 'text', value: 'Lớp của tôi' })
      await tap({ by: 'buttonText', value: 'Vào lớp' }, { timeout: 30 })
    } else if (dev === 'B') {
      await agentOp({ dev, op: 'tab', label: 'Tổng quan' })
      await tap({ by: 'buttonText', value: 'Vào lớp' }, { scroll: true, timeout: 30 })
    } else {
      await agentOp({ dev, op: 'tab', label: 'Lịch học' })
      await tap({ by: 'buttonText', value: 'Vào lớp' }, { timeout: 30 })
    }
    await agentOp({ dev, op: 'wait', any: [{ by: 'tooltip', value: 'Tắt camera' }], timeout: 60 })
    await tap({ by: 'tooltip', value: 'Tắt camera' })
    return agentOp({ dev, op: 'idle', ms: 800 })
  },
  async warmModel(dev, cmd) {
    // Nạp sẵn model vào VRAM (như demo-preflight): GPU 4 GB không giữ được cả 7B lẫn 3B, đổi model giữa chừng
    // dưới áp lực RAM mất 60–70 s và làm app gia sư hết 150 s chờ. Chỉ nạp, không sinh chữ (prompt rỗng).
    const t0 = now()
    const r = await fetch('http://localhost:11434/api/generate', {
      method: 'POST',
      body: JSON.stringify({ model: cmd.model, prompt: '', keep_alive: '30m' }),
    })
    await r.text()
    log(`  nạp ${cmd.model}: ${(now() - t0).toFixed(1)} s`)
    return agentOp({ dev, op: 'idle', ms: 200 })
  },
  async ensureInClass(dev, cmd = {}) {
    // Đã ở phòng học (thấy tab Bảng trắng) thì thôi; chưa thì vào sảnh (tắt camera) rồi bấm Vào lớp. Làm trước khi quay.
    if ((await agentOp({ dev, op: 'exists', target: { by: 'text', value: 'Bảng trắng' } })).exists) return { ok: true }
    await macros.toLobby(dev, cmd)
    await agentOp({ dev, op: 'tap', target: { by: 'buttonText', value: 'Vào lớp', last: true } })
    return agentOp({ dev, op: 'wait', any: [{ by: 'text', value: 'Bảng trắng' }], timeout: 60 })
  },
  async waitQuiz(dev, cmd) {
    // Đợt 21: 3B soạn kiểm tra nhanh hỏng khoảng 1/4 số lượt ("Chưa soạn được câu hỏi"). Gia sư bấm Thử lại như người dùng
    // thật; đoạn chờ này được tua khi dựng và nhãn ghi tổng thời gian thật (gồm cả các lần thử lại).
    for (let i = 0; i < (cmd.tries ?? 4); i++) {
      const r = await agentOp({ dev, op: 'wait', any: [{ by: 'textContains', value: 'Câu 1/' }, tx('Thử lại')], timeout: cmd.timeout ?? 300 })
      if ((await agentOp({ dev, op: 'exists', target: { by: 'textContains', value: 'Câu 1/' } })).exists) return r
      log(`  kiểm tra nhanh: AI chưa soạn được, bấm Thử lại (lần ${i + 1})`)
      await agentOp({ dev, op: 'tap', target: tx('Thử lại') })
    }
    throw new Error('kiểm tra nhanh: hết số lần thử lại')
  },
  async stopBreak(dev) {
    // Tắt đồng hồ giải lao (chu kỳ 1/1 cứ lặp, sẽ che cảnh sau) — làm trước khi quay.
    await agentOp({ dev, op: 'tap', target: tip('Công cụ lớp') })
    await agentOp({ dev, op: 'tap', target: tx('Đồng hồ giải lao') })
    const r = await agentOp({ dev, op: 'exists', target: tx('Dừng đồng hồ') })
    if (r.exists) await agentOp({ dev, op: 'tap', target: tx('Dừng đồng hồ'), scroll: true })
    await agentOp({ dev, op: 'idle', ms: 800 })
    if ((await agentOp({ dev, op: 'exists', target: tx('Chu kỳ gợi ý') })).exists) await agentOp({ dev, op: 'back' })
    return agentOp({ dev, op: 'idle', ms: 600 })
  },
  async openPoll(dev) {
    const field = (index) => ({ by: 'type', value: 'TextField', inSheet: true, index })
    await agentOp({ dev, op: 'tap', target: tip('Công cụ lớp') })
    await agentOp({ dev, op: 'tap', target: tx('Bình chọn nhanh') })
    await agentOp({ dev, op: 'type', target: field(0), text: 'x² + 2x + 1 = 0 có mấy nghiệm?', charMs: 45 })
    await agentOp({ dev, op: 'type', target: field(1), text: 'Một nghiệm kép', charMs: 45 })
    await agentOp({ dev, op: 'type', target: field(2), text: 'Hai nghiệm', charMs: 45 })
    return agentOp({ dev, op: 'tap', target: tx('Mở bình chọn'), scroll: true })
  },
  async closePoll(dev) {
    await agentOp({ dev, op: 'tap', target: tx('Đóng bình chọn'), scroll: true })
    return agentOp({ dev, op: 'idle', ms: 800 })
  },
  async showWidget(dev) {
    // Widget đã ghim sẵn trước khi quay (hộp xác nhận của launcher là tiếng Anh): về màn hình chính rồi quay lại app.
    // Ghim bằng tay một lần sau mỗi lần bật máy ảo: giữ nền màn hình chính → Widgets → "Gia Sư Việt" của app học viên.
    await adbAsync(dev, 'shell', 'input', '-d', '0', 'keyevent', 'KEYCODE_HOME')
    await sleep(Number(5000))
    await adbAsync(dev, 'shell', 'am', 'start', '--display', '0', '-n', `${PACKAGES[dev]}/vn.edu.tutorplatform.MainActivity`)
    return {}
  },
  async closeQuiz(dev) {
    const r = await agentOp({ dev, op: 'exists', target: tx('Quay lại lớp') })
    if (r.exists) await agentOp({ dev, op: 'tap', target: tx('Quay lại lớp') })
    return {}
  },
  async readInvite(dev) {
    const r = await agentOp({ dev, op: 'dump' })
    const texts = r.texts ?? []
    const present = texts.find((s) => s.includes('/trinh-chieu/'))
    const codeText = texts.find((s) => /^\d{3} \d{3}$/.test(s.trim()))
    if (!present || !codeText) throw new Error(`không đọc được thẻ mời: ${texts.join(' | ')}`)
    const code = codeText.replace(/\s/g, '')
    state.invite = { code, presentUrl: present.trim(), joinUrl: `${WEB}/khach/${code}` }
    log('lời mời', code)
    return {}
  },
}

async function exec(cmd) {
  if (!cmd) return null
  if (cmd.dev === 'G' || cmd.dev === 'P' || cmd.dev === 'W') return webOp(cmd)
  if (macros[cmd.op]) return macros[cmd.op](cmd.dev, cmd)
  return agentOp(cmd)
}

/** Chạy danh sách lệnh: tuần tự trong từng thiết bị, song song giữa các thiết bị. */
async function execAll(cmds = []) {
  const byDev = new Map()
  for (const c of cmds) {
    if (!byDev.has(c.dev)) byDev.set(c.dev, [])
    byDev.get(c.dev).push(c)
  }
  const results = []
  await Promise.all(
    [...byDev.values()].map(async (list) => {
      for (const c of list) {
        const r = await exec(c)
        if (r && typeof r === 'object') r.dev ??= c.dev
        results.push(r)
      }
    }),
  )
  return results
}

// ───────────────────────────── Quay màn hình máy ảo ─────────────────────────────

/**
 * `screenrecord --display-id` cần id màn hình VẬT LÝ (SurfaceFlinger), không phải id logic của Android: màn chính lấy
 * từ `dumpsys SurfaceFlinger --display-id`, màn phụ của máy ảo cũng vậy (dòng thứ hai).
 */
function physicalDisplayId(dev) {
  const outText = adbSync(dev, 'shell', 'dumpsys SurfaceFlinger --display-id')
  // Màn 0 = HWC display 0; màn gia sư = "Emulator 2D Display" (không lấy màn ảo "ScreenRecorder" của lần quay khác).
  const lines = outText.split(/\r?\n/)
  const pick = (re) => lines.find((l) => re.test(l))?.match(/Display (\d+)/)?.[1]
  return dev === 'A' ? pick(/HWC display 0/) : pick(/Emulator 2D Display/)
}

/** Bộ quay đang chạy theo máy, để macro `recCut` cắt sang đoạn mới. */
let activeRecs = {}

class Recorder {
  constructor(dev, sceneId) {
    this.dev = dev
    this.sceneId = sceneId
    this.chunks = []
    this.stopped = false
    this.dir = join(out, 'rec', sceneId, dev)
    this.displayId = physicalDisplayId(dev)
    rmSync(this.dir, { recursive: true, force: true })
    mkdirSync(this.dir, { recursive: true })
    // Dọn screenrecord mồ côi (đạo diễn bị khởi động lại giữa cảnh) trước khi quay.
    try {
      adbSync(dev, 'shell', `pkill -f "screenrecord.*-${dev}-" ; true`)
    } catch {}
    adbSync(dev, 'shell', `rm -f /sdcard/vid/*-${dev}-*.mp4; mkdir -p /sdcard/vid`)
  }

  start() {
    this.loop = (async () => {
      for (let n = 1; !this.stopped; n++) {
        const remote = `/sdcard/vid/${this.sceneId}-${this.dev}-${n}.mp4`
        const chunk = { remote, t0: now() }
        this.chunks.push(chunk)
        await new Promise((resolve) => {
          const p = spawn(adb, adbArgs(this.dev, 'shell', 'screenrecord', '--verbose', '--display-id', String(this.displayId), '--time-limit', '175', '--bit-rate', '8000000', remote), {
            stdio: ['ignore', 'pipe', 'pipe'],
          })
          let first = true
          p.stdout.on('data', (d) => {
            // Mốc chính xác hơn: lúc bộ mã hoá đã chạy.
            if (first && String(d).includes('Configuring recorder')) {
              chunk.t0 = now()
              first = false
            }
          })
          this.proc = p
          p.on('exit', resolve)
        })
        chunk.t1 = now()
      }
    })()
  }

  /** Kết thúc đoạn đang quay; vòng lặp mở ngay đoạn mới. */
  cut() {
    try {
      adbSync(this.dev, 'shell', `pkill -INT -f "screenrecord.*-${this.dev}-"`)
    } catch {
      /* đã dừng */
    }
  }

  async stop() {
    this.stopped = true
    try {
      this.proc?.kill('SIGINT')
      adbSync(this.dev, 'shell', `pkill -INT -f "screenrecord.*-${this.dev}-"`)
    } catch {
      /* đã dừng */
    }
    await this.loop
    await sleep(1500)
    for (const c of this.chunks) {
      c.file = join(this.dir, c.remote.split('/').pop())
      try {
        execFileSync(adb, adbArgs(this.dev, 'pull', c.remote, c.file), { stdio: 'ignore' })
      } catch {
        log(`  ! không kéo được ${c.remote} (máy ${this.dev}) — screenrecord không ghi được màn này`)
        c.file = null
      }
    }
    return this.chunks.filter((c) => c.file).map(({ file, t0, t1 }) => ({ file, t0, t1 }))
  }
}

/**
 * Màn gia sư (màn ảo của máy ảo) không quay được bằng screenrecord trong máy ("Invalid physical display ID"):
 * dùng bộ quay của chính máy ảo qua cổng console (`adb emu screenrecord --display 1`), ghi thẳng .webm ra máy tính.
 * Quay 720×1600 (đủ cho khung điện thoại cao 800 px): ở 1080×2400 máy ảo mã hoá VP8 quá nặng, cả hệ thống chậm hẳn.
 */
class EmuRecorder {
  constructor(dev, sceneId) {
    this.dev = dev
    this.sceneId = sceneId
    this.chunks = []
    this.stopped = false
    this.dir = join(out, 'rec', sceneId, dev)
    rmSync(this.dir, { recursive: true, force: true })
    mkdirSync(this.dir, { recursive: true })
    try {
      adbSync(dev, 'emu', 'screenrecord', 'stop')
    } catch {}
  }

  start() {
    this.loop = (async () => {
      for (let n = 1; !this.stopped; n++) {
        const file = join(this.dir, `${this.sceneId}-${this.dev}-${n}.webm`)
        adbSync(this.dev, 'emu', 'screenrecord', 'start', '--display', '1', '--size', '720x1600', '--time-limit', '178', '--bit-rate', '4000000', file)
        const chunk = { file, t0: now() }
        this.chunks.push(chunk)
        const until = Date.now() + 175_000
        while (!this.stopped && Date.now() < until) await sleep(250)
        adbSync(this.dev, 'emu', 'screenrecord', 'stop')
        chunk.t1 = now()
        await sleep(1500) // chờ máy ảo đóng tệp
      }
    })()
  }

  async stop() {
    this.stopped = true
    await this.loop
    for (let i = 0; i < 20 && this.chunks.some((c) => !existsSync(c.file)); i++) await sleep(500)
    const ok = this.chunks.filter((c) => existsSync(c.file))
    if (ok.length < this.chunks.length) log(`  ! máy ${this.dev}: thiếu ${this.chunks.length - ok.length} đoạn quay`)
    return ok.map(({ file, t0, t1 }) => ({ file, t0, t1 }))
  }
}

/**
 * Quay qua gRPC của máy ảo (streamScreenshot): được cả màn ảo của gia sư lẫn màn 0, cùng lúc, không giới hạn 3 phút.
 * screenrecord trong máy hỏng ở đợt quay này: màn ảo báo "Invalid physical display ID", còn màn 0 ngừng nhận khung
 * từ lúc hiện màn giải lao (máy ảo thiếu RAM, đang swap). Máy ảo chỉ gửi khung khi hình đổi; một đồng hồ 30 fps
 * ghi khung mới nhất vào ffmpeg (x264) trên máy tính.
 */
const GRPC_DISPLAY = { A: 0, B: 1 }
const GRPC_SIZE = [720, 1600]
let grpcConn = null
class GrpcRecorder {
  constructor(dev, sceneId) {
    this.dev = dev
    this.sceneId = sceneId
    this.dir = join(out, 'rec', sceneId, dev)
    rmSync(this.dir, { recursive: true, force: true })
    mkdirSync(this.dir, { recursive: true })
    this.file = join(this.dir, `${sceneId}-${dev}-1.mp4`)
    this.frames = 0
  }

  async start() {
    if (!grpcConn) {
      const { connect } = await import('./emu-grpc.mjs')
      grpcConn = connect()
      await grpcConn.ready()
    }
    const [w, h] = GRPC_SIZE
    this.ff = spawn(process.env.FFMPEG ?? 'ffmpeg', [
      '-hide_banner', '-loglevel', 'error', '-y',
      '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${w}x${h}`, '-framerate', '30', '-i', '-',
      '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '16', '-pix_fmt', 'yuv420p', this.file,
    ], { stdio: ['pipe', 'ignore', 'pipe'] })
    this.ff.stderr.on('data', (d) => log(`  ffmpeg ${this.dev}: ${String(d).trim()}`))
    this.ff.stdin.on('error', (e) => log(`  ! ffmpeg ${this.dev} ống ghi: ${e.message}`))
    this.ff.on('exit', (code) => code && log(`  ! ffmpeg ${this.dev} thoát mã ${code}`))
    this.done = new Promise((r) => this.ff.on('exit', r))
    this.call = grpcConn.client.streamScreenshot({ format: 'RGB888', width: w, height: h, display: GRPC_DISPLAY[this.dev] }, grpcConn.meta())
    this.call.on('data', (img) => {
      if (img.image?.length === w * h * 3) this.last = img.image
    })
    this.call.on('error', (e) => {
      if (e.code !== 1) log(`  ! gRPC máy ${this.dev}: ${e.details}`)
    })
    // Đồng hồ ghi: mốc t0 là lúc ghi khung đầu tiên; mỗi tick ghi đủ số khung theo thời gian thật (bù khi trễ).
    await new Promise((resolve) => {
      this.timer = setInterval(() => {
        if (!this.last) return
        if (this.t0 == null) {
          this.t0 = now()
          resolve()
        }
        const want = Math.floor((now() - this.t0) * 30) + 1
        // Ống tới ffmpeg đang ứ (> 64 MB) thì chờ tick sau; số khung vẫn bù theo thời gian thật.
        if (this.ff.stdin.writableLength > 64 << 20) return
        while (this.frames < want && this.ff.stdin.writableLength <= 64 << 20) {
          this.ff.stdin.write(this.last)
          this.frames++
        }
      }, 1000 / 60)
      setTimeout(resolve, 8000)
    })
    if (this.t0 == null) throw new Error(`máy ${this.dev}: gRPC không gửi khung nào trong 8 s`)
  }

  async stop() {
    clearInterval(this.timer)
    this.call?.cancel()
    this.ff.stdin.end()
    await this.done
    return [{ file: this.file, t0: this.t0, t1: this.t0 + this.frames / 30 }]
  }
}

// ───────────────────────────── Quay một cảnh ─────────────────────────────

async function recordScene(id) {
  // Nạp lại mỗi lần để sửa kịch bản không cần khởi động lại đạo diễn.
  const { scenes } = await import(`./scenes.mjs?t=${Date.now()}`)
  const scene = scenes.find((s) => s.id === id)
  if (!scene) throw new Error(`không có cảnh ${id}`)
  log('▶ cảnh', id)
  await execAll(scene.setup)
  const phones = (scene.devices ?? []).filter((d) => d === 'A' || d === 'B')
  const recs = phones.map((d) => new GrpcRecorder(d, id))
  // Máy ảo gửi ngay một khung lúc mở luồng, sau đó chỉ khi hình đổi.
  await Promise.all(recs.map((r) => r.start()))
  activeRecs = Object.fromEntries(recs.map((r) => [r.dev, r]))
  for (const d of (scene.devices ?? []).filter((x) => x === 'G' || x === 'P' || x === 'W')) await openWeb(d, id)
  await sleep(2500)
  const timeline = { scene: id, start: now(), beats: [] }

  try {
    for (const [i, beat0] of scene.beats.entries()) {
      let beat = beat0
      const b = { i, say: beat.say ?? '', waits: [], highlights: [] }
      timeline.beats.push(b)
      if (beat.pre) {
        const w0 = now()
        await execAll(beat.pre)
        const w1 = now()
        if (w1 - w0 > 3) b.waits.push({ from: w0, to: w1, label: beat.wait ?? '' })
      }
      // `choose`: chọn câu đúng với màn hình lúc này (vd. đáp án đã kiểm / chưa kiểm).
      if (beat0.choose) {
        for (const [k, v] of beat0.choose.entries()) {
          const ok = !v.if || (await agentOp({ dev: v.if.dev, op: 'exists', target: v.if.target })).exists
          if (!ok) continue
          beat = { ...beat0, ...v }
          b.variant = k
          b.say = v.say
          log(`  nhịp ${i}: chọn phương án ${k}`)
          break
        }
      }
      b.start = now()
      if (beat.caption) b.caption = beat.caption
      if (beat.note) b.note = beat.note
      if (beat.audioAtTap) b.audioAtTap = true
      if (beat.unblur) b.unblur = true
      if (beat.blur) {
        const r = await exec(beat.blur)
        if (r?.rect) b.blur = { dev: beat.blur.dev, rect: r.rect }
      }
      // Có cả run và show: run là thao tác trong lúc đọc câu, show khoanh kết quả của run.
      // Chỉ có show: khoanh trước rồi mới đọc, bấm (tap) sau khi câu đọc xong.
      let showRes = null
      const doShow = async () => {
        if (!beat.show) return
        showRes = await exec(beat.run ? { timeout: 60, ...beat.show } : beat.show)
        if (showRes?.rect) b.highlights.push({ dev: beat.show.dev, rect: showRes.rect, from: now() })
      }
      if (!beat.run) await doShow()
      b.speechStart = now()
      const audioKey = beat.audio ? `media/${beat.audio}` : b.variant != null ? `${id}/${i}#${b.variant}` : `${id}/${i}`
      if (beat.audio) b.audio = beat.audio
      const dur = durations[audioKey] ?? 0
      b.speechDur = dur
      const runRes = await execAll(beat.run)
      if (beat.run) await doShow()
      const left = b.speechStart + dur + 0.3 - now()
      if (left > 0) await sleep(left * 1000)
      for (const r of runRes) if (r?.actHost && r?.rect) b.highlights.push({ dev: r.dev, rect: r.rect, from: r.actHost - 0.2, to: r.actHost + 0.8, kind: 'tap' })
      b.speechEnd = b.speechStart + dur
      if (beat.tap) {
        const tapCmd = beat.tap === true ? { ...beat.show, op: 'tap' } : beat.tap
        const r = await exec(tapCmd)
        b.tapAt = r?.actHost ?? now()
        b.tapDev = tapCmd.dev
        b.tapRect = r?.rect ?? showRes?.rect
      }
      for (const h of b.highlights) h.to ??= (b.tapAt ?? b.speechEnd) + 0.5
      if (beat.then) await execAll(beat.then)
      await sleep((beat.hold ?? 0.7) * 1000)
      b.end = now()
      log(`  nhịp ${i} xong (${(b.end - b.start).toFixed(1)} s)`)
    }
  } finally {
    timeline.end = now()
    timeline.devices = {}
    for (const r of recs) timeline.devices[r.dev] = { chunks: await r.stop() }
    for (const d of ['G', 'P', 'W']) {
      const w = await closeWeb(d)
      if (w) timeline.devices[d] = { chunks: [{ file: w.file, t0: w.t0 }], dsf: w.dsf }
    }
    mkdirSync(join(out, 'timeline'), { recursive: true })
    writeFileSync(join(out, 'timeline', `${id}.json`), JSON.stringify(timeline, null, 2))
    log('■ cảnh', id, 'xong')
  }
  return timeline
}

// ───────────────────────────── Máy chủ điều khiển ─────────────────────────────

try {
  adbSync('A', 'reverse', 'tcp:7777', 'tcp:7777')
  log(`máy ảo ${SERIAL}: adb reverse 7777`)
} catch {
  log(`máy ảo ${SERIAL} chưa có`)
}

let busy = null
createServer((req, res) => {
  let body = ''
  req.on('data', (c) => (body += c))
  req.on('end', async () => {
    res.setHeader('content-type', 'application/json; charset=utf-8')
    try {
      if (req.url === '/status') {
        return res.end(
          JSON.stringify({ busy, agents: Object.fromEntries(Object.entries(agents).map(([k, a]) => [k, now() - a.lastSeen])) }),
        )
      }
      const cmd = body ? JSON.parse(body) : {}
      if (req.url === '/run') return res.end(JSON.stringify(await exec(cmd)))
      if (req.url === '/scene') {
        busy = cmd.id
        try {
          const tl = await recordScene(cmd.id)
          return res.end(JSON.stringify({ ok: true, beats: tl.beats.length }))
        } finally {
          busy = null
        }
      }
      if (req.url === '/invite') return res.end(JSON.stringify(state.invite))
      res.statusCode = 404
      res.end('{}')
    } catch (e) {
      res.statusCode = 500
      res.end(JSON.stringify({ ok: false, error: String(e.message ?? e) }))
    }
  })
}).listen(7700, '127.0.0.1', () => log('đạo diễn sẵn sàng: http://127.0.0.1:7700'))

process.on('unhandledRejection', (e) => log('lỗi:', e))
export { execFile, existsSync }
