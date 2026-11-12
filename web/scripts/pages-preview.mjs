// Máy chủ xem trước mô phỏng Cloudflare Pages cho E2E kiểm CSP (GĐ8 Task 6):
//   - phục vụ tệp tĩnh trong dist/, áp header theo dist/_headers (cú pháp Pages: mẫu đường dẫn có
//     `*` / `:placeholder`, nhiều quy tắc khớp thì gộp, header trùng nối bằng ", ");
//   - SPA mặc định của Pages: đường dẫn không khớp tệp ⇒ trả index.html (200).
// Không dùng cho production. Chạy: node scripts/pages-preview.mjs [--port 5174] [--dir dist]
import { createReadStream, existsSync, readFileSync, statSync } from 'node:fs'
import { createServer } from 'node:http'
import { extname, join, normalize, resolve, sep } from 'node:path'

const args = process.argv.slice(2)
const opt = (name, fallback) => {
  const i = args.indexOf(`--${name}`)
  return i >= 0 && args[i + 1] ? args[i + 1] : fallback
}
const port = Number(opt('port', '5174'))
const root = resolve(opt('dir', 'dist'))

const TYPES = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.svg': 'image/svg+xml',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.webp': 'image/webp',
  '.woff2': 'font/woff2',
  '.woff': 'font/woff',
  '.json': 'application/json',
  '.txt': 'text/plain; charset=utf-8',
  '.ico': 'image/x-icon',
}

/** Đọc _headers thành danh sách { pattern: RegExp, headers: [name, value][] }. */
function parseHeaders(text) {
  const rules = []
  let current = null
  for (const raw of text.split(/\r?\n/)) {
    if (!raw.trim() || raw.trim().startsWith('#')) continue
    if (!/^\s/.test(raw)) {
      const source = raw.trim().replace(/^https:\/\/[^/]+/, '')
      const pattern = new RegExp(
        '^' +
          source
            .split('*')
            .map((part) =>
              part.replace(/[.+?^${}()|[\]\\]/g, '\\$&').replace(/:[A-Za-z]\w*/g, '[^/]+'),
            )
            .join('.*') +
          '$',
      )
      current = { pattern, headers: [] }
      rules.push(current)
    } else if (current) {
      const line = raw.trim()
      const i = line.indexOf(':')
      if (i > 0) current.headers.push([line.slice(0, i).trim(), line.slice(i + 1).trim()])
    }
  }
  return rules
}

const headersFile = join(root, '_headers')
if (!existsSync(headersFile)) {
  console.error(`Thiếu ${headersFile} - build với VITE_API_BASE_URL trước.`)
  process.exit(1)
}
const rules = parseHeaders(readFileSync(headersFile, 'utf8'))
const HIDDEN = new Set(['_headers', '_redirects'])

function headersFor(pathname) {
  const merged = new Map()
  for (const rule of rules) {
    if (!rule.pattern.test(pathname)) continue
    for (const [name, value] of rule.headers) {
      const key = name.toLowerCase()
      merged.set(key, merged.has(key) ? `${merged.get(key)}, ${value}` : value)
    }
  }
  return merged
}

function resolveFile(pathname) {
  const clean = normalize(decodeURIComponent(pathname)).replace(/^([/\\])+/, '')
  const file = join(root, clean)
  if (!file.startsWith(root + sep) && file !== root) return null
  if (HIDDEN.has(clean)) return null
  if (existsSync(file) && statSync(file).isFile()) return file
  const index = join(file, 'index.html')
  if (existsSync(index)) return index
  return null
}

createServer((req, res) => {
  const { pathname } = new URL(req.url ?? '/', 'http://localhost')
  const file = resolveFile(pathname) ?? join(root, 'index.html')
  res.statusCode = 200
  res.setHeader('Content-Type', TYPES[extname(file)] ?? 'application/octet-stream')
  for (const [name, value] of headersFor(pathname)) res.setHeader(name, value)
  if (req.method === 'HEAD') return res.end()
  createReadStream(file).pipe(res)
}).listen(port, () => {
  console.log(
    `Pages preview: http://localhost:${port} (dist: ${root}, ${rules.length} quy tắc _headers)`,
  )
})
