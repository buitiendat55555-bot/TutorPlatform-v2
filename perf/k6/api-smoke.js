// Đo hiệu năng API đọc (xem perf/README.md). Chạy bằng grafana/k6 qua Docker, KHÔNG cần cài k6.
//   BASE_URL, STUDENT_EMAIL, DEMO_PASSWORD (bắt buộc), VUS=20, DURATION=2m, THINK_MS=500,
//   AI_LOAD=none|chat (sinh AI song song), AI_USERS (danh sách email, phân tách bằng dấu phẩy), RESULT (tên tệp kết quả).
// Login đo riêng (kịch bản `login`, không tính vào p95 các endpoint đọc).
import http from 'k6/http';
import { check, sleep } from 'k6';
import { Trend, Counter } from 'k6/metrics';
import exec from 'k6/execution';

const BASE = __ENV.BASE_URL || 'http://api:8080';
const VUS = parseInt(__ENV.VUS || '20');
const DURATION = __ENV.DURATION || '2m';
const THINK_MS = parseInt(__ENV.THINK_MS || '500');
const AI_LOAD = __ENV.AI_LOAD || 'none';
const RESULT = __ENV.RESULT || 'api-smoke';
const PASSWORD = __ENV.DEMO_PASSWORD;
const STUDENT = __ENV.STUDENT_EMAIL || 'minhanh.nguyen@demo.tutorplatform.local';
const AI_USERS = (__ENV.AI_USERS || '').split(',').filter((x) => x);

const ENDPOINTS = [
  'tutors_search_filtered',
  'tutors_search_page2',
  'tutor_profile',
  'bookings',
  'wallet',
  'notifications',
  'ai_conversations',
  'ai_documents',
];
const trends = {};
const counts = {};
for (const e of ENDPOINTS) {
  trends[e] = new Trend(`ep_${e}`, true);
  counts[e] = new Counter(`n_${e}`);
}
const loginCount = new Counter('n_login');
const aiCount = new Counter('n_ai');
const loginTrend = new Trend('ep_login', true);
const aiFirstEvent = new Trend('ai_first_event', true);
const aiStreams = new Counter('ai_streams_ok');
const aiStreamsFail = new Counter('ai_streams_not_ok');
const status429 = new Counter('status_429');
const nonOk = new Counter('status_non2xx');

export const options = {
  summaryTrendStats: ['avg', 'min', 'med', 'p(90)', 'p(95)', 'p(99)', 'max'],
  scenarios: {
    reads: { executor: 'constant-vus', vus: VUS, duration: DURATION, exec: 'reads' },
    // 1 lần đăng nhập / 10 giây (6/phút) để KHÔNG chạm giới hạn Auth mặc định 10/phút/IP.
    login: {
      executor: 'constant-arrival-rate',
      rate: 1,
      timeUnit: '10s',
      duration: DURATION,
      preAllocatedVUs: 1,
      maxVUs: 2,
      exec: 'login',
    },
    ...(AI_LOAD === 'chat'
      ? {
          ai: {
            executor: 'constant-vus',
            vus: Math.max(1, AI_USERS.length),
            duration: DURATION,
            exec: 'ai',
          },
        }
      : {}),
  },
};

const json = { headers: { 'Content-Type': 'application/json' } };
function auth(token) {
  return { headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' } };
}
function doLogin(email) {
  return http.post(`${BASE}/api/auth/login`, JSON.stringify({ email, password: PASSWORD }), {
    ...json,
    tags: { name: 'login' },
  });
}

export function setup() {
  const r = doLogin(STUDENT);
  if (r.status !== 200) throw new Error(`setup login ${r.status}: ${r.body}`);
  const token = r.json('accessToken');
  const list = http.get(`${BASE}/api/tutors?pageSize=50`).json('items');
  const subjects = http.get(`${BASE}/api/catalog/subjects`).json();
  const grades = http.get(`${BASE}/api/catalog/grade-levels`).json();
  const aiTokens = AI_USERS.map((u) => {
    const x = doLogin(u);
    if (x.status !== 200) throw new Error(`setup login ${u} ${x.status}`);
    return x.json('accessToken');
  });
  const aiConvs = aiTokens.map((t, i) => {
    const c = http.post(`${BASE}/api/ai/conversations`, JSON.stringify({ title: 'perf' }), auth(t));
    if (c.status !== 201) throw new Error(`setup tạo hội thoại AI ${i}: ${c.status} ${c.body}`);
    return c.json('id');
  });
  return {
    token,
    aiTokens,
    aiConvs,
    tutorIds: list.map((t) => t.id),
    subjectId: subjects.find((s) => s.slug === 'toan').id,
    gradeId: grades.find((g) => g.slug === 'thpt').id,
  };
}

function timed(name, res) {
  trends[name].add(res.timings.duration);
  counts[name].add(1);
  if (res.status === 429) status429.add(1);
  if (res.status < 200 || res.status >= 300) nonOk.add(1);
  check(res, { [`${name} 2xx`]: (r) => r.status >= 200 && r.status < 300 });
}

export function reads(d) {
  const a = auth(d.token);
  const tid = d.tutorIds[Math.floor(Math.random() * d.tutorIds.length)];
  timed(
    'tutors_search_filtered',
    http.get(
      `${BASE}/api/tutors?subjectId=${d.subjectId}&gradeLevelId=${d.gradeId}&maxRate=600000&minRating=3&sort=rating&page=1&pageSize=12`,
      { tags: { name: 'tutors_search_filtered' } },
    ),
  );
  timed(
    'tutors_search_page2',
    http.get(`${BASE}/api/tutors?q=Nguy%E1%BB%85n&sort=price_asc&page=2&pageSize=10`, {
      tags: { name: 'tutors_search_page2' },
    }),
  );
  timed('tutor_profile', http.get(`${BASE}/api/tutors/${tid}`, { tags: { name: 'tutor_profile' } }));
  timed('bookings', http.get(`${BASE}/api/bookings?as=student&page=1&pageSize=20`, { ...a, tags: { name: 'bookings' } }));
  timed('wallet', http.get(`${BASE}/api/wallet`, { ...a, tags: { name: 'wallet' } }));
  timed(
    'notifications',
    http.get(`${BASE}/api/notifications?page=1&pageSize=20`, { ...a, tags: { name: 'notifications' } }),
  );
  timed(
    'ai_conversations',
    http.get(`${BASE}/api/ai/conversations?page=1&pageSize=20`, { ...a, tags: { name: 'ai_conversations' } }),
  );
  timed('ai_documents', http.get(`${BASE}/api/ai/documents?page=1&pageSize=20`, { ...a, tags: { name: 'ai_documents' } }));
  sleep(THINK_MS / 1000);
}

export function login() {
  const r = doLogin(STUDENT);
  loginTrend.add(r.timings.duration);
  loginCount.add(1);
  check(r, { 'login 200': (x) => x.status === 200 });
}

// Mỗi lần một luồng SSE hoàn chỉnh vào hội thoại tạo sẵn ở setup (mỗi người dùng AI một hội thoại, mỗi VU một người dùng).
// RateLimiting:AiChat = 6/phút/người dùng nên mỗi VU nghỉ AI_PACE_S giây (mặc định 12 s => <= 5/phút) giữa hai lần hỏi.
export function ai(d) {
  const idx = exec.scenario.iterationInTest % d.aiTokens.length;
  const a = auth(d.aiTokens[idx]);
  const r = http.post(
    `${BASE}/api/ai/conversations/${d.aiConvs[idx]}/messages`,
    JSON.stringify({ content: 'Giải thích định lý Pytago và cho một ví dụ.', mode: 'Explain' }),
    { ...a, timeout: '120s', tags: { name: 'ai_stream' } },
  );
  if (r.status === 200 && r.body && String(r.body).includes('event: done')) {
    aiStreams.add(1);
    aiFirstEvent.add(r.timings.duration);
    aiCount.add(1);
  } else {
    aiStreamsFail.add(1);
    if (r.status === 429) status429.add(1);
    console.error('ai stream status=' + r.status + ' ' + String(r.body).slice(0, 160));
  }
  sleep(parseInt(__ENV.AI_PACE_S || '12'));
}

export function handleSummary(data) {
  const out = {
    generated: new Date().toISOString(),
    config: { VUS, DURATION, THINK_MS, AI_LOAD, aiUsers: AI_USERS.length },
    endpoints: {},
    counters: {},
  };
  const cnt = (n) => (data.metrics[n] || { values: { count: 0 } }).values.count;
  const pick = (m, n) =>
    m && {
      count: cnt(n),
      avg: m.values.avg,
      min: m.values.min,
      p50: m.values.med,
      p90: m.values['p(90)'],
      p95: m.values['p(95)'],
      p99: m.values['p(99)'],
      max: m.values.max,
    };
  for (const e of ENDPOINTS) out.endpoints[e] = pick(data.metrics[`ep_${e}`], `n_${e}`);
  out.login = pick(data.metrics['ep_login'], 'n_login');
  if (AI_LOAD === 'chat') out.ai_stream_total_duration = pick(data.metrics['ai_first_event'], 'n_ai');
  const all = data.metrics['http_reqs'];
  out.counters = {
    http_reqs: all && all.values.count,
    rps: all && all.values.rate,
    status_429: cnt('status_429'),
    status_non2xx: cnt('status_non2xx'),
    ai_streams_ok: cnt('ai_streams_ok'),
    ai_streams_not_ok: cnt('ai_streams_not_ok'),
    checks_pass_rate: data.metrics['checks'] && data.metrics['checks'].values.rate,
  };
  return { [`/results/${RESULT}.json`]: JSON.stringify(out, null, 2), stdout: '' };
}
