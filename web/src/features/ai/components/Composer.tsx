import { FilesIcon, MicrophoneIcon, PaperPlaneRightIcon, StopIcon } from '@phosphor-icons/react'
import { useId, useRef, useState, type KeyboardEvent, type RefObject } from 'react'

import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { Skeleton } from '@/components/ui/skeleton'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import type { AiMode, AiStatus, LearningDocument } from '../api'
import { useVoiceInput } from '../audio/useVoiceInput'
import { quotaState } from '../rules'
import { QuotaMeter } from './AiStatusParts'
import { ModeSwitch } from './ModeSwitch'

const t = strings.ai.composer
const v = strings.ai.voice

export const MAX_QUESTION = 2000

function mmss(ms: number) {
  const s = Math.min(60, Math.floor(ms / 1000))
  return `${String(Math.floor(s / 60)).padStart(2, '0')}:${String(s % 60).padStart(2, '0')}`
}

function LevelBars({ level }: { level: number }) {
  const bars = [0.5, 0.8, 1, 0.7, 0.9, 0.6, 0.4]
  return (
    <span aria-hidden="true" className="flex h-6 items-center gap-0.5">
      {bars.map((k, i) => (
        <span
          key={i}
          className="w-1 rounded-full bg-primary transition-[height] duration-100"
          style={{ height: `${Math.max(3, Math.round(24 * Math.min(1, level * k * 1.6)))}px` }}
        />
      ))}
    </span>
  )
}

function DocumentPicker({
  documents,
  selected,
  onChange,
  disabled,
}: {
  documents: LearningDocument[]
  selected: string[]
  onChange: (ids: string[]) => void
  disabled?: boolean
}) {
  const ready = documents.filter((d) => d.status === 'Ready')
  const label = selected.length ? format(t.docs, { count: selected.length }) : t.docsNone
  return (
    <Popover>
      <PopoverTrigger asChild>
        <Button
          variant="ghost"
          size="sm"
          disabled={disabled}
          aria-label={`${t.docsLabel}: ${label}`}
        >
          <FilesIcon aria-hidden="true" />
          <span className="hidden sm:inline">{label}</span>
          {selected.length > 0 && <span className="tabular-nums sm:hidden">{selected.length}</span>}
        </Button>
      </PopoverTrigger>
      <PopoverContent align="start" className="w-80 max-w-[calc(100vw-2rem)]">
        <fieldset className="flex flex-col gap-3">
          <legend className="mb-1 text-sm font-semibold text-foreground">{t.docsLabel}</legend>
          <p className="text-xs text-muted-foreground">{t.docsHint}</p>
          {ready.length === 0 ? (
            <p className="text-sm text-muted-foreground">{t.docsEmpty}</p>
          ) : (
            <ul className="flex max-h-60 flex-col gap-2 overflow-y-auto">
              {ready.map((d) => {
                const id = `doc-${d.id}`
                const checked = selected.includes(d.id)
                return (
                  <li key={d.id} className="flex items-start gap-2">
                    <Checkbox
                      id={id}
                      checked={checked}
                      onCheckedChange={(on) =>
                        onChange(on ? [...selected, d.id] : selected.filter((x) => x !== d.id))
                      }
                    />
                    <label htmlFor={id} className="min-w-0 text-sm break-words text-foreground">
                      {d.title}
                    </label>
                  </li>
                )
              })}
            </ul>
          )}
        </fieldset>
      </PopoverContent>
    </Popover>
  )
}

export interface ComposerProps {
  value: string
  onChange: (value: string) => void
  mode: AiMode
  onModeChange: (mode: AiMode) => void
  onSend: () => void
  onStop: () => void
  active: boolean
  status: AiStatus | undefined
  documents?: LearningDocument[]
  selectedDocuments?: string[]
  onSelectDocuments?: (ids: string[]) => void
  error?: string | null
  compact?: boolean
  /** Vùng hẹp cố định (ngăn phòng học): nhãn chế độ ngắn. */
  narrow?: boolean
  inputRef?: RefObject<HTMLTextAreaElement | null>
}

/**
 * Ô nhập dính đáy (thiết kế §2.1): chế độ, textarea (Enter gửi, Shift+Enter xuống dòng, đếm khi
 * > 1800), chọn tài liệu, micro, hạn mức, MỘT nút chính Gửi ↔ Dừng. AI tắt/hết lượt ⇒ khoá.
 */
export function Composer({
  value,
  onChange,
  mode,
  onModeChange,
  onSend,
  onStop,
  active,
  status,
  documents = [],
  selectedDocuments = [],
  onSelectDocuments,
  error,
  compact,
  narrow,
  inputRef,
}: ComposerProps) {
  const ownRef = useRef<HTMLTextAreaElement>(null)
  const ref = inputRef ?? ownRef
  const counterId = useId()
  const quota = quotaState(status)
  const unavailable = !!status && !status.available
  const locked = unavailable || quota.exhausted
  const speechOff = !status?.speech || locked
  const tooLong = value.length > MAX_QUESTION
  const canSend = !locked && !active && value.trim().length > 0 && !tooLong

  const [fromVoice, setFromVoice] = useState(false)
  const voice = useVoiceInput((text) => {
    setFromVoice(true)
    onChange(value ? `${value.trimEnd()} ${text}` : text)
    requestAnimationFrame(() => {
      const el = ref.current
      if (!el) return
      el.focus()
      el.setSelectionRange(el.value.length, el.value.length)
    })
  })
  const showCheckHint = fromVoice && voice.phase === 'idle' && value.length > 0
  const recording = voice.phase === 'recording'

  function onKeyDown(e: KeyboardEvent<HTMLTextAreaElement>) {
    if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing) {
      e.preventDefault()
      if (canSend) onSend()
    }
  }

  const placeholder = unavailable
    ? t.placeholderOff
    : quota.exhausted
      ? t.placeholderQuota
      : t.placeholder

  return (
    <div className="flex flex-col gap-3 rounded-card border border-border bg-surface p-3 shadow-soft md:p-4">
      <ModeSwitch value={mode} onChange={onModeChange} compact={compact} short={narrow} />

      {error && <InlineAlert>{error}</InlineAlert>}
      {voice.error && <InlineAlert>{voice.error}</InlineAlert>}

      {voice.phase === 'asking' && (
        <div
          role="dialog"
          aria-label={v.askTitle}
          className="flex flex-col gap-3 rounded-control border border-border bg-background p-3 text-sm"
        >
          <p className="text-foreground">{v.askBody}</p>
          <div className="flex gap-2">
            <Button size="sm" onClick={voice.allow}>
              {v.allow}
            </Button>
            <Button size="sm" variant="secondary" onClick={voice.dismissAsk}>
              {v.later}
            </Button>
          </div>
        </div>
      )}

      {recording ? (
        <div
          className="flex min-h-14 flex-wrap items-center gap-3 rounded-control border border-border px-3 py-2"
          onKeyDown={(e) => {
            if (e.key !== 'Escape') return
            e.preventDefault()
            voice.cancel()
          }}
        >
          <span role="status" className="inline-flex items-center gap-2 text-sm text-foreground">
            <span
              aria-hidden="true"
              className="size-2.5 rounded-full bg-highlight motion-safe:animate-pulse"
            />
            <span className="sr-only">{v.recording}</span>
            <span className="tabular-nums">
              {format(v.elapsed, { elapsed: mmss(voice.elapsedMs) })}
            </span>
          </span>
          <LevelBars level={voice.level} />
          <div className="ml-auto flex gap-2">
            <Button size="sm" variant="secondary" onClick={voice.cancel}>
              {v.cancel}
            </Button>
            <Button size="sm" onClick={voice.finish} autoFocus>
              {v.finish}
            </Button>
          </div>
        </div>
      ) : voice.phase === 'transcribing' ? (
        <div role="status" className="flex min-h-14 flex-col justify-center gap-2 px-1">
          <Skeleton className="h-4 w-3/4" />
          <span className="text-sm text-muted-foreground">{v.transcribing}</span>
        </div>
      ) : (
        <textarea
          ref={ref}
          value={value}
          onChange={(e) => {
            setFromVoice(false)
            onChange(e.target.value)
          }}
          onKeyDown={onKeyDown}
          rows={compact ? 2 : 3}
          disabled={locked}
          placeholder={placeholder}
          aria-label={t.label}
          aria-describedby={value.length > 1800 ? counterId : undefined}
          aria-invalid={tooLong || undefined}
          className="max-h-60 min-h-14 w-full resize-none rounded-control bg-transparent px-1 text-base leading-relaxed text-foreground outline-none placeholder:text-muted-foreground focus-visible:ring-2 focus-visible:ring-primary/40 disabled:cursor-not-allowed"
        />
      )}

      {showCheckHint && <p className="text-xs text-muted-foreground">{t.checkText}</p>}

      <div className="flex flex-wrap items-center gap-2">
        {onSelectDocuments && (
          <DocumentPicker
            documents={documents}
            selected={selectedDocuments}
            onChange={onSelectDocuments}
            disabled={active}
          />
        )}
        <Tooltip>
          <TooltipTrigger asChild>
            <span
              tabIndex={speechOff ? 0 : -1}
              className="inline-flex rounded-control outline-none focus-visible:ring-2 focus-visible:ring-primary/40"
            >
              <Button
                variant="ghost"
                size="icon-sm"
                aria-label={speechOff ? `${v.start} — ${v.unavailable}` : v.start}
                disabled={speechOff || active || voice.phase !== 'idle'}
                onClick={voice.begin}
              >
                <MicrophoneIcon aria-hidden="true" />
              </Button>
            </span>
          </TooltipTrigger>
          {speechOff && <TooltipContent>{v.unavailable}</TooltipContent>}
        </Tooltip>
        <QuotaMeter status={status} className="ml-auto" />
        {value.length > 1800 && (
          <span
            id={counterId}
            className={cn(
              'text-xs tabular-nums',
              tooLong ? 'text-danger' : 'text-muted-foreground',
            )}
          >
            {tooLong ? t.tooLong : format(t.counter, { count: value.length })}
          </span>
        )}
        {active ? (
          <Button onClick={onStop} className="ml-auto sm:ml-0">
            <StopIcon weight="fill" aria-hidden="true" />
            {t.stop}
          </Button>
        ) : (
          // Đang ghi âm/chuyển chữ: nút chính là "Xong" của khối ghi âm ⇒ ẩn Gửi (một nút chính).
          voice.phase !== 'recording' &&
          voice.phase !== 'transcribing' && (
            <Button onClick={onSend} disabled={!canSend} className="ml-auto sm:ml-0">
              <PaperPlaneRightIcon aria-hidden="true" />
              {t.send}
            </Button>
          )
        )}
      </div>
    </div>
  )
}
