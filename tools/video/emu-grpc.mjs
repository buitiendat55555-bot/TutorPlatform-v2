// Đợt 19 — nối gRPC của máy ảo Android (cổng trong tệp khám phá avd/running/pid_*.ini) để lấy luồng khung hình
// của từng màn (streamScreenshot). Dùng vì screenrecord trong máy không quay được màn ảo của gia sư, còn bộ quay
// console của máy ảo chỉ quay một màn mỗi lúc.
//
// Xác thực: giống Android Studio — tạo khoá ES256, ghi khoá công khai (JWK) vào thư mục jwks của máy ảo đang chạy,
// ký JWT iss=android-studio. Khoá chỉ sống trong tiến trình này; tệp JWK công khai bị xoá khi đóng.
import { createSign, generateKeyPairSync, randomUUID } from 'node:crypto'
import { readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { createRequire } from 'node:module'
import { join } from 'node:path'

const require = createRequire(import.meta.url)
const grpc = require('@grpc/grpc-js')
const protoLoader = require('@grpc/proto-loader')

const sdk = process.env.ANDROID_SDK_ROOT ?? join(process.env.LOCALAPPDATA, 'Android', 'Sdk')

/** Đọc tệp khám phá của máy ảo theo cổng console (5554). */
export function discover(serialPort = 5554) {
  const dir = join(process.env.LOCALAPPDATA, 'Temp', 'avd', 'running')
  for (const f of readdirSync(dir).filter((x) => /^pid_\d+\.ini$/.test(x))) {
    const kv = Object.fromEntries(
      readFileSync(join(dir, f), 'utf8')
        .split(/\r?\n/)
        .map((l) => l.split('='))
        .filter((p) => p.length >= 2)
        .map(([k, ...v]) => [k.trim(), v.join('=').trim()]),
    )
    const pid = Number(f.match(/\d+/)[0])
    let alive = true
    try {
      process.kill(pid, 0)
    } catch {
      alive = false
    }
    if (alive && Number(kv['port.serial']) === serialPort) return kv
  }
  throw new Error(`không thấy máy ảo cổng ${serialPort}`)
}

const b64u = (b) => Buffer.from(b).toString('base64url')

export function connect(serialPort = 5554) {
  const info = discover(serialPort)
  const kid = randomUUID()
  const { privateKey, publicKey } = generateKeyPairSync('ec', { namedCurve: 'P-256' })
  const jwk = { ...publicKey.export({ format: 'jwk' }), kid, alg: 'ES256', use: 'sig' }
  // Máy ảo chạy với -grpc <cổng> không kèm jwks: không cần token (chỉ nghe 127.0.0.1).
  const jwkFile = info['grpc.jwks'] ? join(info['grpc.jwks'], `${kid}.jwk`) : null
  // Máy ảo gộp mọi *.jwk (dạng JWK set) trong thư mục vào active.jwk; chỉ nhận token khi khoá đã có trong đó.
  if (jwkFile) writeFileSync(jwkFile, JSON.stringify({ keys: [jwk] }))
  const activeFile = info['grpc.jwk_active']

  const token = () => {
    const now = Math.floor(Date.now() / 1000)
    const head = b64u(JSON.stringify({ alg: 'ES256', kid }))
    const body = b64u(JSON.stringify({ iss: 'android-studio', aud: ['android.emulation.control.EmulatorController'], iat: now, exp: now + 3600 }))
    const s = createSign('SHA256')
    s.update(`${head}.${body}`)
    const sig = s.sign({ key: privateKey, dsaEncoding: 'ieee-p1363' })
    return `${head}.${body}.${b64u(sig)}`
  }

  const def = protoLoader.loadSync('emulator_controller.proto', {
    includeDirs: [join(sdk, 'emulator', 'lib')],
    keepCase: true,
    longs: Number,
    enums: String,
    defaults: true,
  })
  const pkg = grpc.loadPackageDefinition(def).android.emulation.control
  const client = new pkg.EmulatorController(`127.0.0.1:${info['grpc.port']}`, grpc.credentials.createInsecure(), {
    'grpc.max_receive_message_length': 64 * 1024 * 1024,
  })
  const meta = () => {
    const m = new grpc.Metadata()
    if (jwkFile) m.set('authorization', `Bearer ${token()}`)
    return m
  }
  /** Chờ máy ảo nạp khoá (tối đa 15 s). */
  const ready = async () => {
    if (!jwkFile || !activeFile) return
    for (let i = 0; i < 60; i++) {
      try {
        if (readFileSync(activeFile, 'utf8').includes(kid)) return
      } catch {}
      await new Promise((r) => setTimeout(r, 250))
    }
    throw new Error('máy ảo chưa nạp khoá JWK sau 15 s')
  }
  return {
    client,
    meta,
    ready,
    close() {
      client.close()
      if (jwkFile) rmSync(jwkFile, { force: true })
    },
  }
}

// Thử nhanh: node emu-grpc.mjs [display] [giây]
if (process.argv[1]?.endsWith('emu-grpc.mjs')) {
  const display = Number(process.argv[2] ?? 0)
  const secs = Number(process.argv[3] ?? 4)
  // Máy ảo cần vài trăm ms để thấy tệp JWK mới.
  const c = connect()
  await c.ready()
  let n = 0
  let w = 0
  const call = c.client.streamScreenshot({ format: 'RGB888', width: 540, height: 1200, display }, c.meta())
  call.on('data', (img) => {
    n++
    w = `${img.format?.width}x${img.format?.height} ${img.image.length}B`
  })
  call.on('error', (e) => {
    if (e.code !== grpc.status.CANCELLED) console.error('lỗi', e.code, e.details)
  })
  await new Promise((r) => setTimeout(r, secs * 1000))
  call.cancel()
  console.log(`màn ${display}: ${n} khung trong ${secs} s (${w})`)
  c.close()
}
