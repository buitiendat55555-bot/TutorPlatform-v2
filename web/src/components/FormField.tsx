import { useId, type ReactElement, type ReactNode } from 'react'
import { cloneElement } from 'react'

import { Label } from '@/components/ui/label'
import { cn } from '@/lib/cn'

interface FormFieldProps {
  label: ReactNode
  /** Lỗi của trường (react-hook-form `errors.x?.message`). */
  error?: string
  hint?: ReactNode
  /** Phần tử phụ bên phải nhãn (vd. link "Quên mật khẩu?"). */
  labelAside?: ReactNode
  /** Một control duy nhất (Input, Textarea, PasswordInput…) — được gắn id + aria tự động. */
  children: ReactElement<Record<string, unknown>>
  className?: string
}

/**
 * Trường form có nhãn gắn với input, gợi ý và lỗi nối bằng `aria-describedby`,
 * lỗi đặt `aria-invalid` (thiết kế §3.2: lỗi dưới input, `text-sm text-danger`).
 */
export function FormField({ label, error, hint, labelAside, children, className }: FormFieldProps) {
  const id = useId()
  const hintId = hint ? `${id}-hint` : undefined
  const errorId = error ? `${id}-error` : undefined
  const describedBy = [errorId, hintId].filter(Boolean).join(' ') || undefined

  return (
    <div className={cn('flex flex-col gap-2', className)}>
      <div className="flex items-baseline justify-between gap-4">
        <Label htmlFor={id}>{label}</Label>
        {labelAside}
      </div>
      {cloneElement(children, {
        id,
        'aria-invalid': error ? true : undefined,
        'aria-describedby': describedBy,
      })}
      {error && (
        <p id={errorId} className="text-sm text-danger">
          {error}
        </p>
      )}
      {hint && !error && (
        <p id={hintId} className="text-sm text-muted-foreground">
          {hint}
        </p>
      )}
    </div>
  )
}
