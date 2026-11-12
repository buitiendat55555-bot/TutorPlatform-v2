import { useId, type KeyboardEvent } from 'react'

import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { AI_MODES, type AiMode } from '../api'

const t = strings.ai.modes

/**
 * Segmented control 3 chế độ (thiết kế §1 "Chế độ"): `radiogroup` có phím mũi tên; mục chọn nền
 * `primary-soft` viền `primary`. Dưới là một dòng mô tả chế độ. 390px: nhãn ngắn, cuộn ngang.
 */
export function ModeSwitch({
  value,
  onChange,
  disabled,
  compact,
  short,
}: {
  value: AiMode
  onChange: (mode: AiMode) => void
  disabled?: boolean
  compact?: boolean
  /** Luôn dùng nhãn ngắn (vùng hẹp như ngăn trợ giảng phòng học, bất kể cỡ màn hình). */
  short?: boolean
}) {
  const helpId = useId()

  function onKeyDown(e: KeyboardEvent<HTMLDivElement>) {
    const dir =
      e.key === 'ArrowRight' || e.key === 'ArrowDown'
        ? 1
        : e.key === 'ArrowLeft' || e.key === 'ArrowUp'
          ? -1
          : 0
    if (!dir) return
    e.preventDefault()
    const next = AI_MODES[(AI_MODES.indexOf(value) + dir + AI_MODES.length) % AI_MODES.length]!
    onChange(next)
    const target = e.currentTarget.querySelector<HTMLButtonElement>(`[data-mode="${next}"]`)
    target?.focus()
  }

  return (
    <div className="flex min-w-0 flex-col gap-1.5">
      <div
        role="radiogroup"
        aria-label={t.label}
        aria-describedby={helpId}
        onKeyDown={onKeyDown}
        className="flex w-fit max-w-full [scrollbar-width:none] gap-1 overflow-x-auto"
      >
        {AI_MODES.map((mode) => {
          const selected = mode === value
          return (
            <button
              key={mode}
              type="button"
              role="radio"
              data-mode={mode}
              aria-checked={selected}
              aria-label={t[mode]}
              tabIndex={selected ? 0 : -1}
              disabled={disabled}
              onClick={() => onChange(mode)}
              className={cn(
                'inline-flex min-h-11 shrink-0 items-center rounded-control border px-3 text-sm whitespace-nowrap transition-colors duration-150 ease-standard outline-none focus-visible:ring-2 focus-visible:ring-primary/40 disabled:opacity-50 sm:min-h-9',
                selected
                  ? 'border-primary bg-primary-soft font-semibold text-primary'
                  : 'border-border text-muted-foreground hover:border-primary hover:text-foreground',
              )}
            >
              {short ? (
                t.short[mode]
              ) : compact ? (
                <>
                  <span className="sm:hidden">{t.short[mode]}</span>
                  <span className="hidden sm:inline">{t[mode]}</span>
                </>
              ) : (
                t[mode]
              )}
            </button>
          )
        })}
      </div>
      <p id={helpId} className="text-xs text-muted-foreground">
        {t.help[value]}
      </p>
    </div>
  )
}
