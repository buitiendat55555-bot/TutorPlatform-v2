import { clsx, type ClassValue } from 'clsx'
import { extendTailwindMerge } from 'tailwind-merge'

// Báo cho tailwind-merge biết thang cỡ chữ riêng để không nhầm `text-muted-foreground` (màu) với cỡ chữ.
const twMerge = extendTailwindMerge({
  extend: {
    theme: {
      text: ['xs', 'sm', 'base', 'lg', 'xl', '2xl', '3xl', '4xl'],
    },
  },
})

/** Gộp className có điều kiện và loại bỏ lớp Tailwind xung đột. */
export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs))
}
