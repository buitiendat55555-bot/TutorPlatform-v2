import { CaretDownIcon } from '@phosphor-icons/react'
import * as React from 'react'

import { cn } from '@/lib/cn'

/**
 * `<select>` gốc của trình duyệt, chỉnh theo token (cao 44px mobile / 40px desktop, viền 1px,
 * focus vòng primary/40). Dùng cho bộ lọc: bàn phím, trình đọc màn hình và bộ chọn của điện thoại
 * hoạt động sẵn, không cần popover.
 */
function NativeSelect({ className, children, ...props }: React.ComponentProps<'select'>) {
  return (
    <div className={cn('relative', className)}>
      <select
        data-slot="native-select"
        className={cn(
          'h-11 w-full min-w-0 appearance-none rounded-control border border-input bg-surface py-2 pr-9 pl-3 text-base text-foreground transition-[color,box-shadow] outline-none disabled:cursor-not-allowed disabled:opacity-50 md:h-10',
          'focus-visible:border-primary focus-visible:ring-2 focus-visible:ring-primary/40',
          'aria-invalid:border-danger',
        )}
        {...props}
      >
        {children}
      </select>
      <CaretDownIcon
        aria-hidden="true"
        className="pointer-events-none absolute top-1/2 right-3 size-4 -translate-y-1/2 text-muted-foreground"
      />
    </div>
  )
}

export { NativeSelect }
