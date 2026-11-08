/**
 * Một phiên WebRTC P2P 1-1 theo mô hình **perfect negotiation** (W10, MDN "Perfect negotiation"):
 * hai bên đều có thể tạo offer khi `negotiationneeded`; va chạm offer thì bên `polite` (học viên)
 * nhường — rollback và nhận offer của đối phương; bên `impolite` (gia sư) bỏ qua offer đến.
 * Tín hiệu đi qua `ClassroomHub.SendSignal` (`offer/answer/ice/hangup`), không thư viện ngoài.
 */

export type SignalType = 'offer' | 'answer' | 'ice' | 'hangup'

export interface OutgoingSignal {
  type: SignalType
  payload?: unknown
}

export type PeerState = 'idle' | 'connecting' | 'connected' | 'disconnected' | 'failed' | 'closed'

export interface PeerSessionOptions {
  polite: boolean
  iceServers: RTCIceServer[]
  send: (signal: OutgoingSignal) => void
  onRemoteStream: (stream: MediaStream | null) => void
  onState: (state: PeerState) => void
  /** Thay `RTCPeerConnection` trong test. */
  createConnection?: (config: RTCConfiguration) => RTCPeerConnection
}

type DescriptionPayload = { description: RTCSessionDescriptionInit }
type IcePayload = { candidate: RTCIceCandidateInit | null }

function isDescription(p: unknown): p is DescriptionPayload {
  return !!p && typeof p === 'object' && 'description' in p
}

export class PeerSession {
  private pc: RTCPeerConnection
  private makingOffer = false
  private ignoreOffer = false
  private isSettingRemoteAnswerPending = false
  private readonly opts: PeerSessionOptions
  private remote: MediaStream | null = null
  private closed = false

  constructor(opts: PeerSessionOptions) {
    this.opts = opts
    const create = opts.createConnection ?? ((c) => new RTCPeerConnection(c))
    this.pc = create({ iceServers: opts.iceServers })

    this.pc.onnegotiationneeded = async () => {
      try {
        this.makingOffer = true
        await this.pc.setLocalDescription()
        const description = this.pc.localDescription
        if (description)
          this.opts.send({
            type: 'offer',
            payload: { description: description.toJSON?.() ?? description },
          })
      } catch {
        // Trạng thái đổi giữa chừng (đối phương vừa gửi offer) — vòng đàm phán sau sẽ xử lý.
      } finally {
        this.makingOffer = false
      }
    }
    this.pc.onicecandidate = ({ candidate }) => {
      if (candidate)
        this.opts.send({ type: 'ice', payload: { candidate: candidate.toJSON?.() ?? candidate } })
    }
    this.pc.ontrack = ({ track, streams }) => {
      const stream = streams[0] ?? this.remote ?? new MediaStream()
      if (!streams[0] && !stream.getTracks().includes(track)) stream.addTrack(track)
      this.remote = stream
      // Bọc mới để React thấy thay đổi khi track thứ hai (audio/video) tới.
      this.opts.onRemoteStream(new MediaStream(stream.getTracks()))
    }
    this.pc.onconnectionstatechange = () => {
      const s = this.pc.connectionState
      this.opts.onState(
        s === 'new' ? 'connecting' : s === 'connecting' ? 'connecting' : (s as PeerState),
      )
      if (s === 'failed') this.pc.restartIce?.()
    }
    this.opts.onState('connecting')
  }

  /**
   * Gắn media của mình. Không có track nào (không camera/mic) ⇒ vẫn thêm transceiver recvonly để
   * `negotiationneeded` xảy ra và nhận được video đối phương.
   */
  attachLocal(stream: MediaStream | null) {
    const tracks = stream?.getTracks() ?? []
    const kinds = new Set(tracks.map((t) => t.kind))
    for (const track of tracks) this.pc.addTrack(track, stream!)
    if (!kinds.has('audio')) this.pc.addTransceiver('audio', { direction: 'recvonly' })
    if (!kinds.has('video')) this.pc.addTransceiver('video', { direction: 'recvonly' })
  }

  /**
   * Thay track video đang gửi (chia sẻ màn hình ⇄ camera). Chọn transceiver **video** theo
   * `receiver.track.kind` (sender của transceiver recvonly không có track nên không dựa vào
   * `sender.track`). Transceiver đang `recvonly` (vào lớp không camera) ⇒ chuyển `sendrecv` để
   * đối phương nhận được (gây đàm phán lại, perfect negotiation lo). Lỗi ⇒ ném cho bên gọi báo.
   */
  async replaceVideoTrack(track: MediaStreamTrack | null) {
    if (this.closed) return
    const transceiver = this.pc
      .getTransceivers()
      .find((t) => t.direction !== 'stopped' && t.receiver.track?.kind === 'video')
    if (!transceiver) {
      if (track) this.pc.addTrack(track, new MediaStream([track]))
      return
    }
    await transceiver.sender.replaceTrack(track)
    if (track && (transceiver.direction === 'recvonly' || transceiver.direction === 'inactive'))
      transceiver.direction = transceiver.direction === 'recvonly' ? 'sendrecv' : 'sendonly'
  }

  /**
   * Xử lý tín hiệu **tuần tự** theo thứ tự nhận: ứng viên ICE tới ngay sau offer phải chờ
   * `setRemoteDescription` xong, nếu không `addIceCandidate` lỗi và mất ứng viên.
   */
  handleSignal(type: SignalType, payload: unknown): Promise<void> {
    const run = this.chain.then(() => this.process(type, payload))
    this.chain = run.catch(() => {})
    return run
  }

  private chain: Promise<void> = Promise.resolve()

  private async process(type: SignalType, payload: unknown) {
    if (this.closed) return
    if (type === 'hangup') {
      this.close()
      return
    }
    if (type === 'ice') {
      const candidate = (payload as IcePayload | null)?.candidate
      try {
        if (candidate) await this.pc.addIceCandidate(candidate)
      } catch (error) {
        if (!this.ignoreOffer) throw error
      }
      return
    }
    if (!isDescription(payload)) return
    const description = payload.description
    // Perfect negotiation: phát hiện va chạm offer.
    const readyForOffer =
      !this.makingOffer &&
      (this.pc.signalingState === 'stable' || this.isSettingRemoteAnswerPending)
    const offerCollision = description.type === 'offer' && !readyForOffer
    this.ignoreOffer = !this.opts.polite && offerCollision
    if (this.ignoreOffer) return

    // Answer đến khi mình không chờ answer (đã rollback/đóng vòng) ⇒ bỏ qua thay vì làm hỏng phiên.
    if (description.type === 'answer' && this.pc.signalingState !== 'have-local-offer') return

    this.isSettingRemoteAnswerPending = description.type === 'answer'
    try {
      await this.pc.setRemoteDescription(description)
    } finally {
      // Lỗi giữa chừng mà không hạ cờ ⇒ mọi offer sau bị coi nhầm là "sẵn sàng".
      this.isSettingRemoteAnswerPending = false
    }
    if (this.closed) return
    if (description.type === 'offer') {
      await this.pc.setLocalDescription()
      const local = this.pc.localDescription
      if (local)
        this.opts.send({ type: 'answer', payload: { description: local.toJSON?.() ?? local } })
    }
  }

  /** Kết thúc phía mình (gửi `hangup` nếu `notify`). */
  hangup(notify = true) {
    if (this.closed) return
    if (notify) this.opts.send({ type: 'hangup' })
    this.close()
  }

  private close() {
    this.closed = true
    this.pc.onnegotiationneeded = null
    this.pc.onicecandidate = null
    this.pc.ontrack = null
    this.pc.onconnectionstatechange = null
    this.pc.close()
    this.remote = null
    this.opts.onRemoteStream(null)
    this.opts.onState('closed')
  }

  get isClosed() {
    return this.closed
  }
}
