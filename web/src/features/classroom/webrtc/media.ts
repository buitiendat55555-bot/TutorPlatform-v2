export type MediaProblem = 'denied' | 'missing' | null

export interface LocalMedia {
  stream: MediaStream | null
  problem: MediaProblem
}

/**
 * Xin camera + micro; không được thì thử chỉ micro; vẫn không được ⇒ vào lớp không media (bảng
 * trắng vẫn dùng được). Không có `mediaDevices` (HTTP không an toàn, trình duyệt cũ) ⇒ `missing`.
 */
export async function getLocalMedia(timeoutMs = 8000): Promise<LocalMedia> {
  // Người dùng bỏ ngỏ hộp xin quyền ⇒ không chặn vào lớp; nếu sau đó mới cấp thì tắt luồng thừa.
  let timedOut = false
  const request = requestLocalMedia().then((m) => {
    if (timedOut) stopStream(m.stream)
    return m
  })
  const timeout = new Promise<LocalMedia>((resolve) =>
    setTimeout(() => {
      timedOut = true
      resolve({ stream: null, problem: 'denied' })
    }, timeoutMs),
  )
  return Promise.race([request, timeout])
}

async function requestLocalMedia(): Promise<LocalMedia> {
  const md = typeof navigator !== 'undefined' ? navigator.mediaDevices : undefined
  if (!md?.getUserMedia) return { stream: null, problem: 'missing' }
  let problem: MediaProblem = null
  for (const constraints of [
    { audio: true, video: { width: { ideal: 1280 }, height: { ideal: 720 } } },
    { audio: true, video: false },
  ] as MediaStreamConstraints[]) {
    try {
      return { stream: await md.getUserMedia(constraints), problem: null }
    } catch (error) {
      const name = error instanceof DOMException ? error.name : ''
      problem = name === 'NotAllowedError' || name === 'SecurityError' ? 'denied' : 'missing'
      if (problem === 'denied') break
    }
  }
  return { stream: null, problem }
}

export function stopStream(stream: MediaStream | null | undefined) {
  stream?.getTracks().forEach((t) => t.stop())
}

/** Chia sẻ màn hình: track video, `null` nếu người dùng huỷ hoặc trình duyệt không hỗ trợ. */
export async function getScreenTrack(): Promise<MediaStreamTrack | null> {
  const md = typeof navigator !== 'undefined' ? navigator.mediaDevices : undefined
  if (!md?.getDisplayMedia) return null
  try {
    const stream = await md.getDisplayMedia({ video: true, audio: false })
    return stream.getVideoTracks()[0] ?? null
  } catch {
    return null
  }
}
