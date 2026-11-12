// In bảng p50/p95/p99 (ms) từ perf/results/*.json:  node perf/summarize.mjs perf/results/01-*.json ...
import { readFileSync } from 'node:fs';
const f = (x) => (x == null ? '-' : x.toFixed(1));
for (const file of process.argv.slice(2)) {
  const d = JSON.parse(readFileSync(file, 'utf8'));
  console.log(`\n## ${file}  (${d.config.VUS} VU, ${d.config.DURATION}, AI_LOAD=${d.config.AI_LOAD})`);
  console.log('| Endpoint | n | p50 | p95 | p99 | max |\n|---|---|---|---|---|---|');
  for (const [k, v] of Object.entries(d.endpoints))
    console.log(`| ${k} | ${v.count} | ${f(v.p50)} | ${f(v.p95)} | ${f(v.p99)} | ${f(v.max)} |`);
  if (d.login) console.log(`| login (riêng) | ${d.login.count} | ${f(d.login.p50)} | ${f(d.login.p95)} | ${f(d.login.p99)} | ${f(d.login.max)} |`);
  if (d.ai_stream_total_duration) { const a = d.ai_stream_total_duration; console.log(`| AI stream (tổng thời gian) | ${a.count} | ${f(a.p50)} | ${f(a.p95)} | ${f(a.p99)} | ${f(a.max)} |`); }
  console.log(JSON.stringify(d.counters));
}
