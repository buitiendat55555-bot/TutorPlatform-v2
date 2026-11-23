import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import { authStore } from '@/features/auth'
import { paged, signInAdmin } from '@/test/fixtures/admin'
import { authResponse, meResponse, tutorUser } from '@/test/fixtures/auth'
import { signInStudent } from '@/test/fixtures/booking'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import type { LeaderboardEntry, MatchTicket, MyMatch } from './types'

const MATCH_ID = '77777777-7777-4777-8777-777777777777'

function ticket(over: Partial<MatchTicket> = {}): MatchTicket {
  return {
    matchId: MATCH_ID,
    code: 'K7M2QX',
    subjectKey: null,
    questionCount: 5,
    status: 'Waiting',
    isHost: true,
    opponent: null,
    createdAt: '2026-11-23T10:00:00Z',
    ...over,
  }
}

function myMatch(over: Partial<MyMatch> = {}): MyMatch {
  return {
    matchId: 'mm-1',
    code: 'ABCDEF',
    subjectKey: 'toan',
    status: 'Finished',
    endReason: 'Completed',
    createdAt: '2026-11-22T10:00:00Z',
    finishedAt: '2026-11-22T10:03:00Z',
    opponent: { userId: 'u-2', displayName: 'Bảo Ngọc' },
    myScore: 520,
    opponentScore: 380,
    outcome: 'Win',
    ...over,
  }
}

const entry = (over: Partial<LeaderboardEntry> = {}): LeaderboardEntry => ({
  rank: 1,
  displayName: 'Bảo Ngọc',
  wins: 4,
  matches: 5,
  totalScore: 2100,
  isMe: false,
  ...over,
})

/** API sảnh; ghi lại body các POST và tham số bảng xếp hạng. */
function mockLobby(
  opts: {
    mine?: MyMatch[]
    create?: () => Response
    join?: () => Response
    quick?: () => Response
  } = {},
) {
  const calls = {
    create: [] as unknown[],
    join: [] as unknown[],
    quick: [] as unknown[],
    leaderboard: [] as string[],
  }
  server.use(
    http.get(apiUrl('/api/quiz-battle/subjects'), () =>
      HttpResponse.json([
        { key: 'toan', name: 'Toán', questionCount: 12 },
        { key: 'tieng-anh', name: 'Tiếng Anh', questionCount: 8 },
      ]),
    ),
    http.get(apiUrl('/api/quiz-battle/matches/mine'), () =>
      HttpResponse.json(paged(opts.mine ?? [], 1, 10)),
    ),
    http.get(apiUrl('/api/quiz-battle/leaderboard'), ({ request }) => {
      const period = new URL(request.url).searchParams.get('period') ?? ''
      calls.leaderboard.push(period)
      const items =
        period === 'week'
          ? [entry(), entry({ rank: 2, displayName: 'Lê Minh Anh', isMe: true, wins: 2 })]
          : [entry({ displayName: 'Trần Huy', wins: 9, totalScore: 5100 })]
      return HttpResponse.json(paged(items, 1, 10))
    }),
    http.post(apiUrl('/api/quiz-battle/matches'), async ({ request }) => {
      calls.create.push(await request.json())
      return opts.create?.() ?? HttpResponse.json(ticket())
    }),
    http.post(apiUrl('/api/quiz-battle/matches/join'), async ({ request }) => {
      calls.join.push(await request.json())
      return (
        opts.join?.() ??
        HttpResponse.json(
          ticket({ isHost: false, opponent: { userId: 'u-2', displayName: 'Bảo Ngọc' } }),
        )
      )
    }),
    http.post(apiUrl('/api/quiz-battle/matches/quick'), async ({ request }) => {
      calls.quick.push(await request.json())
      return opts.quick?.() ?? HttpResponse.json(ticket({ isHost: true }))
    }),
  )
  return calls
}

function signInTutor() {
  authStore.setSession(authResponse(tutorUser))
  server.use(
    http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))),
    http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(tutorUser))),
  )
}

describe('Đấu trí — sảnh', () => {
  it('tạo phòng theo môn đã chọn ⇒ sang màn trận', async () => {
    signInStudent()
    const calls = mockLobby()
    const { router } = renderRoute('/dau-tri')
    expect(await screen.findByRole('heading', { level: 1, name: 'Đấu trí' })).toBeInTheDocument()
    await userEvent.click(await screen.findByRole('radio', { name: /Toán/ }))
    await userEvent.click(screen.getByRole('button', { name: 'Tạo phòng' }))
    await waitFor(() => expect(router.state.location.pathname).toBe(`/dau-tri/${MATCH_ID}`))
    expect(calls.create).toEqual([{ subjectKey: 'toan' }])
  })

  it('ghép nhanh với "Trộn mọi môn" ⇒ subjectKey null, đánh dấu phòng ghép nhanh', async () => {
    signInStudent()
    const calls = mockLobby()
    const { router } = renderRoute('/dau-tri')
    expect(await screen.findByRole('radio', { name: 'Trộn mọi môn' })).toBeChecked()
    await userEvent.click(screen.getByRole('button', { name: 'Ghép nhanh' }))
    await waitFor(() => expect(router.state.location.pathname).toBe(`/dau-tri/${MATCH_ID}`))
    expect(calls.quick).toEqual([{ subjectKey: null }])
    expect(router.state.location.state).toEqual({ quick: true })
  })

  it('vào bằng mã: chuẩn hoá chữ hoa; mã sai dạng báo ngay, không gọi API', async () => {
    signInStudent()
    const calls = mockLobby()
    const { router } = renderRoute('/dau-tri')
    const input = await screen.findByLabelText('Mã phòng')
    await userEvent.type(input, 'k7m10x')
    await userEvent.click(screen.getByRole('button', { name: 'Vào phòng' }))
    expect(
      await screen.findByText('Mã gồm 6 ký tự chữ và số (không có I, O, 0, 1).'),
    ).toBeInTheDocument()
    expect(calls.join).toHaveLength(0)

    await userEvent.clear(input)
    await userEvent.type(input, 'k7m 2qx')
    await userEvent.click(screen.getByRole('button', { name: 'Vào phòng' }))
    await waitFor(() => expect(router.state.location.pathname).toBe(`/dau-tri/${MATCH_ID}`))
    expect(calls.join).toEqual([{ code: 'K7M2QX' }])
  })

  it('mã không tồn tại (404) ⇒ lỗi dưới ô mã', async () => {
    signInStudent()
    mockLobby({ join: () => problem(404, 'quiz_battle.match_not_found') })
    renderRoute('/dau-tri')
    await userEvent.type(await screen.findByLabelText('Mã phòng'), 'ZZZZZZ')
    await userEvent.click(screen.getByRole('button', { name: 'Vào phòng' }))
    const input = screen.getByLabelText('Mã phòng')
    await waitFor(() => expect(input).toHaveAttribute('aria-invalid', 'true'))
    expect(
      screen.getByText('Không tìm thấy phòng với mã này. Kiểm tra lại mã nhé.'),
    ).toBeInTheDocument()
  })

  it('tự vào phòng của mình (400) ⇒ thông điệp riêng', async () => {
    signInStudent()
    mockLobby({ join: () => problem(400, 'quiz_battle.cannot_join_own') })
    renderRoute('/dau-tri')
    await userEvent.type(await screen.findByLabelText('Mã phòng'), 'K7M2QX')
    await userEvent.click(screen.getByRole('button', { name: 'Vào phòng' }))
    expect(
      await screen.findByText('Đây là phòng của bạn. Gửi mã cho bạn khác để cùng đấu nhé.'),
    ).toBeInTheDocument()
  })

  it('quá 3 trận đang mở (429) ⇒ cảnh báo tại khối tạo phòng, ở lại sảnh', async () => {
    signInStudent()
    mockLobby({ create: () => problem(429, 'quiz_battle.too_many_open_matches') })
    const { router } = renderRoute('/dau-tri')
    await userEvent.click(await screen.findByRole('button', { name: 'Tạo phòng' }))
    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('Bạn đang có 3 trận chưa xong')
    expect(router.state.location.pathname).toBe('/dau-tri')
  })

  it('lịch sử: kết cục + điểm; phòng đang chờ có nút "Vào lại"', async () => {
    signInStudent()
    mockLobby({
      mine: [
        myMatch(),
        myMatch({
          matchId: 'mm-2',
          code: 'QWERTY',
          status: 'Waiting',
          endReason: null,
          finishedAt: null,
          opponent: null,
          outcome: null,
          opponentScore: null,
          myScore: 0,
        }),
        myMatch({
          matchId: 'mm-3',
          outcome: 'Draw',
          myScore: 300,
          opponentScore: 300,
          subjectKey: null,
        }),
      ],
    })
    renderRoute('/dau-tri')
    const history = await screen.findByRole('region', { name: 'Trận của tôi' })
    const h = within(history)
    expect(await h.findAllByText('với Bảo Ngọc')).toHaveLength(2)
    expect(h.getByText('Thắng')).toBeInTheDocument()
    expect(h.getByText('520 – 380')).toBeInTheDocument()
    expect(h.getByText('Hoà')).toBeInTheDocument()
    expect(h.getByRole('link', { name: 'Vào lại phòng QWERTY' })).toHaveAttribute(
      'href',
      '/dau-tri/mm-2',
    )
  })

  it('bảng xếp hạng: mặc định 7 ngày, hàng của tôi nổi bật; đổi sang "Tất cả"', async () => {
    signInStudent()
    const calls = mockLobby()
    renderRoute('/dau-tri')
    const board = await screen.findByRole('region', { name: 'Bảng xếp hạng' })
    const table = await within(board).findByRole('table', { name: 'Bảng xếp hạng Đấu trí' })
    const meRow = within(table).getByText('Lê Minh Anh').closest('tr')!
    expect(meRow).toHaveAttribute('aria-current', 'true')
    expect(within(meRow).getByText('Bạn')).toBeInTheDocument()
    expect(calls.leaderboard).toContain('week')

    await userEvent.click(within(board).getByRole('tab', { name: 'Tất cả' }))
    expect(await within(board).findByText('Trần Huy')).toBeInTheDocument()
    expect(calls.leaderboard).toContain('all')
  })

  it('bảng xếp hạng lỗi ⇒ trạng thái lỗi có "Thử lại"', async () => {
    signInStudent()
    mockLobby()
    server.use(http.get(apiUrl('/api/quiz-battle/leaderboard'), () => problem(500)))
    renderRoute('/dau-tri')
    const board = await screen.findByRole('region', { name: 'Bảng xếp hạng' })
    expect(await within(board).findByText('Chưa tải được bảng xếp hạng')).toBeInTheDocument()
    expect(within(board).getByRole('button', { name: /Thử lại/ })).toBeInTheDocument()
  })
})

describe('Đấu trí — quyền theo vai trò', () => {
  it('học viên thấy mục "Đấu trí" trong menu', async () => {
    signInStudent()
    mockLobby()
    renderRoute('/dau-tri')
    const nav = await screen.findAllByRole('link', { name: 'Đấu trí' })
    expect(nav[0]).toHaveAttribute('href', '/dau-tri')
  })

  it('gia sư không thấy mục, vào thẳng /dau-tri ⇒ 403', async () => {
    signInTutor()
    renderRoute('/dau-tri')
    expect(
      await screen.findByRole('heading', { name: 'Bạn không có quyền xem trang này' }),
    ).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Đấu trí' })).not.toBeInTheDocument()
  })

  it('gia sư mở màn trận ⇒ 403 (không mở hub)', async () => {
    signInTutor()
    renderRoute(`/dau-tri/${MATCH_ID}`)
    expect(
      await screen.findByRole('heading', { name: 'Bạn không có quyền xem trang này' }),
    ).toBeInTheDocument()
  })

  it('admin: menu dẫn tới ngân hàng câu hỏi, không vào được sảnh học viên', async () => {
    signInAdmin()
    server.use(
      http.get(apiUrl('/api/catalog/subjects'), () => HttpResponse.json([])),
      http.get(apiUrl('/api/admin/quiz-battle/questions'), () => HttpResponse.json(paged([]))),
    )
    renderRoute('/dau-tri')
    expect(
      await screen.findByRole('heading', { name: 'Bạn không có quyền xem trang này' }),
    ).toBeInTheDocument()
    const links = screen.getAllByRole('link', { name: 'Đấu trí' })
    expect(links.every((a) => a.getAttribute('href') === '/quan-tri/dau-tri')).toBe(true)
  })
})
