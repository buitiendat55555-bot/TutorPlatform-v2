// Gửi lệnh tới bộ đạo diễn (UTF-8 an toàn — curl trong Git Bash làm hỏng chữ tiếng Việt; http thay fetch vì fetch
// cắt sau 300 s mà lệnh chờ AI có thể lâu hơn).
//   node tools/video/ctl.mjs run '{"dev":"A","op":"dump"}' ['{...}' ...]
//   node tools/video/ctl.mjs scene 03-phong-hoc-1-1
import { request } from 'node:http'

const [cmd, ...args] = process.argv.slice(2)
const call = (path, body) =>
  new Promise((resolve, reject) => {
    const data = Buffer.from(JSON.stringify(body))
    const req = request(
      { host: '127.0.0.1', port: 7700, path, method: 'POST', headers: { 'content-length': data.length } },
      (res) => {
        const chunks = []
        res.on('data', (c) => chunks.push(c))
        res.on('end', () => resolve(Buffer.concat(chunks).toString('utf8')))
      },
    )
    req.on('error', reject)
    req.setTimeout(0)
    req.end(data)
  })
if (cmd === 'scene') {
  for (const id of args) console.log(id, await call('/scene', { id }))
} else {
  for (const a of args) {
    const out = await call('/run', JSON.parse(a))
    console.log(out.length > 3000 ? out.slice(0, 3000) + '…' : out)
  }
}
