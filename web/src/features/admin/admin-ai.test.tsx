import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import type { components } from '@/api/generated/schema'
import { authStore } from '@/features/auth'
import { setDesktop, signInAdmin } from '@/test/fixtures/admin'
import { authResponse, meResponse, tutorUser } from '@/test/fixtures/auth'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { formatDay, formatMs, healthState, parsePeriod, percent } from './aiOverview'

type Overview = components['schemas']['AiAdminOverviewDto']
type Day = components['schemas']['AiAdminDayDto']

const PATH = '/quan-tri/tro-giang'
const originalMatchMedia = window.matchMedia

function day(d: string, over: Partial<Day> = {}): Day {
  return {
    day: d,
    requests: 0,
    completed: 0,
    moderated: 0,
    failed: 0,
    cancelled: 0,
    timedOut: 0,
    outputTokens: 0,
    ...over,
  }
}

function overview(over: Partial<Overview> = {}): Overview {
  return {
    days: 7,
    from: '2026-11-05T17:00:00+00:00',
    to: '2026-11-12T10:15:00+00:00',
    health: {
      provider: 'Ollama',
      enabled: true,
      reachable: true,
      chatModelReady: true,
      embeddingModelReady: true,
      circuitOpen: false,
      chatModel: 'qwen2.5:7b-instruct',
      embeddingModel: 'nomic-embed-text',
      checkedAt: '2026-11-12T10:14:50+00:00',
    },
    requests: 120,
    completed: 110,
    moderated: 3,
    failed: 2,
    cancelled: 4,
    timedOut: 1,
    ttft: { samples: 118, p50Ms: 2100, p95Ms: 6400 },
    perDay: [
      day('2026-11-06', { requests: 10, completed: 9, cancelled: 1, outputTokens: 5400 }),
      day('2026-11-07'),
      day('2026-11-08'),
      day('2026-11-09'),
      day('2026-11-10'),
      day('2026-11-11'),
      day('2026-11-12', { requests: 110, completed: 101, moderated: 3, outputTokens: 60000 }),
    ],
    documents: { pending: 1, processing: 2, ready: 12, failed: 1 },
    ...over,
  }
}

function mockOverview(body: Overview | (() => Response), calls: URLSearchParams[] = []) {
  server.use(
    http.get(apiUrl('/api/admin/ai/overview'), ({ request }) => {
      calls.push(new URL(request.url).searchParams)
      return typeof body === 'function' ? body() : HttpResponse.json(body)
    }),
  )
  return calls
}

beforeEach(() => setDesktop(true))
afterEach(() => {
  window.matchMedia = originalMatchMedia
})

describe('Tổng quan trợ giảng AI (admin)', () => {
  it('trạng thái sẵn sàng, thẻ số liệu, tài liệu, bảng theo ngày mới nhất trước', async () => {
    signInAdmin()
    const calls = mockOverview(overview())
    renderRoute(PATH)

    expect(await screen.findByRole('heading', { level: 1, name: 'Trợ giảng AI' })).toBeVisible()
    expect(
      screen.getByText('Quản trị không xem được nội dung hội thoại của người dùng.'),
    ).toBeInTheDocument()
    expect(await screen.findByText('Sẵn sàng', { selector: 'span' })).toBeInTheDocument()
    expect(calls[0]!.get('days')).toBe('7')
    expect(screen.getByText('qwen2.5:7b-instruct')).toBeInTheDocument()
    expect(screen.getByText('Từ 06/11/2026 đến 12/11/2026 (giờ Việt Nam).')).toBeInTheDocument()

    const tiles = screen.getByLabelText('Số liệu trong khoảng')
    expect(within(tiles).getByText('120')).toBeInTheDocument()
    expect(within(tiles).getByText('65.400 token đầu ra')).toBeInTheDocument()
    expect(within(tiles).getByText('92% số lượt')).toBeInTheDocument()
    // Số TTFT p50 đậm `font-display`, đơn vị tách thành chữ nhỏ.
    expect(tiles).toHaveTextContent('Thời gian tới chữ đầu2,1s')
    expect(within(tiles).getByText('p50 2,1 s · p95 6,4 s · 118 mẫu')).toBeInTheDocument()
    expect(within(tiles).getByText('3 lọc · 2 lỗi · 1 quá giờ · 4 dừng')).toBeInTheDocument()

    const docs = screen.getByRole('heading', { name: 'Tài liệu toàn hệ thống' }).parentElement!
    expect(within(docs).getByText('Lỗi').closest('li')).toHaveTextContent('Lỗi1')
    expect(within(docs).getByText('Sẵn sàng').closest('li')).toHaveTextContent('Sẵn sàng12')

    const table = screen.getByRole('table', {
      name: 'Số lượt trả lời của trợ giảng theo từng ngày',
    })
    const rows = within(table).getAllByRole('row')
    expect(rows).toHaveLength(8)
    expect(rows[1]).toHaveTextContent('T5 12/11')
    expect(rows[1]).toHaveTextContent('60.000')
    expect(rows[7]).toHaveTextContent('T6 06/11')
  })

  it('chọn 14 ngày ⇒ ghi ?ngay=14 và gọi days=14', async () => {
    signInAdmin()
    const calls = mockOverview(overview())
    const { router } = renderRoute(PATH)
    await screen.findByText('qwen2.5:7b-instruct')
    const seven = screen.getByRole('button', { name: '7 ngày' })
    expect(seven).toHaveAttribute('aria-pressed', 'true')
    await userEvent.click(screen.getByRole('button', { name: '14 ngày' }))
    await waitFor(() => expect(router.state.location.search).toBe('?ngay=14'))
    await waitFor(() => expect(calls.at(-1)!.get('days')).toBe('14'))
    expect(screen.getByRole('button', { name: '14 ngày' })).toHaveAttribute('aria-pressed', 'true')
  })

  it('máy chạy mô hình không kết nối được, chưa có mẫu TTFT, chưa có lượt ⇒ trạng thái rỗng', async () => {
    signInAdmin()
    mockOverview(
      overview({
        health: { ...overview().health, reachable: false, chatModelReady: false },
        requests: 0,
        completed: 0,
        moderated: 0,
        failed: 0,
        cancelled: 0,
        timedOut: 0,
        ttft: { samples: 0, p50Ms: null, p95Ms: null },
        perDay: [day('2026-11-12')],
      }),
    )
    renderRoute(`${PATH}?ngay=30`)
    expect(await screen.findByText('Không kết nối được')).toBeInTheDocument()
    expect(screen.getByText('Chưa có mẫu')).toBeInTheDocument()
    expect(screen.getByText('Chưa có')).toBeInTheDocument()
    expect(screen.getByText('Chưa có lượt hỏi nào trong 30 ngày qua.')).toBeInTheDocument()
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
  })

  it('lỗi tải ⇒ thông điệp + thử lại', async () => {
    signInAdmin()
    let fail = true
    mockOverview(() => (fail ? problem(500) : HttpResponse.json(overview())))
    renderRoute(PATH)
    expect(await screen.findByText('Chưa tải được số liệu trợ giảng')).toBeInTheDocument()
    fail = false
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }))
    expect(await screen.findByText('qwen2.5:7b-instruct')).toBeInTheDocument()
  })

  it('menu admin có mục Trợ giảng AI; gia sư mở trang ⇒ 403, không gọi API', async () => {
    authStore.setSession(authResponse(tutorUser))
    server.use(
      http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))),
      http.all(apiUrl('/api/admin/*'), () => {
        throw new Error('không được gọi API admin')
      }),
    )
    renderRoute(PATH)
    expect(await screen.findByText('Bạn không có quyền xem trang này')).toBeInTheDocument()
  })
})

describe('aiOverview helpers', () => {
  it('healthState ưu tiên lỗi nặng nhất', () => {
    const base = overview().health
    expect(healthState({ ...base, enabled: false, reachable: false }).label).toBe(
      'Đã tắt trong cấu hình',
    )
    expect(healthState({ ...base, reachable: false, circuitOpen: true }).tone).toBe('danger')
    expect(healthState({ ...base, circuitOpen: true }).tone).toBe('warning')
    expect(healthState({ ...base, embeddingModelReady: false }).label).toBe('Thiếu mô hình')
    expect(healthState(base)).toEqual({ tone: 'success', label: 'Sẵn sàng' })
  })

  it('định dạng ms, ngày, kỳ, phần trăm', () => {
    expect(formatMs(850)).toBe('850 ms')
    expect(formatMs('6400')).toBe('6,4 s')
    expect(formatMs(null)).toBe('—')
    expect(formatDay('2026-11-08')).toBe('CN 08/11')
    expect(parsePeriod('14')).toBe(14)
    expect(parsePeriod('31')).toBe(7)
    expect(parsePeriod(null)).toBe(7)
    expect(percent(1, 3)).toBe(33)
    expect(percent(0, 0)).toBe(0)
  })
})
