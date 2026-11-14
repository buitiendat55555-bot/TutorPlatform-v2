import { cn } from '@/lib/cn'
import { formatVnd, toMoney } from '@/lib/format'

interface MoneyProps {
  value: number | string | null | undefined
  /** Hiện dấu `+` cho số dương (dòng giao dịch ví). */
  signed?: boolean
  className?: string
}

/**
 * Số tiền VND, `tabular-nums` để thẳng cột. Khi dùng serif cỡ lớn (ví, thẻ gia sư), ký hiệu `₫`
 * tự lấy glyph sans qua font `TP Dong` (unicode-range U+20AB, xem `styles/index.css`).
 */
export function Money({ value, signed = false, className }: MoneyProps) {
  const n = toMoney(value)
  const text = formatVnd(n)
  return (
    <span className={cn('tabular-nums', className)}>{signed && n > 0 ? `+${text}` : text}</span>
  )
}
