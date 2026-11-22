import { zodResolver } from '@hookform/resolvers/zod'
import { LockSimpleIcon } from '@phosphor-icons/react'
import { useEffect } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { cn } from '@/lib/cn'
import { applyServerErrors } from '@/lib/forms'
import { format, strings } from '@/lib/i18n/vi'

import { useCreateCoupon, useUpdateCoupon, type Coupon } from '../queries'
import {
  SERVER_ERROR_FIELD,
  couponFormSchema,
  defaultFormValues,
  toCouponRequest,
  type CouponFormValues,
} from '../schemas'

const t = strings.coupons.admin.form
/** Ô bị khoá (mã đã có lượt dùng): nền trung tính, chữ phụ — khác rõ ô sửa được. */
const LOCKED = 'bg-muted text-muted-foreground'
const FIELDS = [
  'code',
  'kind',
  'value',
  'maxDiscount',
  'minOrderAmount',
  'validFrom',
  'validUntil',
  'maxRedemptions',
  'perUserLimit',
] as const

interface CouponFormDialogProps {
  /** `null` ⇒ tạo mới. */
  coupon: Coupon | null
  open: boolean
  onOpenChange: (open: boolean) => void
}

/**
 * Tạo/sửa mã giảm giá (quản trị). Mã đã có lượt dùng thì khoá mã, loại và mức giảm (backend trả
 * `coupon.immutable_after_use` nếu cố đổi) — vẫn sửa được hạn, giới hạn và trạng thái.
 */
export function CouponFormDialog({ coupon, open, onOpenChange }: CouponFormDialogProps) {
  const create = useCreateCoupon()
  const update = useUpdateCoupon()
  const mutation = coupon ? update : create
  const locked = coupon !== null && Number(coupon.redeemedCount) > 0
  const form = useForm<CouponFormValues>({
    resolver: zodResolver(couponFormSchema),
    defaultValues: defaultFormValues(coupon ?? undefined),
  })
  const {
    register,
    handleSubmit,
    reset,
    setError,
    control,
    formState: { errors },
  } = form
  const kind = useWatch({ control, name: 'kind' })

  // Mở lại cho mã khác ⇒ nạp lại giá trị.
  useEffect(() => {
    if (open) reset(defaultFormValues(coupon ?? undefined))
  }, [open, coupon, reset])

  const change = (next: boolean) => {
    if (!next) {
      create.reset()
      update.reset()
    }
    onOpenChange(next)
  }

  const submit = handleSubmit((values) => {
    const body = toCouponRequest(values, coupon ?? undefined, locked)
    const onError = (error: unknown) => {
      if (isApiError(error) && error.code && SERVER_ERROR_FIELD[error.code]) {
        setError(
          SERVER_ERROR_FIELD[error.code]!,
          { type: 'server', message: getErrorMessage(error) },
          { shouldFocus: true },
        )
        return
      }
      applyServerErrors(error, setError, FIELDS)
    }
    const onSuccess = (c: Coupon) => {
      toast.success(format(coupon ? t.saved : t.created, { code: c.code }))
      change(false)
    }
    if (coupon) update.mutate({ id: coupon.id, body }, { onSuccess, onError })
    else create.mutate(body, { onSuccess, onError })
  })

  const err = mutation.error
  const fieldHandled =
    isApiError(err) &&
    ((err.code !== undefined && SERVER_ERROR_FIELD[err.code] !== undefined) ||
      (err.errors !== undefined &&
        Object.keys(err.errors).some((k) =>
          (FIELDS as readonly string[]).includes(k.charAt(0).toLowerCase() + k.slice(1)),
        )))

  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-xl">
        <form noValidate onSubmit={submit} className="grid gap-5">
          <DialogHeader>
            <DialogTitle>
              {coupon ? format(t.editTitle, { code: coupon.code }) : t.createTitle}
            </DialogTitle>
            <DialogDescription>{t.description}</DialogDescription>
          </DialogHeader>
          {mutation.isError && !fieldHandled && <InlineAlert>{getErrorMessage(err)}</InlineAlert>}
          {locked && (
            <p className="flex gap-2 rounded-control bg-muted px-3 py-2 text-sm text-foreground">
              <LockSimpleIcon
                size={18}
                aria-hidden="true"
                className="mt-0.5 shrink-0 text-muted-foreground"
              />
              {format(t.lockedNote, { count: Number(coupon.redeemedCount) })}
            </p>
          )}

          <div className="grid gap-4 sm:grid-cols-2">
            <FormField
              label={t.code}
              error={errors.code?.message}
              hint={locked ? undefined : t.codeHint}
            >
              <Input
                autoComplete="off"
                spellCheck={false}
                maxLength={32}
                readOnly={locked}
                className={cn('uppercase', locked && LOCKED)}
                {...register('code')}
              />
            </FormField>
            <FormField label={t.kind} error={errors.kind?.message}>
              {locked ? (
                // Ô chỉ đọc (không đăng ký) — select `disabled` khiến react-hook-form bỏ giá trị.
                <Input readOnly value={t.kinds[kind]} className={LOCKED} />
              ) : (
                <NativeSelect {...register('kind')}>
                  <option value="Percent">{t.kinds.Percent}</option>
                  <option value="Fixed">{t.kinds.Fixed}</option>
                </NativeSelect>
              )}
            </FormField>
            <FormField
              label={kind === 'Percent' ? t.valuePercent : t.valueFixed}
              error={errors.value?.message}
            >
              <Input
                inputMode="numeric"
                readOnly={locked}
                className={cn('tabular-nums', locked && LOCKED)}
                {...register('value')}
              />
            </FormField>
            {kind === 'Percent' && (
              <FormField
                label={t.maxDiscount}
                error={errors.maxDiscount?.message}
                hint={t.maxDiscountHint}
              >
                <Input
                  inputMode="numeric"
                  readOnly={locked}
                  className={cn('tabular-nums', locked && LOCKED)}
                  {...register('maxDiscount')}
                />
              </FormField>
            )}
            <FormField
              label={t.minOrder}
              error={errors.minOrderAmount?.message}
              hint={t.minOrderHint}
            >
              <Input inputMode="numeric" className="tabular-nums" {...register('minOrderAmount')} />
            </FormField>
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <FormField label={t.validFrom} error={errors.validFrom?.message} hint={t.validHint}>
              <Input type="date" className="tabular-nums" {...register('validFrom')} />
            </FormField>
            <FormField label={t.validUntil} error={errors.validUntil?.message}>
              <Input type="date" className="tabular-nums" {...register('validUntil')} />
            </FormField>
            <FormField
              label={t.maxRedemptions}
              error={errors.maxRedemptions?.message}
              hint={t.maxRedemptionsHint}
            >
              <Input inputMode="numeric" className="tabular-nums" {...register('maxRedemptions')} />
            </FormField>
            <FormField label={t.perUserLimit} error={errors.perUserLimit?.message}>
              <Input inputMode="numeric" className="tabular-nums" {...register('perUserLimit')} />
            </FormField>
          </div>

          <Controller
            control={control}
            name="isActive"
            render={({ field }) => (
              <Label className="flex min-h-11 cursor-pointer items-center gap-3 font-normal">
                <Checkbox
                  checked={field.value}
                  onCheckedChange={(c) => field.onChange(c === true)}
                />
                {t.isActive}
              </Label>
            )}
          />

          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="secondary">
                {strings.common.actions.cancel}
              </Button>
            </DialogClose>
            <Button type="submit" disabled={mutation.isPending}>
              {mutation.isPending ? t.submitting : coupon ? t.submitEdit : t.submitCreate}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
