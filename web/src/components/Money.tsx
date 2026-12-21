import { cn } from '@/lib/cn'
import { formatVnd, toMoney } from '@/lib/format'

interface MoneyProps {
  value: number | string | null | undefined
  /** Hiện dấu `+` cho số dương (dòng giao dịch ví). */
  signed?: boolean
  className?: string
}

/**
 * Số tiền VND, `tabular-nums` để thẳng cột. Ký hiệu `₫` dùng glyph Be Vietnam Pro
 * như phần số (Đợt 11 đã bỏ chữ serif và font phụ `TP Dong`).
 */
export function Money({ value, signed = false, className }: MoneyProps) {
  const n = toMoney(value)
  const text = formatVnd(n)
  return (
    <span className={cn('tabular-nums', className)}>{signed && n > 0 ? `+${text}` : text}</span>
  )
}
