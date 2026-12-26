import { cva, type VariantProps } from 'class-variance-authority'
import { Slot } from 'radix-ui'
import * as React from 'react'

import { cn } from '@/lib/cn'

/**
 * Nút theo docs/design/HE-THONG-THIET-KE.md: bo `rounded-control` 8px, không bóng, focus vòng primary/40,
 * cao tối thiểu 44px trên mobile (40px từ `md`). Mỗi vùng tối đa một nút `primary`.
 */
const buttonVariants = cva(
  "inline-flex shrink-0 items-center justify-center gap-2 rounded-control text-base font-semibold whitespace-nowrap transition-[background-color,border-color,color,opacity,transform] duration-200 ease-standard outline-none select-none focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:ring-offset-2 focus-visible:ring-offset-background active:translate-y-px disabled:pointer-events-none disabled:opacity-50 aria-disabled:pointer-events-none aria-disabled:opacity-50 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-5",
  {
    variants: {
      variant: {
        primary: 'bg-primary text-primary-foreground hover:opacity-90',
        secondary:
          'border border-border bg-surface text-foreground hover:border-primary hover:bg-accent hover:text-accent-foreground',
        ghost: 'text-foreground hover:bg-accent hover:text-accent-foreground',
        danger: 'bg-danger text-surface hover:opacity-90',
        link: 'h-auto px-0 font-medium text-primary underline-offset-4 hover:underline md:h-auto',
      },
      size: {
        default: 'h-11 px-5 md:h-10 md:px-4',
        sm: 'h-11 px-3 text-sm md:h-8',
        lg: 'h-12 px-6',
        icon: 'size-11 md:size-10',
        'icon-sm': 'size-11 md:size-8',
      },
    },
    compoundVariants: [{ variant: 'link', className: 'px-0' }],
    defaultVariants: {
      variant: 'primary',
      size: 'default',
    },
  },
)

function Button({
  className,
  variant = 'primary',
  size = 'default',
  asChild = false,
  ...props
}: React.ComponentProps<'button'> &
  VariantProps<typeof buttonVariants> & {
    asChild?: boolean
  }) {
  const Comp = asChild ? Slot.Root : 'button'

  return (
    <Comp
      data-slot="button"
      data-variant={variant}
      data-size={size}
      className={cn(buttonVariants({ variant, size, className }))}
      {...props}
    />
  )
}

// eslint-disable-next-line react-refresh/only-export-components -- mẫu chuẩn của shadcn/ui
export { Button, buttonVariants }
