import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { recordingCtx } from '@/test/canvas'

import { formatCountdown } from './time'
import { PeerSession, type OutgoingSignal } from './webrtc/peerSession'
import { boardReducer } from './whiteboard/boardState'
import { BOARD_PAPER } from './whiteboard/palette'
import {
  drawStroke,
  normalizePoint,
  renderBoard,
  splitPoints,
  strokeWidthPx,
} from './whiteboard/renderer'
import { createPointBatcher, createRateLimitedQueue } from './whiteboard/strokeBatcher'
import type { Stroke } from './whiteboard/tools'

const stroke = (over: Partial<Stroke> = {}): Stroke => ({
  id: 's1',
  tool: 'pen',
  color: '#0F5C4D',
  width: 3,
  points: [
    [0, 0],
    [0.5, 0.5],
    [1, 1],
  ],
  ...over,
})

describe('renderer', () => {
  it('chuẩn hoá toạ độ 0..1, kẹp ngoài khung, làm tròn 4 chữ số', () => {
    const rect = { left: 100, top: 50, width: 800, height: 500 }
    expect(normalizePoint(500, 300, rect)).toEqual([0.5, 0.5])
    expect(normalizePoint(50, 900, rect)).toEqual([0, 1])
    expect(normalizePoint(100 + 800 / 3, 50, rect)).toEqual([0.3333, 0])
  })

  it('độ dày theo phần nghìn chiều rộng bảng', () => {
    expect(strokeWidthPx(3, 1000)).toBe(3)
    expect(strokeWidthPx(3, 2000)).toBe(6)
    expect(strokeWidthPx(1, 100)).toBe(1)
  })

  it('vẽ nét bút theo pixel của canvas', () => {
    const { ctx, calls } = recordingCtx()
    drawStroke(ctx, stroke(), 800, 500)
    expect(calls.filter((c) => c.fn === 'moveTo')[0]!.args).toEqual([0, 0])
    expect(calls.filter((c) => c.fn === 'lineTo').map((c) => c.args)).toEqual([
      [400, 250],
      [800, 500],
    ])
    expect(calls.find((c) => c.fn === 'stroke')!.style).toBe('#0F5C4D')
  })

  it('bút dạ trong suốt, tẩy dùng màu giấy, hình chữ nhật/elip từ 2 điểm', () => {
    const { ctx, calls } = recordingCtx()
    drawStroke(ctx, stroke({ tool: 'highlighter' }), 100, 100)
    expect(calls.find((c) => c.fn === 'stroke')!.alpha).toBeCloseTo(0.35)
    drawStroke(ctx, stroke({ tool: 'eraser', color: '#B42318' }), 100, 100)
    expect(calls.filter((c) => c.fn === 'stroke')[1]!.style).toBe(BOARD_PAPER)
    drawStroke(
      ctx,
      stroke({
        tool: 'rect',
        points: [
          [0.5, 0.5],
          [0.1, 0.2],
        ],
      }),
      100,
      100,
    )
    expect(calls.find((c) => c.fn === 'rect')!.args).toEqual([10, 20, 40, 30])
  })

  it('chữ vẽ bằng fillText nguyên văn (không HTML)', () => {
    const { ctx, calls } = recordingCtx()
    drawStroke(
      ctx,
      stroke({ tool: 'text', points: [[0.1, 0.1]], text: '<img src=x onerror=1>' }),
      1000,
      600,
    )
    expect(calls.find((c) => c.fn === 'fillText')!.args).toEqual(['<img src=x onerror=1>', 100, 60])
  })

  it('vẽ lại cả bảng: phủ nền giấy rồi vẽ từng nét', () => {
    const { ctx, calls } = recordingCtx()
    renderBoard(ctx, [stroke(), stroke({ id: 's2' })], 200, 100)
    expect(calls[1]).toMatchObject({ fn: 'fillRect', args: [0, 0, 200, 100], style: BOARD_PAPER })
    expect(calls.filter((c) => c.fn === 'stroke')).toHaveLength(2)
  })

  it('cắt nét > 2000 điểm thành nhiều đoạn liền nhau', () => {
    const points = Array.from({ length: 4500 }, (_, i) => [i / 4500, 0] as [number, number])
    const parts = splitPoints(points, 2000)
    expect(parts.map((p) => p.length)).toEqual([2000, 2000, 502])
    expect(parts[1]![0]).toEqual(parts[0]![1999])
    expect(splitPoints(points.slice(0, 10), 2000)).toHaveLength(1)
  })
})

describe('giới hạn tốc độ', () => {
  beforeEach(() => vi.useFakeTimers())
  afterEach(() => vi.useRealTimers())

  it('hàng đợi gửi ≤ 50 sự kiện mỗi giây, phần thừa hoãn chứ không bỏ', () => {
    const sent: number[] = []
    const q = createRateLimitedQueue<number>((n) => sent.push(n), 50)
    for (let i = 0; i < 120; i++) q.push(i)
    expect(sent).toHaveLength(50)
    vi.advanceTimersByTime(999)
    expect(sent).toHaveLength(50)
    vi.advanceTimersByTime(1)
    expect(sent).toHaveLength(100)
    vi.advanceTimersByTime(1000)
    expect(sent).toEqual(Array.from({ length: 120 }, (_, i) => i))
  })

  it('gộp điểm theo khung hình', () => {
    const frames: [number, number][][] = []
    let cb: (() => void) | null = null
    const b = createPointBatcher(
      (pts) => frames.push(pts),
      (f) => {
        cb = f
        return 1
      },
      () => {},
    )
    b.add([0, 0])
    b.add([0.1, 0.1])
    b.add([0.2, 0.2])
    expect(frames).toHaveLength(0)
    cb!()
    expect(frames).toEqual([
      [
        [0, 0],
        [0.1, 0.1],
        [0.2, 0.2],
      ],
    ])
  })
})

describe('trạng thái bảng', () => {
  it('bỏ trùng nét theo id (vừa trong JoinSession vừa tới qua StrokeDrawn)', () => {
    let s = boardReducer([], { type: 'reset', strokes: [stroke(), stroke()] })
    expect(s).toHaveLength(1)
    s = boardReducer(s, { type: 'add', stroke: stroke() })
    expect(s).toHaveLength(1)
    s = boardReducer(s, { type: 'add', stroke: stroke({ id: 's2' }) })
    s = boardReducer(s, { type: 'remove', ids: ['s1'] })
    expect(s.map((x) => x.id)).toEqual(['s2'])
    expect(boardReducer(s, { type: 'clear' })).toEqual([])
  })

  it('đếm ngược', () => {
    expect(formatCountdown(750_000)).toBe('12:30')
    expect(formatCountdown(3_909_000)).toBe('1:05:09')
    expect(formatCountdown(-5)).toBe('0:00')
  })
})

/** RTCPeerConnection giả đủ cho perfect negotiation. */
class FakePc {
  signalingState: RTCSignalingState = 'stable'
  connectionState = 'new'
  localDescription: RTCSessionDescriptionInit | null = null
  remoteDescription: RTCSessionDescriptionInit | null = null
  onnegotiationneeded: (() => void) | null = null
  onicecandidate: ((e: { candidate: RTCIceCandidateInit | null }) => void) | null = null
  ontrack: unknown = null
  onconnectionstatechange: unknown = null
  added: RTCIceCandidateInit[] = []
  transceivers: string[] = []
  closed = false

  async setLocalDescription() {
    await Promise.resolve()
    if (this.signalingState === 'have-remote-offer') {
      this.localDescription = { type: 'answer', sdp: 'answer-sdp' }
      this.signalingState = 'stable'
    } else {
      this.localDescription = { type: 'offer', sdp: 'offer-sdp' }
      this.signalingState = 'have-local-offer'
    }
  }
  async setRemoteDescription(d: RTCSessionDescriptionInit) {
    await new Promise((r) => setTimeout(r, 5))
    if (d.type === 'offer') {
      // Rollback ngầm khi đang có offer của mình (trình duyệt hiện đại).
      this.signalingState = 'have-remote-offer'
    } else this.signalingState = 'stable'
    this.remoteDescription = d
  }
  async addIceCandidate(c: RTCIceCandidateInit) {
    if (!this.remoteDescription) throw new Error('No remote description')
    this.added.push(c)
  }
  addTrack() {}
  addTransceiver(kind: string) {
    this.transceivers.push(kind)
  }
  getSenders() {
    return []
  }
  close() {
    this.closed = true
  }
}

function session(polite: boolean) {
  const sent: OutgoingSignal[] = []
  const pc = new FakePc()
  const s = new PeerSession({
    polite,
    iceServers: [],
    send: (x) => sent.push(x),
    onRemoteStream: () => {},
    onState: () => {},
    createConnection: () => pc as unknown as RTCPeerConnection,
  })
  return { s, pc, sent }
}

describe('PeerSession (perfect negotiation)', () => {
  it('không có camera ⇒ thêm transceiver recvonly; negotiationneeded ⇒ gửi offer qua SendSignal', async () => {
    const { s, pc, sent } = session(true)
    s.attachLocal(null)
    expect(pc.transceivers).toEqual(['audio', 'video'])
    await (pc.onnegotiationneeded as () => Promise<void>)()
    expect(sent).toEqual([
      { type: 'offer', payload: { description: { type: 'offer', sdp: 'offer-sdp' } } },
    ])
  })

  it('nhận offer ⇒ trả answer; ICE tới ngay sau offer vẫn được thêm (xử lý tuần tự)', async () => {
    const { s, pc, sent } = session(true)
    const offer = s.handleSignal('offer', { description: { type: 'offer', sdp: 'x' } })
    const ice = s.handleSignal('ice', { candidate: { candidate: 'c1', sdpMid: '0' } })
    await Promise.all([offer, ice])
    expect(sent.at(-1)).toMatchObject({ type: 'answer' })
    expect(pc.added).toEqual([{ candidate: 'c1', sdpMid: '0' }])
  })

  it('va chạm offer: bên impolite (gia sư) bỏ qua, bên polite (học viên) nhường và trả lời', async () => {
    const tutor = session(false)
    tutor.pc.signalingState = 'have-local-offer'
    await tutor.s.handleSignal('offer', { description: { type: 'offer', sdp: 'from-student' } })
    expect(tutor.pc.remoteDescription).toBeNull()
    expect(tutor.sent).toEqual([])

    const student = session(true)
    student.pc.signalingState = 'have-local-offer'
    await student.s.handleSignal('offer', { description: { type: 'offer', sdp: 'from-tutor' } })
    expect(student.pc.remoteDescription).toMatchObject({ sdp: 'from-tutor' })
    expect(student.sent.at(-1)).toMatchObject({ type: 'answer' })
  })

  it('gác máy ⇒ gửi hangup và đóng; nhận hangup ⇒ đóng không gửi lại', async () => {
    const a = session(true)
    a.s.hangup()
    expect(a.sent).toEqual([{ type: 'hangup' }])
    expect(a.pc.closed).toBe(true)
    const b = session(false)
    await b.s.handleSignal('hangup', null)
    expect(b.pc.closed).toBe(true)
    expect(b.sent).toEqual([])
  })
})
