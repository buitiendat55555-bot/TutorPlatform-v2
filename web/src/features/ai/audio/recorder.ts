/**
 * Ghi âm câu hỏi bằng `MediaRecorder` (phase-7 A21). Xin quyền micro **khi bấm** (gọi `start`),
 * đo mức âm lượng bằng `AnalyserNode`, tự dừng ở `maxMs`. Kết quả là Blob gốc của trình duyệt;
 * đổi sang WAV 16 kHz mono bằng `blobToWav16kMono`.
 */
export type RecorderErrorKind = 'denied' | 'noDevice' | 'unsupported' | 'failed'

export class RecorderError extends Error {
  readonly kind: RecorderErrorKind

  constructor(kind: RecorderErrorKind, cause?: unknown) {
    super(kind, { cause })
    this.name = 'RecorderError'
    this.kind = kind
  }
}

export interface Recording {
  /** Mức âm lượng hiện tại 0–1. */
  level(): number
  /** Dừng và lấy âm thanh đã ghi. */
  stop(): Promise<Blob>
  /** Huỷ, bỏ dữ liệu. */
  cancel(): void
}

export const MAX_RECORD_MS = 60_000

export function isRecordingSupported(): boolean {
  return (
    typeof navigator !== 'undefined' &&
    !!navigator.mediaDevices?.getUserMedia &&
    typeof window.MediaRecorder !== 'undefined'
  )
}

function classify(error: unknown): RecorderError {
  const name = (error as { name?: string } | null)?.name
  if (name === 'NotAllowedError' || name === 'SecurityError')
    return new RecorderError('denied', error)
  if (name === 'NotFoundError' || name === 'OverconstrainedError')
    return new RecorderError('noDevice', error)
  return new RecorderError('failed', error)
}

export async function startRecording(options: { onAutoStop?: () => void; maxMs?: number } = {}) {
  if (!isRecordingSupported()) throw new RecorderError('unsupported')
  let stream: MediaStream
  try {
    stream = await navigator.mediaDevices.getUserMedia({
      audio: { channelCount: 1, echoCancellation: true, noiseSuppression: true },
    })
  } catch (error) {
    throw classify(error)
  }

  const chunks: Blob[] = []
  const recorder = new MediaRecorder(stream)
  recorder.ondataavailable = (e) => {
    if (e.data.size > 0) chunks.push(e.data)
  }

  let audioCtx: AudioContext | null = null
  let analyser: AnalyserNode | null = null
  let samples: Uint8Array<ArrayBuffer> | null = null
  try {
    audioCtx = new AudioContext()
    analyser = audioCtx.createAnalyser()
    analyser.fftSize = 256
    audioCtx.createMediaStreamSource(stream).connect(analyser)
    samples = new Uint8Array(analyser.fftSize)
  } catch {
    // Không đo được âm lượng vẫn ghi được.
  }

  const cleanup = () => {
    window.clearTimeout(timer)
    for (const track of stream.getTracks()) track.stop()
    void audioCtx?.close()
  }

  const timer = window.setTimeout(() => options.onAutoStop?.(), options.maxMs ?? MAX_RECORD_MS)
  recorder.start(250)

  const recording: Recording = {
    level() {
      if (!analyser || !samples) return 0
      analyser.getByteTimeDomainData(samples)
      let peak = 0
      for (const v of samples) peak = Math.max(peak, Math.abs(v - 128))
      return Math.min(1, peak / 100)
    },
    stop() {
      return new Promise<Blob>((resolve) => {
        recorder.onstop = () => {
          cleanup()
          resolve(new Blob(chunks, { type: recorder.mimeType || 'audio/webm' }))
        }
        if (recorder.state === 'inactive') recorder.onstop(new Event('stop'))
        else recorder.stop()
      })
    },
    cancel() {
      recorder.onstop = null
      if (recorder.state !== 'inactive') recorder.stop()
      cleanup()
    },
  }
  return recording
}
