import { act, renderHook } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'

import { getLocalMedia } from './webrtc/media'
import { PeerSession, type OutgoingSignal } from './webrtc/peerSession'
import { usePeerConnection } from './webrtc/usePeerConnection'

/** RTCPeerConnection giả (rút gọn) cho các ca biên của phiên P2P. */
class FakePc {
  signalingState: RTCSignalingState = 'stable'
  connectionState = 'new'
  localDescription: RTCSessionDescriptionInit | null = null
  remoteDescription: RTCSessionDescriptionInit | null = null
  onnegotiationneeded: (() => void) | null = null
  onicecandidate: unknown = null
  ontrack: unknown = null
  onconnectionstatechange: unknown = null
  transceivers: ReturnType<typeof fakeTransceiver>[] = []
  closed = false

  async setLocalDescription() {
    if (this.signalingState === 'have-remote-offer') {
      this.localDescription = { type: 'answer', sdp: 'answer-sdp' }
      this.signalingState = 'stable'
    } else {
      this.localDescription = { type: 'offer', sdp: 'offer-sdp' }
      this.signalingState = 'have-local-offer'
    }
  }
  async setRemoteDescription(d: RTCSessionDescriptionInit) {
    this.signalingState = d.type === 'offer' ? 'have-remote-offer' : 'stable'
    this.remoteDescription = d
  }
  async addIceCandidate() {}
  addTrack() {}
  addTransceiver() {}
  getTransceivers() {
    return this.transceivers
  }
  close() {
    this.closed = true
  }
}

/** Transceiver giả: `receiver.track.kind` cố định theo loại, sender có thể chưa có track. */
function fakeTransceiver(kind: 'audio' | 'video', direction: RTCRtpTransceiverDirection) {
  const sender = {
    track: null as MediaStreamTrack | null,
    replaceTrack: vi.fn(async (t: MediaStreamTrack | null) => {
      sender.track = t
    }),
  }
  return { direction, receiver: { track: { kind } }, sender }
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

const screenTrack = { kind: 'video', id: 'screen' } as unknown as MediaStreamTrack

describe('PeerSession.replaceVideoTrack', () => {
  it('vào lớp không camera (recvonly): chọn transceiver video theo receiver, chuyển sendrecv', async () => {
    const { s, pc } = session(true)
    const audio = fakeTransceiver('audio', 'recvonly')
    const video = fakeTransceiver('video', 'recvonly')
    pc.transceivers = [audio, video]
    await s.replaceVideoTrack(screenTrack)
    expect(audio.sender.replaceTrack).not.toHaveBeenCalled()
    expect(video.sender.replaceTrack).toHaveBeenCalledWith(screenTrack)
    expect(video.direction).toBe('sendrecv')
  })

  it('đã có camera (sendrecv): chỉ thay track, giữ hướng; về null không đổi hướng', async () => {
    const { s, pc } = session(true)
    const video = fakeTransceiver('video', 'sendrecv')
    pc.transceivers = [fakeTransceiver('audio', 'sendrecv'), video]
    await s.replaceVideoTrack(screenTrack)
    await s.replaceVideoTrack(null)
    expect(video.sender.replaceTrack).toHaveBeenLastCalledWith(null)
    expect(video.direction).toBe('sendrecv')
  })

  it('trình duyệt không thay được track ⇒ ném lỗi cho bên gọi (để báo toast)', async () => {
    const { s, pc } = session(true)
    const video = fakeTransceiver('video', 'sendrecv')
    video.sender.replaceTrack.mockRejectedValueOnce(new Error('InvalidModificationError'))
    pc.transceivers = [video]
    await expect(s.replaceVideoTrack(screenTrack)).rejects.toThrow()
  })
})

describe('PeerSession: answer và cờ isSettingRemoteAnswerPending', () => {
  it('answer lạc (không chờ answer) bị bỏ qua', async () => {
    const { s, pc } = session(true)
    await s.handleSignal('answer', { description: { type: 'answer', sdp: 'stray' } })
    expect(pc.remoteDescription).toBeNull()
  })

  it('setRemoteDescription(answer) lỗi ⇒ hạ cờ: offer va chạm sau đó vẫn bị bên impolite bỏ qua', async () => {
    const { s, pc, sent } = session(false)
    pc.signalingState = 'have-local-offer'
    pc.setRemoteDescription = async () => {
      throw new Error('boom')
    }
    await expect(
      s.handleSignal('answer', { description: { type: 'answer', sdp: 'bad' } }),
    ).rejects.toThrow('boom')
    // Cờ còn bật ⇒ offer tới lúc have-local-offer bị coi nhầm là "sẵn sàng" và được trả lời.
    await s.handleSignal('offer', { description: { type: 'offer', sdp: 'collide' } })
    expect(sent).toEqual([])
  })
})

describe('getLocalMedia', () => {
  const orig = Object.getOwnPropertyDescriptor(navigator, 'mediaDevices')
  afterEach(() => {
    if (orig) Object.defineProperty(navigator, 'mediaDevices', orig)
    else delete (navigator as { mediaDevices?: unknown }).mediaDevices
    vi.useRealTimers()
  })
  function mockGetUserMedia(impl: () => Promise<MediaStream>) {
    Object.defineProperty(navigator, 'mediaDevices', {
      configurable: true,
      value: { getUserMedia: vi.fn(impl) },
    })
  }
  function fakeStream() {
    const track = { stop: vi.fn() }
    return { stream: { getTracks: () => [track] } as unknown as MediaStream, track }
  }
  function deferred() {
    let resolve: (s: MediaStream) => void = () => {}
    const promise = new Promise<MediaStream>((r) => {
      resolve = r
    })
    return { promise, resolve }
  }

  it('xong trước hạn ⇒ huỷ hẹn giờ (không còn timer treo)', async () => {
    vi.useFakeTimers()
    const { stream } = fakeStream()
    mockGetUserMedia(async () => stream)
    const result = await getLocalMedia({ timeoutMs: 8000 })
    expect(result).toEqual({ stream, problem: null })
    expect(vi.getTimerCount()).toBe(0)
  })

  it('hộp xin quyền bỏ ngỏ ⇒ "pending" (không phải "bị từ chối"); cấp muộn ⇒ onLate nhận luồng', async () => {
    vi.useFakeTimers()
    const { stream, track } = fakeStream()
    const grant = deferred()
    mockGetUserMedia(() => grant.promise)
    const onLate = vi.fn()
    const pending = getLocalMedia({ timeoutMs: 100, onLate })
    await vi.advanceTimersByTimeAsync(100)
    expect(await pending).toEqual({ stream: null, problem: 'pending' })
    grant.resolve(stream)
    await vi.waitFor(() => expect(onLate).toHaveBeenCalledWith({ stream, problem: null }))
    expect(track.stop).not.toHaveBeenCalled()
  })

  it('cấp muộn mà không có onLate ⇒ tắt luồng thừa', async () => {
    vi.useFakeTimers()
    const { stream, track } = fakeStream()
    const grant = deferred()
    mockGetUserMedia(() => grant.promise)
    const pending = getLocalMedia({ timeoutMs: 100 })
    await vi.advanceTimersByTimeAsync(100)
    await pending
    grant.resolve(stream)
    await vi.waitFor(() => expect(track.stop).toHaveBeenCalled())
  })
})

describe('usePeerConnection', () => {
  function setup(active: boolean) {
    const pcs: FakePc[] = []
    const hook = renderHook(
      (props: { active: boolean; epoch?: number }) =>
        usePeerConnection({
          sessionId: 's1',
          active: props.active,
          epoch: props.epoch,
          polite: true,
          iceServers: [],
          localStream: null,
          createConnection: () => {
            const pc = new FakePc()
            pcs.push(pc)
            return pc as unknown as RTCPeerConnection
          },
        }),
      { initialProps: { active } as { active: boolean; epoch?: number } },
    )
    return { ...hook, pcs }
  }

  it('ICE/answer tới khi chưa có phiên (đã gác máy/đối phương rời) ⇒ bỏ qua, không tạo phiên', async () => {
    const { result, pcs } = setup(false)
    await act(() => result.current.handleSignal('ice', { candidate: { candidate: 'late' } }))
    await act(() =>
      result.current.handleSignal('answer', { description: { type: 'answer', sdp: 'a' } }),
    )
    expect(pcs).toHaveLength(0)
  })

  it('gác máy rồi nhận ICE muộn ⇒ không dựng lại phiên', async () => {
    const { result, pcs } = setup(true)
    expect(pcs).toHaveLength(1)
    act(() => result.current.hangup())
    await act(() => result.current.handleSignal('ice', { candidate: { candidate: 'late' } }))
    expect(pcs).toHaveLength(1)
    expect(pcs[0]!.closed).toBe(true)
  })

  it('epoch đổi khi đang active (đối phương đổi thiết bị giữ video) ⇒ đóng phiên cũ, dựng phiên mới', () => {
    const { pcs, rerender } = setup(true)
    expect(pcs).toHaveLength(1)
    rerender({ active: true, epoch: 1 })
    expect(pcs).toHaveLength(2)
    expect(pcs[0]!.closed).toBe(true)
    expect(pcs[1]!.closed).toBe(false)
  })

  it('offer mở phiên; unmount ⇒ đóng cả phiên tạo từ offer khi chưa "active"', async () => {
    const { result, pcs, unmount } = setup(false)
    await act(() =>
      result.current.handleSignal('offer', { description: { type: 'offer', sdp: 'x' } }),
    )
    expect(pcs).toHaveLength(1)
    unmount()
    expect(pcs[0]!.closed).toBe(true)
  })
})

describe('usePeerConnection — thiết bị bị thay video', () => {
  it('hangup lý do displaced ⇒ displaced; offer mới ⇒ hết', async () => {
    const { result } = renderHook(() =>
      usePeerConnection({
        sessionId: 's1',
        active: true,
        polite: true,
        iceServers: [],
        localStream: null,
        createConnection: () => new FakePc() as unknown as RTCPeerConnection,
      }),
    )
    await act(() => result.current.handleSignal('hangup', { reason: 'displaced' }))
    expect(result.current.displaced).toBe(true)
    await act(() => result.current.handleSignal('hangup', null))
    expect(result.current.displaced).toBe(true)
    await act(() =>
      result.current.handleSignal('offer', { description: { type: 'offer', sdp: 'x' } }),
    )
    expect(result.current.displaced).toBe(false)
  })
})
