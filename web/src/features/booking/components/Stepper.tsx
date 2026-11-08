import { CheckIcon } from '@phosphor-icons/react'

import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

const t = strings.booking.wizard

/** Stepper (thiết kế §3.2): bước xong số trong vòng `primary-soft`, bước hiện tại gạch dưới. */
export function Stepper({ step }: { step: 1 | 2 | 3 }) {
  return (
    <>
      <p className="text-sm font-medium text-muted-foreground md:hidden">
        {format(t.stepShort, { step, total: t.steps.length, label: t.steps[step - 1]! })}
      </p>
      <ol aria-label={t.stepsLabel} className="hidden items-center gap-3 md:flex">
        {t.steps.map((label, i) => {
          const n = i + 1
          const state = n < step ? 'done' : n === step ? 'current' : 'todo'
          return (
            <li
              key={label}
              className="flex items-center gap-3"
              aria-current={state === 'current' ? 'step' : undefined}
            >
              {i > 0 && <span aria-hidden="true" className="h-px w-10 bg-border" />}
              <span
                className={cn(
                  'flex items-center gap-2 border-b-2 pb-1 text-sm',
                  state === 'current'
                    ? 'border-primary font-semibold text-foreground'
                    : 'border-transparent',
                  state === 'done' && 'text-foreground',
                  state === 'todo' && 'text-muted-foreground',
                )}
              >
                <span
                  aria-hidden="true"
                  className={cn(
                    'flex size-6 items-center justify-center rounded-full text-xs tabular-nums',
                    state === 'done' ? 'bg-primary-soft text-primary' : 'border border-current',
                  )}
                >
                  {state === 'done' ? <CheckIcon size={14} weight="bold" /> : n}
                </span>
                {label}
                {state === 'done' && <span className="sr-only">({t.stepDone})</span>}
              </span>
            </li>
          )
        })}
      </ol>
    </>
  )
}
