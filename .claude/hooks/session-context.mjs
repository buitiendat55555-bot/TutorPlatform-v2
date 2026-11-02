// SessionStart hook: in ra đầu mỗi phiên tiến độ roadmap + nhánh git hiện tại (Claude đọc stdout làm context).
import { readFileSync, existsSync } from "node:fs";
import { execSync } from "node:child_process";
import { join } from "node:path";

const root = process.env.CLAUDE_PROJECT_DIR ?? process.cwd();
let out = "";
try { out += `Nhánh git: ${execSync("git branch --show-current", { cwd: root, stdio: ["ignore", "pipe", "ignore"] }).toString().trim()}\n`; } catch {}
const roadmap = join(root, "docs", "ROADMAP.md");
if (existsSync(roadmap)) {
  const rows = readFileSync(roadmap, "utf8").split("\n").filter(l => /^\| \d/.test(l));
  out += "Tiến độ roadmap:\n" + rows.map(r => {
    const c = r.split("|").map(s => s.trim());
    return `  ${c[1]}. ${c[2]} — ${c.at(-2)}`;
  }).join("\n") + "\n";
}
process.stdout.write(out);
