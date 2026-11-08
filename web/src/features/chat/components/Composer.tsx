import { PaperclipIcon, PaperPlaneRightIcon, XIcon } from '@phosphor-icons/react'
import { useEffect, useId, useRef, useState, type FormEvent, type KeyboardEvent } from 'react'

import { Button } from '@/components/ui/button'
import { formatBytes, truncateMiddle } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { ATTACHMENT_ACCEPT as ACCEPT, MAX_MESSAGE_LENGTH, validateAttachment } from '../attachments'

const t = strings.chat

interface ComposerProps {
  counterpartName: string
  onSend: (input: { text: string; file: File | null }) => void
  onTyping: () => void
  onStopTyping: () => void
}

/**
 * Ô nhập tin (thiết kế §4.14): Enter gửi, Shift+Enter xuống dòng (bỏ qua Enter khi đang gõ bộ gõ
 * tiếng Việt — `isComposing`), đính kèm một tệp, label ẩn "Tin nhắn cho …".
 */
export function Composer({ counterpartName, onSend, onTyping, onStopTyping }: ComposerProps) {
  const [text, setText] = useState('')
  const [file, setFile] = useState<File | null>(null)
  const [fileError, setFileError] = useState<string | null>(null)
  const inputRef = useRef<HTMLTextAreaElement>(null)
  const fileRef = useRef<HTMLInputElement>(null)
  const inputId = useId()
  const errorId = useId()

  // Ô nhập tự giãn tới ~6 dòng.
  useEffect(() => {
    const el = inputRef.current
    if (!el) return
    el.style.height = 'auto'
    el.style.height = `${Math.min(el.scrollHeight + 2, 160)}px`
    el.style.overflowY = el.scrollHeight > 160 ? 'auto' : 'hidden'
  }, [text])

  const canSend = (text.trim().length > 0 || file !== null) && text.length <= MAX_MESSAGE_LENGTH

  function submit(e?: FormEvent) {
    e?.preventDefault()
    if (!canSend) return
    onSend({ text: text.trim(), file })
    onStopTyping()
    setText('')
    setFile(null)
    setFileError(null)
    inputRef.current?.focus()
  }

  function onKeyDown(e: KeyboardEvent<HTMLTextAreaElement>) {
    if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing) {
      e.preventDefault()
      submit()
    }
  }

  return (
    <form
      onSubmit={submit}
      className="border-t border-border bg-background px-3 pt-3 pb-[max(0.75rem,env(safe-area-inset-bottom))] sm:px-4"
    >
      {(file || fileError) && (
        <div className="mb-2 flex items-center gap-2">
          {file && (
            <span className="inline-flex min-w-0 items-center gap-2 rounded-control border border-border bg-surface py-1 pr-1 pl-3 text-sm">
              <PaperclipIcon size={16} aria-hidden="true" className="shrink-0 text-primary" />
              <span className="truncate" title={file.name}>
                {truncateMiddle(file.name, 32)}
              </span>
              <span className="shrink-0 text-xs text-muted-foreground tabular-nums">
                {formatBytes(file.size)}
              </span>
              <Button
                type="button"
                variant="ghost"
                size="icon-sm"
                aria-label={format(t.removeAttachment, { name: file.name })}
                onClick={() => setFile(null)}
              >
                <XIcon aria-hidden="true" />
              </Button>
            </span>
          )}
          {fileError && (
            <p id={errorId} role="alert" className="text-sm text-danger">
              {fileError}
            </p>
          )}
        </div>
      )}
      <div className="flex items-end gap-2">
        <input
          ref={fileRef}
          type="file"
          accept={ACCEPT}
          className="sr-only"
          tabIndex={-1}
          aria-hidden="true"
          onChange={(e) => {
            const picked = e.target.files?.[0] ?? null
            e.target.value = ''
            if (!picked) return
            const error = validateAttachment(picked)
            setFileError(error)
            setFile(error ? null : picked)
          }}
        />
        <Button
          type="button"
          variant="ghost"
          size="icon"
          aria-label={t.attach}
          onClick={() => fileRef.current?.click()}
        >
          <PaperclipIcon aria-hidden="true" />
        </Button>
        <div className="min-w-0 flex-1">
          <label htmlFor={inputId} className="sr-only">
            {format(t.inputLabel, { name: counterpartName })}
          </label>
          <textarea
            id={inputId}
            ref={inputRef}
            rows={1}
            value={text}
            maxLength={MAX_MESSAGE_LENGTH}
            placeholder={t.inputPlaceholder}
            aria-describedby={fileError ? errorId : undefined}
            onChange={(e) => {
              setText(e.target.value)
              if (e.target.value) onTyping()
              else onStopTyping()
            }}
            onBlur={onStopTyping}
            onKeyDown={onKeyDown}
            className="block max-h-40 min-h-11 w-full resize-none rounded-control border border-border bg-surface px-3 py-2.5 text-base text-foreground placeholder:text-muted-foreground focus-visible:border-primary focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-10 md:py-2 md:text-[15px]"
          />
        </div>
        <Button type="submit" disabled={!canSend}>
          <PaperPlaneRightIcon aria-hidden="true" />
          <span className="sr-only sm:not-sr-only">{t.send}</span>
        </Button>
      </div>
      <p className="mt-1 hidden pl-[52px] text-xs text-muted-foreground md:block">{t.inputHint}</p>
    </form>
  )
}
