import { CheckCircleIcon, TicketIcon, XIcon } from '@phosphor-icons/react'
import { useId, type FormEvent } from 'react'

import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { formatVnd, toMoney } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { useValidateCoupon } from '../queries'
import {
  MIN_PAYABLE,
  couponErrorMessage,
  isCouponCode,
  normalizeCode,
  type AppliedCoupon,
} from '../rules'

const t = strings.coupons.field

export interface CouponFieldProps {
  /** Tổng tiền lịch (gross) hiện tại, gửi kèm khi kiểm mã. */
  amount: number
  draft: string
  onDraftChange: (value: string) => void
  applied: AppliedCoupon | null
  onApplied: (coupon: AppliedCoupon) => void
  onRemove: () => void
  error: string | null
  onError: (message: string | null) => void
  /** Mã đã áp trước đó nhưng lịch vừa đổi (kết quả cũ bị xoá) ⇒ nhắc áp lại. */
  staleCode?: string | null
}

/**
 * Ô "Mã giảm giá" ở bước xem lại (học viên): nhập mã → kiểm với tổng tiền hiện tại → hiện mức
 * giảm; gỡ được. Không giữ lượt — lượt chỉ được giữ khi tạo lịch (`couponCode`).
 */
export function CouponField({
  amount,
  draft,
  onDraftChange,
  applied,
  onApplied,
  onRemove,
  error,
  onError,
  staleCode,
}: CouponFieldProps) {
  const id = useId()
  const validate = useValidateCoupon()
  const errorId = `${id}-error`
  const hintId = `${id}-hint`

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const code = normalizeCode(draft)
    if (!code) return onError(t.required)
    if (!isCouponCode(code)) return onError(t.invalidFormat)
    onError(null)
    validate.mutate(
      { code, amount },
      {
        onSuccess: (res) => {
          const discount = toMoney(res.discountAmount)
          if (!res.valid || !Number.isFinite(discount) || discount <= 0) {
            onError(
              (res.reason && strings.coupons.reasons[res.reason]) ||
                res.message ||
                strings.coupons.reasons['coupon.no_discount']!,
            )
            return
          }
          const final = toMoney(res.finalAmount)
          onApplied({
            code: res.code || code,
            discount,
            final: Number.isFinite(final) ? final : amount - discount,
          })
          onDraftChange(res.code || code)
        },
        onError: (err) => onError(couponErrorMessage(err)),
      },
    )
  }

  if (applied) {
    return (
      <div
        role="status"
        className="flex flex-col gap-3 rounded-card border border-dashed border-primary bg-primary-soft p-4 sm:flex-row sm:items-center sm:justify-between"
      >
        <div className="flex min-w-0 items-start gap-3">
          <CheckCircleIcon size={20} aria-hidden="true" className="mt-0.5 shrink-0 text-primary" />
          <div className="min-w-0 text-sm">
            <p className="font-medium text-foreground">
              {format(t.applied, { code: applied.code, discount: formatVnd(applied.discount) })}
            </p>
            <p className="mt-0.5 text-muted-foreground">
              {applied.final <= MIN_PAYABLE
                ? format(t.minPayable, { amount: formatVnd(MIN_PAYABLE) })
                : t.appliedHint}
            </p>
          </div>
        </div>
        <Button
          type="button"
          variant="ghost"
          size="sm"
          onClick={() => {
            validate.reset()
            onRemove()
          }}
          aria-label={format(t.removeLabel, { code: applied.code })}
          className="self-start sm:self-center"
        >
          <XIcon aria-hidden="true" />
          {t.remove}
        </Button>
      </div>
    )
  }

  const describedBy = [error ? errorId : null, staleCode && !error ? hintId : null]
    .filter(Boolean)
    .join(' ')

  return (
    <form noValidate onSubmit={submit} className="flex flex-col gap-2">
      <Label htmlFor={`${id}-code`} className="flex items-center gap-2">
        <TicketIcon size={20} aria-hidden="true" className="text-muted-foreground" />
        {t.label}
      </Label>
      <div className="flex gap-2">
        <Input
          id={`${id}-code`}
          value={draft}
          onChange={(e) => {
            onDraftChange(e.target.value)
            if (error) onError(null)
          }}
          placeholder={t.placeholder}
          autoComplete="off"
          autoCapitalize="characters"
          spellCheck={false}
          maxLength={32}
          aria-invalid={error ? true : undefined}
          aria-describedby={describedBy || undefined}
          className="min-w-0 flex-1 uppercase placeholder:normal-case"
        />
        <Button type="submit" variant="secondary" disabled={validate.isPending}>
          {validate.isPending ? t.applying : t.apply}
        </Button>
      </div>
      {error && (
        <p id={errorId} role="alert" className="text-sm text-danger">
          {error}
        </p>
      )}
      {staleCode && !error && (
        <p id={hintId} className="text-sm text-muted-foreground">
          {format(t.reapply, { code: staleCode })}
        </p>
      )}
    </form>
  )
}
