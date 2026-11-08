import * as React from 'react'
import { cn } from '@/lib/cn'

function Input({ className, type, ...props }: React.ComponentProps<'input'>) {
  return (
    <input
      type={type}
      data-slot="input"
      className={cn(
        'h-11 w-full min-w-0 rounded-control border border-input bg-surface px-3 py-2 text-base text-foreground transition-[color,box-shadow] outline-none file:inline-flex file:h-7 file:border-0 file:bg-transparent file:text-sm file:font-medium file:text-foreground placeholder:text-muted-foreground disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50 md:h-10',
        'focus-visible:border-primary focus-visible:ring-2 focus-visible:ring-primary/40',
        'aria-invalid:border-danger',
        className,
      )}
      {...props}
    />
  )
}

export { Input }
