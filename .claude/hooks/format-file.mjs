// PostToolUse hook: tự format file vừa sửa. Lỗi format không chặn Claude (luôn exit 0).
import { readFileSync, existsSync } from "node:fs";
import { spawnSync } from "node:child_process";
import { join } from "node:path";

const input = JSON.parse(readFileSync(0, "utf8"));
const file = String(input.tool_input?.file_path ?? "");
const root = process.env.CLAUDE_PROJECT_DIR ?? process.cwd();
const run = (cmd, args, cwd = root) =>
  spawnSync(cmd, args, { cwd, stdio: "ignore", shell: process.platform === "win32", timeout: 50000 });

if (!file || !existsSync(file)) process.exit(0);

if (file.endsWith(".cs")) {
  // CSharpier được khai báo trong .config/dotnet-tools.json (giai đoạn 0)
  run("dotnet", ["csharpier", "format", file]);
} else if (file.endsWith(".dart")) {
  run("dart", ["format", file]);
} else if (/\.(ts|tsx|js|jsx|css|json|md)$/.test(file) && file.replace(/\\/g, "/").includes("/web/")) {
  const web = join(root, "web");
  if (existsSync(join(web, "node_modules", ".bin"))) run("npx", ["--no-install", "prettier", "--write", file], web);
}
process.exit(0);
