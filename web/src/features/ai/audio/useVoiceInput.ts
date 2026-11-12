import { useCallback, useEffect, useRef, useState } from 'react'

import { getErrorMessage } from '@/api/problem'
import { strings } from '@/lib/i18n/vi'

import { transcribeAudio } from '../api'
import { RecorderError, startRecording, type Recording } from './recorder'
import { blobToWav16kMono } from './wav'

export type VoicePhase = 'idle' | 'asking' | 'recording' | 'transcribing'

const v = strings.ai.voice
const ASKED_KEY = 'tp.ai.micAsked'

function readAsked(): boolean {
  try {
    return localStorage.getItem(ASKED_KEY) === '1'
  } catch {
    return false
  }
}

function errorText(error: unknown): string {
  if (error instanceof RecorderError) return v[error.kind === 'failed' ? 'failed' : error.kind]
  return getErrorMessage(error)
}

/**
 * Ghi âm ⇒ WAV 16 kHz mono ⇒ `POST /api/ai/transcriptions` ⇒ `onText` (điền vào ô nhập, KHÔNG
 * tự gửi — thiết kế §2.2). Lần đầu hiện lời giải thích trước khi trình duyệt hỏi quyền.
 */
export function useVoiceInput(onText: (text: string) => void) {
  const [phase, setPhase] = useState<VoicePhase>('idle')
  const [error, setError] = useState<string | null>(null)
  const [elapsedMs, setElapsedMs] = useState(0)
  const [level, setLevel] = useState(0)
  const recordingRef = useRef<Recording | null>(null)
  const startedRef = useRef(0)
  const frameRef = useRef<number | null>(null)
  const onTextRef = useRef(onText)
  useEffect(() => {
    onTextRef.current = onText
  })

  const stopMeter = () => {
    if (frameRef.current !== null) cancelAnimationFrame(frameRef.current)
    frameRef.current = null
  }

  const finish = useCallback(async () => {
    const rec = recordingRef.current
    if (!rec) return
    recordingRef.current = null
    stopMeter()
    setPhase('transcribing')
    try {
      const blob = await rec.stop()
      const wav = await blobToWav16kMono(blob)
      const { text } = await transcribeAudio(wav)
      if (!text.trim()) setError(v.empty)
      else onTextRef.current(text.trim())
    } catch (e) {
      setError(errorText(e))
    } finally {
      setPhase('idle')
      setLevel(0)
    }
  }, [])

  const record = useCallback(async () => {
    setError(null)
    try {
      localStorage.setItem(ASKED_KEY, '1')
    } catch {
      // Không lưu được ⇒ lần sau hỏi lại, không sao.
    }
    try {
      const rec = await startRecording({ onAutoStop: () => void finish() })
      recordingRef.current = rec
      startedRef.current = Date.now()
      setElapsedMs(0)
      setPhase('recording')
      const tick = () => {
        setElapsedMs(Date.now() - startedRef.current)
        setLevel(rec.level())
        frameRef.current = requestAnimationFrame(tick)
      }
      frameRef.current = requestAnimationFrame(tick)
    } catch (e) {
      setPhase('idle')
      setError(errorText(e))
    }
  }, [finish])

  /** Bấm micro: lần đầu hiện lời giải thích quyền, các lần sau ghi luôn. */
  const begin = useCallback(() => {
    if (readAsked()) void record()
    else {
      setError(null)
      setPhase('asking')
    }
  }, [record])

  const cancel = useCallback(() => {
    stopMeter()
    recordingRef.current?.cancel()
    recordingRef.current = null
    setPhase('idle')
    setLevel(0)
  }, [])

  useEffect(
    () => () => {
      stopMeter()
      recordingRef.current?.cancel()
    },
    [],
  )

  return {
    phase,
    error,
    elapsedMs,
    level,
    begin,
    allow: () => void record(),
    dismissAsk: () => setPhase('idle'),
    finish: () => void finish(),
    cancel,
    clearError: () => setError(null),
  }
}
