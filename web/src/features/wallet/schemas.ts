import { z } from 'zod'

import { formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

const d = strings.wallet.withdrawals.dialog

/**
 * Mức rút tối thiểu mặc định của backend (`Payments:MinWithdrawal`, 50.000 ₫). API không trả cấu
 * hình này nên web dùng giá trị mặc định để báo sớm; máy chủ vẫn là nguồn sự thật.
 */
export const MIN_WITHDRAWAL = 50_000

const text = (max: number, message: string) => z.string().trim().min(1, message).max(max, message)

/** Form rút tiền: số tiền nguyên ≥ tối thiểu và ≤ số dư dùng được; thông tin ngân hàng bắt buộc. */
export function withdrawSchema(available: number) {
  const min = formatVnd(MIN_WITHDRAWAL)
  return z.object({
    amount: z.preprocess(
      (v) => (typeof v === 'string' ? Number(v.replace(/[.\s,]/g, '') || Number.NaN) : v),
      z
        .number({ error: format(d.amountInvalid, { min }) })
        .int(format(d.amountInvalid, { min }))
        .min(MIN_WITHDRAWAL, format(d.amountInvalid, { min }))
        .max(available, format(d.amountTooHigh, { available: formatVnd(available) })),
    ),
    bankName: text(100, d.bankNameInvalid),
    bankAccount: z
      .string()
      .trim()
      .regex(/^\d{6,20}$/, d.bankAccountInvalid),
    accountHolder: text(100, d.accountHolderInvalid),
  })
}

export type WithdrawInput = z.input<ReturnType<typeof withdrawSchema>>
export type WithdrawValues = z.output<ReturnType<typeof withdrawSchema>>
