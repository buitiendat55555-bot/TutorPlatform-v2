import { useEffect, useRef, useState, type ReactNode } from 'react'

import { Money } from '@/components/Money'
import { Skeleton } from '@/components/ui/skeleton'
import { toMoney } from '@/lib/format'
import { strings } from '@/lib/i18n/vi'

import type { Wallet } from '../queries'

const t = strings.wallet.balance

function prefersReducedMotion() {
  return (
    typeof window !== 'undefined' &&
    typeof window.matchMedia === 'function' &&
    window.matchMedia('(prefers-reduced-motion: reduce)').matches
  )
}

/** Số dư đếm lên/xuống trong 600ms khi giá trị đổi (lần đầu hiện ngay; tôn trọng reduced-motion). */
function useCountUp(target: number) {
  const [shown, setShown] = useState(target)
  const from = useRef(target)
  useEffect(() => {
    const start = from.current
    from.current = target
    if (start === target || prefersReducedMotion() || typeof requestAnimationFrame !== 'function') {
      setShown(target)
      return
    }
    const began = performance.now()
    let raf = 0
    const step = (ts: number) => {
      const k = Math.min(1, (ts - began) / 600)
      const eased = 1 - Math.pow(1 - k, 3)
      setShown(Math.round(start + (target - start) * eased))
      if (k < 1) raf = requestAnimationFrame(step)
    }
    raf = requestAnimationFrame(step)
    return () => cancelAnimationFrame(raf)
  }, [target])
  return shown
}

export function BalanceSkeleton() {
  return (
    <div
      role="status"
      aria-live="polite"
      className="overflow-hidden rounded-card border border-border bg-surface"
    >
      <span className="sr-only">{t.loading}</span>
      <div className="h-1 bg-border" />
      <div className="flex flex-col gap-4 p-6">
        <Skeleton className="h-3 w-32" />
        <Skeleton className="h-10 w-56" />
        <Skeleton className="h-px w-full" />
        <div className="flex gap-8">
          <Skeleton className="h-5 w-40" />
          <Skeleton className="h-5 w-32" />
        </div>
      </div>
    </div>
  )
}

/**
 * Thẻ số dư kiểu sổ ngân hàng (thiết kế §4.8): vạch trên 4px `primary`, số dư dùng được đậm `font-display`
 * lớn, hai số phụ (đang giữ escrow, chờ rút) bên dưới. Không gradient.
 */
export function BalanceCard({ wallet, action }: { wallet: Wallet; action?: ReactNode }) {
  const available = useCountUp(toMoney(wallet.available))
  return (
    <section
      aria-label={t.label}
      className="overflow-hidden rounded-card border border-border bg-surface"
    >
      <div aria-hidden="true" className="h-1 bg-primary" />
      <div className="flex flex-col gap-5 p-5 sm:p-6">
        <div>
          <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
            {t.available}
          </p>
          <p
            aria-live="polite"
            className="mt-2 font-display text-3xl font-extrabold text-foreground md:text-4xl"
          >
            <Money value={available} />
          </p>
        </div>
        <div className="flex flex-col gap-4 border-t border-border pt-4 sm:flex-row sm:items-center sm:justify-between">
          <dl className="flex flex-col gap-2 sm:flex-row sm:gap-10">
            <div className="flex items-baseline justify-between gap-3 sm:justify-start">
              <dt className="text-sm text-muted-foreground">{t.escrow}</dt>
              <dd className="font-semibold text-foreground">
                <Money value={wallet.escrow} />
              </dd>
            </div>
            <div className="flex items-baseline justify-between gap-3 sm:justify-start">
              <dt className="text-sm text-muted-foreground">{t.withdrawalHold}</dt>
              <dd className="font-semibold text-foreground">
                <Money value={wallet.withdrawalHold} />
              </dd>
            </div>
          </dl>
          {action}
        </div>
      </div>
    </section>
  )
}
