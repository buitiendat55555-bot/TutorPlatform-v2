import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { MemoryRouter } from 'react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import type { components } from '@/api/generated/schema'
import { fakeHub, hubException } from '@/lib/realtime/FakeHub'
import { hubManager } from '@/lib/realtime/hubManager'
import { authResponse, meResponse, studentUser, tutorUser } from '@/test/fixtures/auth'
import { signInStudent } from '@/test/fixtures/booking'
import { authStore } from '@/features/auth'
import { recordingCtx } from '@/test/canvas'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { Lobby } from './components/Lobby'
import type { Stroke } from './whiteboard/tools'

type Session = components['schemas']['ClassroomSessionDto']

const SESSION_ID = '66666666-6666-4666-8666-666666666666'
const PATH = `/phong-hoc/${SESSION_ID}`

function classroom(over: Partial<Session> = {}): Session {
  const now = Date.now()
  return {
    sessionId: SESSION_ID,
    bookingId: 'b1',
    subjectName: 'Toán',
    startsAt: new Date(now + 5 * 60_000).toISOString(),
    endsAt: new Date(now + 95 * 60_000).toISOString(),
    myRole: 'Student',
    counterpart: { id: tutorUser.id, fullName: tutorUser.fullName },
    iceServers: [{ urls: ['stun:stun.l.google.com:19302'] }],
    fallbackMeetingUrl: 'https://meet.jit.si/tp-demo',
    canJoinFrom: new Date(now - 10 * 60_000).toISOString(),
    canJoinUntil: new Date(now + 125 * 60_000).toISOString(),
    canJoinNow: true,
    isGroup: false,
    capacity: 1,
    ...over,
  }
}

const text = (id: string, value: string): Stroke => ({
  id,
  tool: 'text',
  color: '#1B1F23',
  width: 22,
  points: [[0.1, 0.1]],
  text: value,
})

let canvas: ReturnType<typeof recordingCtx>
const origGetContext = HTMLCanvasElement.prototype.getContext
const origRect = HTMLElement.prototype.getBoundingClientRect

beforeEach(() => {
  canvas = recordingCtx()
  HTMLCanvasElement.prototype.getContext = (() =>
    canvas.ctx) as unknown as typeof HTMLCanvasElement.prototype.getContext
  HTMLElement.prototype.getBoundingClientRect = () =>
    ({ left: 0, top: 0, width: 800, height: 500, right: 800, bottom: 500, x: 0, y: 0 }) as DOMRect
})
afterEach(() => {
  HTMLCanvasElement.prototype.getContext = origGetContext
  HTMLElement.prototype.getBoundingClientRect = origRect
})

const filled = () => canvas.calls.filter((c) => c.fn === 'fillText').map((c) => c.args[0] as string)

function mockSession(body: Session | (() => Response)) {
  server.use(
    http.get(apiUrl(`/api/classroom/sessions/${SESSION_ID}`), () =>
      typeof body === 'function' ? body() : HttpResponse.json(body),
    ),
  )
}

async function enterRoom() {
  await waitFor(() => expect(screen.getByRole('button', { name: 'Vào lớp' })).toBeEnabled())
  await userEvent.click(screen.getByRole('button', { name: 'Vào lớp' }))
  await waitFor(() => expect(hubManager.isConnected('classroom')).toBe(true))
  return fakeHub('classroom')
}

function joinedResult(strokes: Stroke[] = [], withPeer = false) {
  return {
    sessionId: SESSION_ID,
    strokes,
    participants: [
      { userId: studentUser.id, fullName: studentUser.fullName },
      ...(withPeer ? [{ userId: tutorUser.id, fullName: tutorUser.fullName }] : []),
    ],
  }
}

describe('Phòng học', () => {
  it('chưa tới giờ ⇒ sảnh chờ đếm ngược, nút "Vào lớp" bị khoá', async () => {
    signInStudent()
    const opens = new Date(Date.now() + 20 * 60_000).toISOString()
    mockSession(classroom({ canJoinNow: false, canJoinFrom: opens }))
    renderRoute(PATH)
    expect(await screen.findByText(/Buổi học mở lúc/)).toBeInTheDocument()
    expect(screen.getByText(/còn (19|20):\d\d/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Vào lớp' })).toBeDisabled()
    expect(screen.getByRole('link', { name: /Mở link dự phòng/ })).toHaveAttribute(
      'rel',
      'noopener noreferrer',
    )
  })

  it('buổi không còn mở (classroom.session_unavailable) ⇒ "Buổi học đã kết thúc"', async () => {
    signInStudent()
    mockSession(() => problem(400, 'classroom.session_unavailable'))
    renderRoute(PATH)
    expect(await screen.findByRole('heading', { name: 'Buổi học đã kết thúc' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Về lịch học' })).toHaveAttribute(
      'href',
      '/hoc-vien/lich-hoc',
    )
  })

  it('lớp học nhóm ⇒ báo học trên ứng dụng, không mở phòng 1-1', async () => {
    signInStudent()
    mockSession({ ...classroom(), isGroup: true, groupTitle: 'Ôn tập', bookingId: '' } as Session)
    renderRoute(PATH)
    expect(
      await screen.findByRole('heading', { name: 'Lớp học nhóm học trên ứng dụng di động' }),
    ).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Vào lớp' })).not.toBeInTheDocument()
  })

  it('không phải buổi của mình (404) ⇒ trang không tìm thấy', async () => {
    signInStudent()
    mockSession(() => problem(404, 'classroom.session_not_found'))
    renderRoute(PATH)
    expect(await screen.findByRole('heading', { name: 'Không tìm thấy trang' })).toBeInTheDocument()
  })

  it('không có camera vẫn vào lớp được; JoinSession nạp nét sẵn có, bỏ trùng StrokeDrawn', async () => {
    signInStudent()
    mockSession(classroom())
    renderRoute(PATH)
    expect(
      await screen.findByText(/Không tìm thấy camera hoặc micro\. Bạn vẫn vào lớp được/),
    ).toBeInTheDocument()

    const hub = await enterRoom()
    hub.invokeImpl = (method) =>
      method === 'JoinSession' ? joinedResult([text('a', 'Bài 1')]) : undefined
    // Lời gọi JoinSession đầu có thể chạy trước khi gán invokeImpl ⇒ giả lập nối lại để join lại.
    act(() => {
      hub.simulateReconnecting()
      hub.simulateReconnected()
    })
    expect(await screen.findByText('Đối phương chưa vào lớp')).toBeInTheDocument()
    expect(hub.calls('JoinSession').at(-1)!.args).toEqual([SESSION_ID])
    await waitFor(() => expect(filled()).toContain('Bài 1'))

    const before = filled().filter((x) => x === 'Bài 1').length
    act(() =>
      hub.emit('StrokeDrawn', {
        sessionId: SESSION_ID,
        userId: tutorUser.id,
        stroke: text('a', 'Bài 1'),
      }),
    )
    act(() =>
      hub.emit('StrokeDrawn', {
        sessionId: SESSION_ID,
        userId: tutorUser.id,
        stroke: text('b', 'Bài 2'),
      }),
    )
    await waitFor(() => expect(filled()).toContain('Bài 2'))
    // Lần vẽ lại sau khi thêm "Bài 2" chỉ vẽ "Bài 1" một lần (không bị nhân đôi).
    const after = filled()
    const lastRender = after.slice(after.lastIndexOf('Bài 1'))
    expect(lastRender).toEqual(['Bài 1', 'Bài 2'])
    expect(before).toBeGreaterThan(0)

    act(() =>
      hub.emit('PeerJoined', {
        sessionId: SESSION_ID,
        userId: tutorUser.id,
        fullName: tutorUser.fullName,
      }),
    )
    await waitFor(() =>
      expect(screen.queryByText('Đối phương chưa vào lớp')).not.toBeInTheDocument(),
    )
  })

  it('vẽ ⇒ DrawStroke; hoàn tác ⇒ UndoStroke đúng id; xoá bảng có xác nhận ⇒ ClearBoard', async () => {
    signInStudent()
    mockSession(classroom())
    renderRoute(PATH)
    const hub = await enterRoom()
    hub.invokeImpl = (method) => (method === 'JoinSession' ? joinedResult([], true) : undefined)
    act(() => {
      hub.simulateReconnecting()
      hub.simulateReconnected()
    })
    const board = await screen.findByTestId('board-input')
    await waitFor(() => expect(screen.getByRole('button', { name: /^Bút$/ })).toBeEnabled())

    fireEvent.pointerDown(board, { clientX: 80, clientY: 50, pointerId: 1, button: 0 })
    fireEvent.pointerMove(board, { clientX: 160, clientY: 100, pointerId: 1 })
    fireEvent.pointerMove(board, { clientX: 240, clientY: 150, pointerId: 1 })
    fireEvent.pointerUp(board, { pointerId: 1 })

    await waitFor(() => expect(hub.calls('DrawStroke')).toHaveLength(1))
    const [sid, stroke] = hub.calls('DrawStroke')[0]!.args as [string, Stroke]
    expect(sid).toBe(SESSION_ID)
    expect(stroke).toMatchObject({ tool: 'pen', color: '#1B1F23', width: 3 })
    expect(stroke.points[0]).toEqual([0.1, 0.1])
    expect(stroke.points.at(-1)).toEqual([0.3, 0.3])
    expect(stroke.id).toMatch(/^[A-Za-z0-9_.:-]{1,64}$/)

    await userEvent.click(screen.getByRole('button', { name: 'Hoàn tác' }))
    await waitFor(() => expect(hub.calls('UndoStroke')).toHaveLength(1))
    expect(hub.calls('UndoStroke')[0]!.args).toEqual([SESSION_ID, stroke.id])

    await userEvent.click(screen.getByRole('button', { name: 'Xoá bảng' }))
    const dialog = await screen.findByRole('alertdialog')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Xoá bảng' }))
    await waitFor(() => expect(hub.calls('ClearBoard')).toHaveLength(1))
  })

  it('vượt trần kết nối trong phòng ⇒ thông điệp tiếng Việt', async () => {
    signInStudent()
    mockSession(classroom())
    renderRoute(PATH)
    const hub = await enterRoom()
    hub.invokeImpl = (method) => {
      if (method === 'JoinSession') throw hubException('classroom.too_many_connections')
      return undefined
    }
    act(() => {
      hub.simulateReconnecting()
      hub.simulateReconnected()
    })
    expect(
      await screen.findByText('Bạn đang mở quá nhiều kết nối. Đóng bớt tab rồi thử lại.'),
    ).toBeInTheDocument()
  })

  it('sảnh chờ: hộp xin quyền bỏ ngỏ ⇒ không báo "bị từ chối", có nút thử lại', async () => {
    const retry = vi.fn()
    render(
      <MemoryRouter>
        <Lobby
          canJoinFrom={new Date().toISOString()}
          now={Date.now()}
          canJoin
          checking={false}
          stream={null}
          problem="pending"
          fallbackUrl={null}
          backTo="/hoc-vien/lich-hoc"
          onJoin={() => {}}
          onRetryDevices={retry}
        />
      </MemoryRouter>,
    )
    expect(screen.getByText(/vẫn đang chờ bạn cho phép camera\/micro/)).toBeInTheDocument()
    expect(screen.queryByText(/chưa được cấp quyền/)).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Vào lớp' })).toBeEnabled()
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại camera/micro' }))
    expect(retry).toHaveBeenCalled()
  })

  it('sảnh chờ: phiếu buổi học hiện môn, đối phương và giờ (giờ Việt Nam)', () => {
    render(
      <MemoryRouter>
        <Lobby
          canJoinFrom="2026-11-15T02:45:00Z"
          now={Date.parse('2026-11-15T02:50:00Z')}
          canJoin
          checking={false}
          stream={null}
          problem={null}
          fallbackUrl={null}
          backTo="/hoc-vien/lich-hoc"
          onJoin={() => {}}
          session={{
            subjectName: 'Toán',
            counterpartName: 'Nguyễn Thị Lan',
            startsAt: '2026-11-15T03:00:00Z',
            endsAt: '2026-11-15T04:30:00Z',
          }}
        />
      </MemoryRouter>,
    )
    expect(screen.getByText('Toán · Nguyễn Thị Lan')).toBeInTheDocument()
    expect(screen.getByText(/10:00–11:30/)).toBeInTheDocument()
  })

  describe('chia sẻ màn hình', () => {
    const origMediaDevices = Object.getOwnPropertyDescriptor(navigator, 'mediaDevices')
    const origMediaStream = globalThis.MediaStream
    let screen$: { stop: ReturnType<typeof vi.fn>; listeners: Map<string, () => void> }

    beforeEach(() => {
      const listeners = new Map<string, () => void>()
      screen$ = { stop: vi.fn(), listeners }
      const track = {
        kind: 'video',
        stop: screen$.stop,
        addEventListener: (type: string, fn: () => void) => listeners.set(type, fn),
        removeEventListener: (type: string, fn: () => void) => {
          if (listeners.get(type) === fn) listeners.delete(type)
        },
      }
      Object.defineProperty(navigator, 'mediaDevices', {
        configurable: true,
        value: {
          getUserMedia: () => Promise.reject(new DOMException('no device', 'NotFoundError')),
          getDisplayMedia: async () => ({ getVideoTracks: () => [track] }),
        },
      })
      globalThis.MediaStream = class {
        tracks: unknown[]
        constructor(tracks: unknown[] = []) {
          this.tracks = tracks
        }
        getTracks() {
          return this.tracks
        }
        getVideoTracks() {
          return this.tracks
        }
        getAudioTracks() {
          return []
        }
      } as unknown as typeof MediaStream
    })
    afterEach(() => {
      if (origMediaDevices) Object.defineProperty(navigator, 'mediaDevices', origMediaDevices)
      else delete (navigator as { mediaDevices?: unknown }).mediaDevices
      globalThis.MediaStream = origMediaStream
    })

    async function startSharing() {
      signInStudent()
      mockSession(classroom())
      const view = renderRoute(PATH)
      const hub = await enterRoom()
      hub.invokeImpl = (method) => (method === 'JoinSession' ? joinedResult([], true) : undefined)
      await userEvent.click(await screen.findByRole('button', { name: 'Chia sẻ màn hình' }))
      await screen.findByRole('button', { name: 'Dừng chia sẻ' })
      expect(screen$.listeners.has('ended')).toBe(true)
      return view
    }

    it('rời trang (unmount) khi đang chia sẻ ⇒ dừng track và gỡ listener "ended"', async () => {
      const { unmount } = await startSharing()
      unmount()
      expect(screen$.stop).toHaveBeenCalled()
      expect(screen$.listeners.has('ended')).toBe(false)
    })

    it('bấm "Rời lớp" khi đang chia sẻ ⇒ dừng track', async () => {
      await startSharing()
      await userEvent.click(screen.getByRole('button', { name: 'Rời lớp' }))
      await waitFor(() => expect(screen$.stop).toHaveBeenCalled())
      expect(screen$.listeners.has('ended')).toBe(false)
    })
  })

  it('buổi bị huỷ giữa giờ (session_unavailable khi thao tác) ⇒ màn kết thúc', async () => {
    signInStudent()
    mockSession(classroom())
    renderRoute(PATH)
    const hub = await enterRoom()
    hub.invokeImpl = (method) => {
      if (method === 'JoinSession') return joinedResult([], true)
      if (method === 'SaveSnapshot') throw hubException('classroom.session_unavailable')
      return undefined
    }
    act(() => {
      hub.simulateReconnecting()
      hub.simulateReconnected()
    })
    await waitFor(() => expect(screen.getByRole('button', { name: 'Lưu ảnh' })).toBeEnabled())
    await userEvent.click(screen.getByRole('button', { name: 'Lưu ảnh' }))
    expect(await screen.findByRole('heading', { name: 'Buổi học đã kết thúc' })).toBeInTheDocument()
  })
})

function signInTutor() {
  authStore.setSession(authResponse(tutorUser))
  server.use(
    http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))),
    http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(tutorUser))),
  )
}

describe('Công cụ lớp trên web (gia sư)', () => {
  it('đặt đồng hồ giải lao, thấy cảm xúc + mức hiểu bài, hạ tay học viên', async () => {
    signInTutor()
    mockSession(
      classroom({
        myRole: 'Tutor',
        counterpart: { id: studentUser.id, fullName: studentUser.fullName },
      }),
    )
    renderRoute(PATH)
    const hub = await enterRoom()
    expect(await screen.findByRole('heading', { name: 'Công cụ lớp' })).toBeInTheDocument()
    expect(screen.getByText(/Chưa bật đồng hồ/)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: '25 / 5 phút' }))
    await waitFor(() => expect(hub.calls('SetBreakTimer')).toHaveLength(1))
    expect(hub.calls('SetBreakTimer')[0]!.args).toEqual([
      SESSION_ID,
      { studyMinutes: 25, breakMinutes: 5 },
    ])

    const now = new Date().toISOString()
    act(() =>
      hub.emit('BreakTimerChanged', {
        sessionId: SESSION_ID,
        running: true,
        studyMinutes: 25,
        breakMinutes: 5,
        startedAt: now,
        setByUserId: tutorUser.id,
        serverNow: now,
        revision: 1,
      }),
    )
    expect(await screen.findByText('Đang học')).toBeInTheDocument()
    expect(screen.getByText(/^(25:00|24:5\d)$/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Dừng đồng hồ' })).toBeInTheDocument()

    expect(screen.getByText('Chưa có tín hiệu')).toBeInTheDocument()
    act(() => {
      hub.emit('ReactionReceived', {
        sessionId: SESSION_ID,
        fromUserId: studentUser.id,
        kind: 'understood',
        at: now,
      })
      hub.emit('ReactionReceived', {
        sessionId: SESSION_ID,
        fromUserId: studentUser.id,
        kind: 'raise_hand',
        at: now,
      })
    })
    expect(await screen.findByText('67%')).toBeInTheDocument()
    expect(screen.getByRole('meter', { name: 'Mức hiểu bài' })).toHaveAttribute(
      'aria-valuenow',
      '67',
    )
    expect(screen.getByText(`${studentUser.fullName} đang giơ tay`)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Hạ tay' }))
    await waitFor(() =>
      expect(hub.calls('SendReaction').at(-1)!.args).toEqual([SESSION_ID, 'lower_hand']),
    )
    await waitFor(() =>
      expect(screen.queryByText(`${studentUser.fullName} đang giơ tay`)).not.toBeInTheDocument(),
    )
  })

  it('học viên: chỉ thấy đồng hồ khi đang chạy, không có nút đặt', async () => {
    signInStudent()
    mockSession(classroom())
    renderRoute(PATH)
    const hub = await enterRoom()
    await waitFor(() => expect(hub.calls('JoinSession').length).toBeGreaterThan(0))
    expect(screen.queryByRole('heading', { name: 'Công cụ lớp' })).not.toBeInTheDocument()
    const now = new Date().toISOString()
    act(() =>
      hub.emit('BreakTimerChanged', {
        sessionId: SESSION_ID,
        running: true,
        studyMinutes: 1,
        breakMinutes: 1,
        startedAt: now,
        setByUserId: tutorUser.id,
        serverNow: now,
        revision: 1,
      }),
    )
    expect(await screen.findByRole('heading', { name: 'Đồng hồ của lớp' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: '25 / 5 phút' })).not.toBeInTheDocument()
  })
})

vi.setConfig({ testTimeout: 15_000 })
