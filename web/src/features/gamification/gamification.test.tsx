import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import { authStore } from '@/features/auth/authStore'
import { keysToInvalidate, notificationPath } from '@/features/notifications/navigate'
import { fakeHub } from '@/lib/realtime/FakeHub'
import { authResponse, meResponse, tutorUser } from '@/test/fixtures/auth'
import { signInStudent } from '@/test/fixtures/booking'
import { notification, paged } from '@/test/fixtures/chat'
import { apiUrl, gamificationSummary, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { xpKindLabel } from './labels'
import { levelProgress } from './queries'

const studentBadges = [
  {
    code: 'first_session',
    name: 'Buổi học đầu tiên',
    description: 'Hoàn thành buổi học đầu tiên.',
    earned: true,
    awardedAt: '2026-11-10T13:30:00Z',
  },
  {
    code: 'five_sessions',
    name: 'Chăm chỉ',
    description: 'Hoàn thành 5 buổi học.',
    earned: false,
    awardedAt: null,
  },
]

function mockSummary(body: object) {
  server.use(http.get(apiUrl('/api/gamification/me'), () => HttpResponse.json(body)))
}

function signInTutor() {
  authStore.setSession(authResponse(tutorUser))
  server.use(
    http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))),
    http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(tutorUser))),
  )
}

describe('levelProgress (thuần)', () => {
  it('xpForNextLevel là độ rộng của cấp: tiến độ = into/width, còn thiếu = width − into', () => {
    const p = levelProgress(
      gamificationSummary({ totalXp: 550, level: 3, xpIntoLevel: 150, xpForNextLevel: 500 }),
    )
    expect(p).toEqual({
      level: 3,
      totalXp: 550,
      into: 150,
      width: 500,
      remaining: 350,
      percent: 30,
    })
  })

  it('chịu được số dạng chuỗi (int64) và độ rộng 0', () => {
    const p = levelProgress(
      gamificationSummary({ totalXp: '99', level: '1', xpIntoLevel: '99', xpForNextLevel: '0' }),
    )
    expect(p.width).toBe(1)
    expect(p.percent).toBe(100)
    expect(p.remaining).toBe(0)
  })

  it('nhãn tiếng Việt cho từng loại hoạt động', () => {
    expect(xpKindLabel('SessionCompleted')).toBe('Hoàn thành buổi học')
    expect(xpKindLabel('ReviewGiven')).toBe('Viết đánh giá')
    expect(xpKindLabel('AssignmentSubmitted')).toBe('Nộp bài tập')
    expect(xpKindLabel('AssignmentGraded')).toBe('Bài tập được chấm')
    expect(xpKindLabel('Unknown')).toBe('Cộng điểm')
  })
})

describe('trang /thanh-tich', () => {
  it('học viên: cấp + thanh tiến độ, huy hiệu đã đạt/chưa đạt, hoạt động gần đây', async () => {
    signInStudent()
    mockSummary(
      gamificationSummary({
        totalXp: 550,
        level: 3,
        xpIntoLevel: 150,
        xpForNextLevel: 500,
        badges: studentBadges,
        recent: [
          { kind: 'SessionCompleted', points: 50, createdAt: '2026-11-10T13:30:00Z' },
          { kind: 'ReviewGiven', points: 10, createdAt: '2026-11-10T14:00:00Z' },
        ],
      }),
    )
    renderRoute('/thanh-tich')

    expect(await screen.findByRole('heading', { level: 1, name: 'Thành tích' })).toBeInTheDocument()
    expect(await screen.findByRole('heading', { level: 2, name: 'Cấp 3' })).toBeInTheDocument()

    const bar = screen.getByRole('progressbar', { name: 'Tiến độ lên cấp 4' })
    expect(bar).toHaveAttribute('aria-valuenow', '150')
    expect(bar).toHaveAttribute('aria-valuemax', '500')
    expect(bar).toHaveAttribute('aria-valuetext', '150 / 500 XP')
    expect(screen.getByText(/Còn 350 XP nữa để lên cấp 4\./)).toBeInTheDocument()
    expect(screen.getByText('Đã đạt 1/2')).toBeInTheDocument()

    const badges = within(
      screen.getByRole('region', { name: 'Huy hiệu' }) as HTMLElement,
    ).getAllByRole('listitem')
    expect(badges[0]).toHaveTextContent('Buổi học đầu tiên')
    expect(badges[0]).toHaveTextContent('Đạt ngày 10/11/2026')
    expect(badges[1]).toHaveTextContent('Chăm chỉ')
    expect(badges[1]).toHaveTextContent('Hoàn thành 5 buổi học.')
    expect(badges[1]).toHaveTextContent('Chưa đạt')

    const recent = within(
      screen.getByRole('region', { name: 'Hoạt động gần đây' }) as HTMLElement,
    ).getAllByRole('listitem')
    expect(recent[0]).toHaveTextContent('Hoàn thành buổi học')
    expect(recent[0]).toHaveTextContent('+50 XP')
    // 13:30 UTC ⇒ 20:30 giờ Việt Nam.
    expect(recent[0]).toHaveTextContent('20:30')
    expect(recent[1]).toHaveTextContent('Viết đánh giá')
    expect(recent[1]).toHaveTextContent('+10 XP')

    // Chip ở chân sidebar dẫn tới trang này.
    expect(
      screen.getAllByRole('link', { name: 'Thành tích: cấp 3, 550 XP' }).length,
    ).toBeGreaterThan(0)
  })

  it('gia sư vào được trang và thấy mục "Thành tích" trong menu', async () => {
    signInTutor()
    mockSummary(
      gamificationSummary({
        badges: [
          {
            code: 'tutor_first_session',
            name: 'Buổi dạy đầu tiên',
            description: 'Dạy xong buổi đầu tiên.',
            earned: false,
            awardedAt: null,
          },
        ],
      }),
    )
    renderRoute('/thanh-tich')
    expect(await screen.findByRole('heading', { level: 2, name: 'Cấp 1' })).toBeInTheDocument()
    expect(screen.getByText('Buổi dạy đầu tiên')).toBeInTheDocument()
    const nav = screen.getAllByRole('navigation', { name: 'Menu ứng dụng' })[0]!
    expect(within(nav).getByRole('link', { name: 'Thành tích' })).toHaveAttribute(
      'aria-current',
      'page',
    )
  })

  it('người mới: 0 XP ⇒ gợi ý cách nhận điểm, hoạt động gần đây rỗng', async () => {
    signInStudent()
    mockSummary(gamificationSummary())
    renderRoute('/thanh-tich')
    expect(await screen.findByText('Chưa có điểm nào')).toBeInTheDocument()
    expect(screen.getByText('Chưa có huy hiệu nào')).toBeInTheDocument()
    expect(screen.getByText(/Còn 100 XP nữa để lên cấp 2\./)).toHaveTextContent(
      'Hoàn thành buổi học, viết đánh giá và nộp bài tập',
    )
    expect(screen.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '0')
  })

  it('đang tải ⇒ skeleton có trạng thái; lỗi ⇒ thông điệp + Thử lại', async () => {
    signInStudent()
    let calls = 0
    server.use(
      http.get(apiUrl('/api/gamification/me'), () => {
        calls += 1
        // Lỗi 5xx được thử lại 1 lần ⇒ 2 lần đầu đều lỗi.
        return calls <= 2 ? problem(500) : HttpResponse.json(gamificationSummary())
      }),
    )
    renderRoute('/thanh-tich')
    expect(await screen.findByText('Đang tải thành tích…')).toBeInTheDocument()
    expect(await screen.findByText('Chưa tải được thành tích')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }))
    expect(await screen.findByRole('heading', { level: 2, name: 'Cấp 1' })).toBeInTheDocument()
  })
})

describe('thông báo BadgeEarned', () => {
  const badgeNotification = notification({
    id: 'b1',
    type: 'BadgeEarned',
    title: 'Bạn nhận được huy hiệu mới',
    body: 'Huy hiệu "Buổi học đầu tiên".',
    data: {},
  })

  it('điều hướng tới /thanh-tich và làm mới cache thành tích', () => {
    expect(notificationPath(badgeNotification, 'Student')).toBe('/thanh-tich')
    expect(notificationPath(badgeNotification, 'Tutor')).toBe('/thanh-tich')
    expect(keysToInvalidate('BadgeEarned')).toEqual([['gamification']])
  })

  it('trong danh sách: có biểu tượng huy chương, bấm ⇒ mở /thanh-tich', async () => {
    signInStudent()
    server.use(
      http.get(apiUrl('/api/notifications'), () => HttpResponse.json(paged([badgeNotification]))),
      http.get(apiUrl('/api/notifications/unread-count'), () => HttpResponse.json({ count: 1 })),
      http.post(
        apiUrl('/api/notifications/:id/read'),
        () => new HttpResponse(null, { status: 204 }),
      ),
    )
    const { router } = renderRoute('/thong-bao')
    const item = await within(await screen.findByRole('main')).findByRole('button', {
      name: /Bạn nhận được huy hiệu mới/,
    })
    expect(within(item).getByTestId('notification-icon-BadgeEarned')).toBeInTheDocument()
    await userEvent.click(item)
    await waitFor(() => expect(router.state.location.pathname).toBe('/thanh-tich'))
  })

  it('realtime: toast có biểu tượng và nút "Xem" dẫn tới /thanh-tich', async () => {
    signInStudent()
    server.use(
      http.post(
        apiUrl('/api/notifications/:id/read'),
        () => new HttpResponse(null, { status: 204 }),
      ),
    )
    const { router } = renderRoute('/thong-bao')
    await screen.findByText('Chưa có thông báo nào')
    act(() => fakeHub('notifications').emit('NotificationReceived', badgeNotification))
    const view = await screen.findByRole('button', { name: 'Xem' })
    const toastEl = view.closest('[data-sonner-toast]') as HTMLElement
    expect(within(toastEl).getByTestId('notification-icon-BadgeEarned')).toBeInTheDocument()
    await userEvent.click(view)
    await waitFor(() => expect(router.state.location.pathname).toBe('/thanh-tich'))
  })
})
