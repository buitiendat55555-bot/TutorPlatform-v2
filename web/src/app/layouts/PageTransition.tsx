import { useEffect, useRef, type ReactNode } from 'react'
import { useLocation } from 'react-router'

/** Giảm chuyển động (hệ điều hành) ⇒ không chạy hiệu ứng. */
function reducedMotion(): boolean {
  return (
    typeof window.matchMedia === 'function' &&
    window.matchMedia('(prefers-reduced-motion: reduce)').matches
  )
}

/**
 * Hiệu ứng chuyển trang (Đợt 17): mỗi lần đổi đường dẫn, nội dung hiện dần + trượt lên 8px trong 240ms.
 * Dùng Web Animations API trên chính khối bọc ⇒ không gắn lại cây con (giữ trạng thái form, cache),
 * đổi `?query` (lọc, phân trang) không chạy lại. Giảm chuyển động hoặc trình duyệt thiếu `animate` ⇒ bỏ qua.
 */
export function PageTransition({
  children,
  className,
}: {
  children: ReactNode
  className?: string
}) {
  const { pathname } = useLocation()
  const ref = useRef<HTMLDivElement>(null)
  const first = useRef(true)

  useEffect(() => {
    // Lần vẽ đầu đã có hiệu ứng tải trang riêng (skeleton) — chỉ chạy khi chuyển trang.
    if (first.current) {
      first.current = false
      return
    }
    const el = ref.current
    if (!el || typeof el.animate !== 'function' || reducedMotion()) return
    const animation = el.animate(
      [
        { opacity: 0, transform: 'translate3d(0, 8px, 0)' },
        { opacity: 1, transform: 'none' },
      ],
      { duration: 240, easing: 'cubic-bezier(0.2, 0, 0, 1)' },
    )
    return () => animation.cancel()
  }, [pathname])

  return (
    <div ref={ref} className={className} data-testid="page-transition">
      {children}
    </div>
  )
}
