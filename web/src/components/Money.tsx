import { cn } from '@/lib/cn'
import { formatVnd, toMoney } from '@/lib/format'

interface MoneyProps {
  value: number | string | null | undefined
  /** Hiện dấu `+` cho số dương (dòng giao dịch ví). */
  signed?: boolean
  className?: string
}

/**
 * Số tiền VND, `tabular-nums` để thẳng cột. Ký hiệu `₫` tách riêng, luôn chữ sans và nhỏ hơn
 * phần số một chút: khi số tiền dùng serif cỡ lớn (ví, thẻ gia sư), glyph `₫` của Lora
 * (chữ đ gạch chân) không còn lấn át con số. `textContent` vẫn là "375.000 ₫".
 */
export function Money({ value, signed = false, className }: MoneyProps) {
  const n = toMoney(value)
  const text = formatVnd(n)
  const prefix = signed && n > 0 ? '+' : ''
  const symbolAt = text.lastIndexOf('₫')
  if (symbolAt === -1) return <span className={cn('tabular-nums', className)}>{prefix + text}</span>
  return (
    <span className={cn('tabular-nums', className)}>
      {prefix + text.slice(0, symbolAt)}
      <span className="font-sans text-[0.72em] font-medium">{text.slice(symbolAt)}</span>
    </span>
  )
}
