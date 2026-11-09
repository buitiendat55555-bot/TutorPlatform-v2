/**
 * Mã hoá WAV PCM 16-bit mono (phase-7 A21) — đúng định dạng duy nhất server nhận
 * (`RIFF/WAVE`, khối `fmt ` format 1, 1 kênh, 16 000 Hz, 16 bit, rồi khối `data`).
 */
export const TARGET_SAMPLE_RATE = 16_000

function writeAscii(view: DataView, offset: number, text: string) {
  for (let i = 0; i < text.length; i++) view.setUint8(offset + i, text.charCodeAt(i))
}

/** Mẫu float [-1, 1] ⇒ tệp WAV PCM16 (little-endian). Giá trị ngoài khoảng bị kẹp. */
export function encodeWav(samples: Float32Array, sampleRate = TARGET_SAMPLE_RATE): ArrayBuffer {
  const bytesPerSample = 2
  const dataSize = samples.length * bytesPerSample
  const buffer = new ArrayBuffer(44 + dataSize)
  const view = new DataView(buffer)
  writeAscii(view, 0, 'RIFF')
  view.setUint32(4, 36 + dataSize, true)
  writeAscii(view, 8, 'WAVE')
  writeAscii(view, 12, 'fmt ')
  view.setUint32(16, 16, true) // độ dài khối fmt
  view.setUint16(20, 1, true) // PCM
  view.setUint16(22, 1, true) // mono
  view.setUint32(24, sampleRate, true)
  view.setUint32(28, sampleRate * bytesPerSample, true) // byte rate
  view.setUint16(32, bytesPerSample, true) // block align
  view.setUint16(34, 16, true) // bit/mẫu
  writeAscii(view, 36, 'data')
  view.setUint32(40, dataSize, true)
  let offset = 44
  for (let i = 0; i < samples.length; i++) {
    const s = Math.max(-1, Math.min(1, samples[i]!))
    view.setInt16(offset, s < 0 ? Math.round(s * 0x8000) : Math.round(s * 0x7fff), true)
    offset += 2
  }
  return buffer
}

/** Trộn mọi kênh thành mono (trung bình cộng). */
export function mixToMono(channels: Float32Array[]): Float32Array {
  if (channels.length === 1) return channels[0]!
  const length = Math.min(...channels.map((c) => c.length))
  const out = new Float32Array(length)
  for (let i = 0; i < length; i++) {
    let sum = 0
    for (const c of channels) sum += c[i]!
    out[i] = sum / channels.length
  }
  return out
}

/**
 * Âm thanh trình duyệt ghi (webm/opus, mp4…) ⇒ WAV 16 kHz mono: `decodeAudioData` rồi resample
 * bằng `OfflineAudioContext(1, n, 16000)` (trình duyệt tự lọc khử răng cưa khi hạ tần số).
 */
export async function blobToWav16kMono(blob: Blob): Promise<Blob> {
  const encoded = await blob.arrayBuffer()
  const AudioCtx =
    window.AudioContext ??
    (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext
  const ctx = new AudioCtx()
  let decoded: AudioBuffer
  try {
    decoded = await ctx.decodeAudioData(encoded)
  } finally {
    void ctx.close()
  }
  const length = Math.max(1, Math.ceil(decoded.duration * TARGET_SAMPLE_RATE))
  const offline = new OfflineAudioContext(1, length, TARGET_SAMPLE_RATE)
  const source = offline.createBufferSource()
  source.buffer = decoded
  source.connect(offline.destination)
  source.start()
  const rendered = await offline.startRendering()
  return new Blob([encodeWav(rendered.getChannelData(0))], { type: 'audio/wav' })
}
