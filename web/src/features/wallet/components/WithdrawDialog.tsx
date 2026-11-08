import { zodResolver } from '@hookform/resolvers/zod'
import type { FocusEvent } from 'react'
import { useMemo } from 'react'
import { useForm, type Path } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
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
import { formatNumber, formatVnd } from '@/lib/format'
import { applyServerErrors } from '@/lib/forms'
import { format, strings } from '@/lib/i18n/vi'

import { useCreateWithdrawal } from '../queries'
import { MIN_WITHDRAWAL, withdrawSchema, type WithdrawInput, type WithdrawValues } from '../schemas'

const t = strings.wallet.withdrawals.dialog
const FIELDS: readonly Path<WithdrawInput>[] = [
  'amount',
  'bankName',
  'bankAccount',
  'accountHolder',
]
/** Mã lỗi nghiệp vụ ⇒ trường để hiện ngay dưới ô nhập. */
const CODE_FIELD: Record<string, Path<WithdrawInput>> = {
  'withdrawal.invalid_amount': 'amount',
  'wallet.insufficient_funds': 'amount',
  'withdrawal.invalid_bank': 'bankName',
  'withdrawal.invalid_bank_account': 'bankAccount',
  'withdrawal.invalid_account_holder': 'accountHolder',
}

const EMPTY: WithdrawInput = { amount: '', bankName: '', bankAccount: '', accountHolder: '' }

/**
 * Yêu cầu rút tiền: số tiền ≤ số dư dùng được, thông tin ngân hàng bắt buộc. Số tài khoản không
 * được giữ lại sau khi gửi (form reset), danh sách chỉ hiện số đã che từ API.
 */
export function WithdrawDialog({
  available,
  open,
  onOpenChange,
}: {
  available: number
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const create = useCreateWithdrawal()
  const schema = useMemo(() => withdrawSchema(available), [available])
  const {
    register,
    handleSubmit,
    setValue,
    setError,
    reset,
    formState: { errors },
  } = useForm<WithdrawInput, unknown, WithdrawValues>({
    resolver: zodResolver(schema),
    defaultValues: EMPTY,
  })

  const change = (next: boolean) => {
    if (!next) {
      reset(EMPTY)
      create.reset()
    }
    onOpenChange(next)
  }

  const submit = handleSubmit((v) =>
    create.mutate(
      {
        amount: v.amount,
        bankName: v.bankName,
        bankAccount: v.bankAccount,
        accountHolder: v.accountHolder,
      },
      {
        onSuccess: (w) => {
          toast.success(format(t.success, { amount: formatVnd(w.amount) }))
          change(false)
        },
        onError: (error) => {
          if (applyServerErrors(error, setError, FIELDS)) return
          const field = isApiError(error) && error.code ? CODE_FIELD[error.code] : undefined
          if (field) setError(field, { type: 'server', message: getErrorMessage(error) })
        },
      },
    ),
  )

  const showGeneral =
    create.isError &&
    !(isApiError(create.error) && (create.error.errors || CODE_FIELD[create.error.code ?? '']))

  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogContent>
        <form noValidate onSubmit={submit} className="grid gap-5">
          <DialogHeader>
            <DialogTitle>{t.title}</DialogTitle>
            <DialogDescription>
              {format(t.description, { available: formatVnd(available) })}
            </DialogDescription>
          </DialogHeader>
          {showGeneral && <InlineAlert>{getErrorMessage(create.error)}</InlineAlert>}
          <FormField
            label={t.amount}
            error={errors.amount?.message}
            hint={format(t.amountHint, { min: formatVnd(MIN_WITHDRAWAL) })}
            labelAside={
              <Button
                type="button"
                variant="link"
                size="sm"
                className="text-sm"
                onClick={() =>
                  setValue('amount', formatNumber(available), { shouldValidate: true })
                }
              >
                {t.all}
              </Button>
            }
          >
            <Input
              inputMode="numeric"
              autoComplete="off"
              className="tabular-nums"
              {...register('amount', {
                onBlur: (e: FocusEvent<HTMLInputElement>) => {
                  const n = Number(e.target.value.replace(/[.\s,]/g, ''))
                  if (e.target.value && Number.isInteger(n) && n > 0)
                    setValue('amount', formatNumber(n))
                },
              })}
            />
          </FormField>
          <FormField label={t.bankName} error={errors.bankName?.message}>
            <Input
              autoComplete="off"
              placeholder={t.bankNamePlaceholder}
              {...register('bankName')}
            />
          </FormField>
          <FormField
            label={t.bankAccount}
            error={errors.bankAccount?.message}
            hint={t.bankAccountHint}
          >
            <Input
              inputMode="numeric"
              autoComplete="off"
              className="tabular-nums"
              {...register('bankAccount')}
            />
          </FormField>
          <FormField label={t.accountHolder} error={errors.accountHolder?.message}>
            <Input
              autoComplete="off"
              placeholder={t.accountHolderPlaceholder}
              {...register('accountHolder')}
            />
          </FormField>
          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="secondary">
                {strings.common.actions.cancel}
              </Button>
            </DialogClose>
            <Button type="submit" disabled={create.isPending}>
              {create.isPending ? t.submitting : t.submit}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
