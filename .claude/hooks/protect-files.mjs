// PreToolUse hook: chặn Claude ghi vào file bí mật và chặn ALTER TABLE thủ công lúc khởi động.
// Exit code 2 = chặn thao tác, nội dung stderr được gửi lại cho Claude để nó tự sửa.
import { readFileSync } from "node:fs";

const input = JSON.parse(readFileSync(0, "utf8"));
const tool = input.tool_input ?? {};
const path = String(tool.file_path ?? "").replace(/\\/g, "/");
const newText = String(tool.content ?? tool.new_string ?? "") +
  (Array.isArray(tool.edits) ? tool.edits.map(e => e.new_string ?? "").join("\n") : "");

const blockedFiles = [
  /(^|\/)\.env$/, /(^|\/)\.env\.(?!example$)[^/]+$/,
  /appsettings\.(Development|Production|Local)\.json$/,
  /(^|\/)secrets\.json$/, /\.(pfx|keystore|jks|pem|key)$/,
  /google-services\.json$/, /GoogleService-Info\.plist$/,
];
if (blockedFiles.some(r => r.test(path))) {
  console.error(`Chặn: "${path}" là file chứa bí mật. Dùng dotnet user-secrets / biến môi trường, và chỉ sửa .env.example hoặc appsettings.json (giá trị giả).`);
  process.exit(2);
}

const secretPatterns = [
  /Password=(?!\$\{|<|your|changeme|postgres;)[^;"'\s]{4,}/i,
  /(sk|gsk|pk)_[A-Za-z0-9]{20,}/,
  /AKIA[0-9A-Z]{16}/,
  /-----BEGIN (RSA |EC )?PRIVATE KEY-----/,
];
if (secretPatterns.some(r => r.test(newText))) {
  console.error("Chặn: nội dung có vẻ chứa mật khẩu/API key thật. Đưa giá trị vào user-secrets hoặc .env (không commit), trong code chỉ đọc từ IConfiguration.");
  process.exit(2);
}

if (/\.cs$/.test(path) && /ExecuteSqlRaw\s*\(\s*[@$]?"\s*ALTER\s+TABLE/i.test(newText)) {
  console.error("Chặn: không ALTER TABLE bằng ExecuteSqlRaw. Hãy tạo EF Core migration (skill ef-core-migration).");
  process.exit(2);
}
process.exit(0);
