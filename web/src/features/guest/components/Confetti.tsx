import { useMemo } from 'react'

import { cn } from '@/lib/cn'

const COLORS = ['bg-primary', 'bg-highlight', 'bg-ink', 'bg-danger'] as const

/**
 * Pháo giấy một lần (≈1,4 s) khi khách vào top 3: các mảnh giấy rơi từ mép trên, chỉ animate
 * `transform`/`opacity`. `prefers-reduced-motion` ⇒ không vẽ gì (lớp `motion-reduce:hidden`).
 */
export function Confetti({ pieces = 36, className }: { pieces?: number; className?: string }) {
  const bits = useMemo(
    () =>
      Array.from({ length: pieces }, (_, i) => {
        // Giả ngẫu nhiên ổn định theo chỉ số (ảnh chụp/test không đổi giữa các lần chạy).
        const r = (n: number) => (((Math.sin(i * 12.9898 + n * 78.233) * 43758.5453) % 1) + 1) % 1
        return {
          left: `${Math.round(r(1) * 100)}%`,
          delay: `${Math.round(r(2) * 250)}ms`,
          drift: `${Math.round((r(3) - 0.5) * 160)}px`,
          spin: `${Math.round(r(4) * 720 - 360)}deg`,
          round: r(5) > 0.6,
          color: COLORS[i % COLORS.length],
        }
      }),
    [pieces],
  )
  return (
    <div
      aria-hidden="true"
      data-testid="confetti"
      className={cn(
        'pointer-events-none fixed inset-x-0 top-0 z-50 h-dvh overflow-hidden motion-reduce:hidden',
        className,
      )}
    >
      {bits.map((b, i) => (
        <span
          key={i}
          className={cn(
            'confetti-piece absolute top-0 block h-3 w-2',
            b.round ? 'rounded-full' : 'rounded-[2px]',
            b.color,
          )}
          style={
            {
              left: b.left,
              animationDelay: b.delay,
              '--drift': b.drift,
              '--spin': b.spin,
            } as React.CSSProperties
          }
        />
      ))}
    </div>
  )
}
