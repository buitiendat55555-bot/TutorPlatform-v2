import { QueryClient } from '@tanstack/react-query'
import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import { signInStudent } from '@/test/fixtures/booking'
import { notification, paged } from '@/test/fixtures/chat'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'
import { fakeHub } from '@/lib/realtime/FakeHub'

import { keysToInvalidate, notificationPath } from './navigate'
import { isRead, notificationKeys, upsertNotification, type NotificationPages } from './queries'

function mockList(items = [notification()], opts: { unreadCount?: number } = {}) {
  const seen: URLSearchParams[] = []
  server.use(
    http.get(apiUrl('/api/notifications'), ({ request }) => {
      seen.push(new URL(request.url).searchParams)
      return HttpResponse.json(paged(items))
    }),
    http.get(apiUrl('/api/notifications/unread-count'), () =>
      HttpResponse.json({ count: opts.unreadCount ?? items.filter((n) => !n.isRead).length }),
    ),
  )
  return seen
}

describe('navigate', () => {
  it('điều hướng theo loại thông báo', () => {
    expect(notificationPath(notification(), 'Student')).toBe(
      '/bookings/55555555-5555-4555-8555-555555555555',
    )
    expect(
      notificationPath(
        notification({ type: 'NewMessage', data: { conversationId: 'c1' } }),
        'Tutor',
      ),
    ).toBe('/tin-nhan/c1')
    expect(notificationPath(notification({ type: 'WithdrawalPaid', data: {} }), 'Tutor')).toBe(
      '/vi/rut-tien',
    )
    expect(notificationPath(notification({ type: 'SessionReminder', data: {} }), 'Tutor')).toBe(
      '/gia-su-cua-toi/lich-day',
    )
    expect(keysToInvalidate('BookingConfirmed')).toEqual([['bookings'], ['wallet']])
    expect(keysToInvalidate('WithdrawalRejected')).toEqual([['wallet'], ['withdrawals']])
    expect(keysToInvalidate('NewMessage', { conversationId: 'c1' })).toEqual([
      ['conversations', 'list'],
      ['conversations', 'messages', 'c1'],
    ])
    expect(keysToInvalidate('NewMessage', {})).toEqual([['conversations', 'list']])
  })
})

describe('cache thông báo (thuần)', () => {
  function seeded() {
    const qc = new QueryClient()
    const page = (items: ReturnType<typeof notification>[]) => ({
      pages: [{ items, page: 1, pageSize: 20, totalCount: items.length, totalPages: 1 }],
      pageParams: [1],
    })
    const newer = notification({ id: 'n1', title: 'Bản mới', updatedAt: '2026-11-11T12:05:00Z' })
    qc.setQueryData(notificationKeys.list(false), page([newer]))
    qc.setQueryData(notificationKeys.list(true), page([]))
    return qc
  }
  const items = (qc: QueryClient, unreadOnly: boolean) =>
    qc.getQueryData<NotificationPages>(notificationKeys.list(unreadOnly))!.pages[0]!

  it('bản cũ hơn bản ở danh sách khác ⇒ bỏ qua ở mọi danh sách', () => {
    const qc = seeded()
    const stale = notification({ id: 'n1', title: 'Bản cũ', updatedAt: '2026-11-11T12:00:00Z' })
    expect(upsertNotification(qc, stale)).toBe(false)
    expect(items(qc, true).items).toEqual([])
    expect(items(qc, false).items[0]!.title).toBe('Bản mới')
  })

  it('isRead an toàn khi thiếu readAt/isRead', () => {
    const base = notification()
    const bare: Partial<typeof base> = { ...base }
    delete bare.isRead
    delete bare.readAt
    expect(isRead(bare as typeof base)).toBe(false)
    expect(isRead({ ...bare, readAt: '2026-11-11T12:00:00Z' } as typeof base)).toBe(true)
  })
})

describe('Trang thông báo', () => {
  it('đang tải ⇒ skeleton; có dữ liệu ⇒ danh sách; nội dung HTML hiển thị dạng chữ', async () => {
    signInStudent()
    mockList([notification({ body: '<img src=x onerror=alert(1)>' })])
    renderRoute('/thong-bao')
    expect(await screen.findByRole('status')).toBeInTheDocument()
    expect(await screen.findByText('<img src=x onerror=alert(1)>')).toBeInTheDocument()
    expect(document.querySelector('img[src="x"]')).toBeNull()
  })

  it('rỗng ⇒ thông điệp; bật "Chỉ chưa đọc" ⇒ gọi API với unreadOnly', async () => {
    signInStudent()
    const seen = mockList([])
    renderRoute('/thong-bao')
    expect(await screen.findByText('Chưa có thông báo nào')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('switch', { name: 'Chỉ chưa đọc' }))
    expect(await screen.findByText('Bạn đã đọc hết thông báo')).toBeInTheDocument()
    expect(seen.some((p) => p.get('unreadOnly') === 'true')).toBe(true)
  })

  it('lỗi ⇒ thử lại', async () => {
    signInStudent()
    let fail = true
    server.use(
      http.get(apiUrl('/api/notifications'), () =>
        fail ? problem(500) : HttpResponse.json(paged([notification()])),
      ),
    )
    renderRoute('/thong-bao')
    expect(await screen.findByText('Chưa tải được thông báo')).toBeInTheDocument()
    fail = false
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }))
    expect(await screen.findByText('Lịch học đã được xác nhận')).toBeInTheDocument()
  })

  it('upsert theo updatedAt: bản mới hơn thay thế, bản cũ hơn bị bỏ qua, id mới lên đầu', async () => {
    signInStudent()
    const merged = notification({
      id: 'n-msg',
      type: 'NewMessage',
      title: 'Lan gửi 1 tin nhắn',
      data: { conversationId: 'c1', count: 1 },
      updatedAt: '2026-11-11T12:00:00Z',
    })
    mockList([merged])
    renderRoute('/thong-bao')
    expect(await screen.findByText('Lan gửi 1 tin nhắn')).toBeInTheDocument()
    const hub = fakeHub('notifications')

    act(() =>
      hub.emit('NotificationReceived', {
        ...merged,
        title: 'Lan gửi 3 tin nhắn',
        updatedAt: '2026-11-11T12:05:00Z',
      }),
    )
    expect(await screen.findByText('Lan gửi 3 tin nhắn')).toBeInTheDocument()
    expect(screen.queryByText('Lan gửi 1 tin nhắn')).not.toBeInTheDocument()

    // Bản đến muộn nhưng cũ hơn (gộp lần 2) ⇒ bỏ qua.
    act(() =>
      hub.emit('NotificationReceived', {
        ...merged,
        title: 'Lan gửi 2 tin nhắn',
        updatedAt: '2026-11-11T12:03:00Z',
      }),
    )
    expect(screen.queryByText('Lan gửi 2 tin nhắn')).not.toBeInTheDocument()

    act(() =>
      hub.emit(
        'NotificationReceived',
        notification({ id: 'n-new', title: 'Thanh toán thành công' }),
      ),
    )
    const list = within(screen.getByRole('main')).getByRole('list')
    await waitFor(() =>
      expect(within(list).getAllByRole('button')[0]).toHaveTextContent('Thanh toán thành công'),
    )
  })

  it('UnreadCountChanged cập nhật số trên chuông; bấm mục ⇒ đánh dấu đã đọc + điều hướng', async () => {
    signInStudent()
    const read: string[] = []
    mockList([notification()], { unreadCount: 1 })
    server.use(
      http.post(apiUrl('/api/notifications/:id/read'), ({ params }) => {
        read.push(String(params.id))
        return new HttpResponse(null, { status: 204 })
      }),
      http.get(apiUrl('/api/bookings/:id'), () => problem(404, 'booking.not_found')),
    )
    const { router } = renderRoute('/thong-bao')
    expect(await screen.findByRole('button', { name: 'Thông báo, 1 chưa đọc' })).toBeInTheDocument()

    act(() => fakeHub('notifications').emit('UnreadCountChanged', 4))
    expect(await screen.findByRole('button', { name: 'Thông báo, 4 chưa đọc' })).toBeInTheDocument()

    await userEvent.click(await screen.findByRole('button', { name: /Lịch học đã được xác nhận/ }))
    await waitFor(() =>
      expect(router.state.location.pathname).toBe('/bookings/55555555-5555-4555-8555-555555555555'),
    )
    expect(read).toEqual(['n1'])
  })

  it('thông báo mới ⇒ toast có nút "Xem"', async () => {
    signInStudent()
    mockList([])
    renderRoute('/thong-bao')
    await screen.findByText('Chưa có thông báo nào')
    act(() =>
      fakeHub('notifications').emit(
        'NotificationReceived',
        notification({ id: 'n9', title: 'Gia sư đã xác nhận lịch' }),
      ),
    )
    expect(await screen.findByRole('button', { name: 'Xem' })).toBeInTheDocument()
  })

  it('nối lại hub ⇒ tải lại danh sách để lấp khoảng hở', async () => {
    signInStudent()
    const seen = mockList([notification()])
    renderRoute('/thong-bao')
    await screen.findByText('Lịch học đã được xác nhận')
    const before = seen.length
    const hub = fakeHub('notifications')
    act(() => {
      hub.simulateReconnecting()
      hub.simulateReconnected()
    })
    await waitFor(() => expect(seen.length).toBeGreaterThan(before))
  })

  it('popover chuông: 10 mục mới nhất, "Đánh dấu đã đọc hết"', async () => {
    signInStudent()
    const items = Array.from({ length: 12 }, (_, i) =>
      notification({ id: `n${i}`, title: `Thông báo số ${i}` }),
    )
    mockList(items, { unreadCount: 12 })
    let readAll = 0
    server.use(
      http.post(apiUrl('/api/notifications/read-all'), () => {
        readAll += 1
        return HttpResponse.json({ count: 0 })
      }),
      http.get(apiUrl('/api/bookings'), () => HttpResponse.json(paged([]))),
    )
    renderRoute('/hoc-vien/lich-hoc')
    await userEvent.click(await screen.findByRole('button', { name: 'Thông báo, 12 chưa đọc' }))
    const dialog = await screen.findByRole('dialog')
    expect(await within(dialog).findByText('Thông báo số 0')).toBeInTheDocument()
    expect(within(dialog).queryByText('Thông báo số 10')).not.toBeInTheDocument()
    await userEvent.click(within(dialog).getByRole('button', { name: 'Đánh dấu đã đọc hết' }))
    await waitFor(() => expect(readAll).toBe(1))
    expect(await screen.findByRole('button', { name: 'Thông báo' })).toBeInTheDocument()
  })
})
