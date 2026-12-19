import 'katex/dist/katex.min.css'

import katex from 'katex'
import { useLayoutEffect, useRef } from 'react'

import { cn } from '@/lib/cn'

/**
 * Tuỳ chọn an toàn cho chuỗi do model sinh (có thể bị tài liệu chèn lệnh): `trust: false` chặn `\href`, `\url`,
 * `\includegraphics`, `\htmlClass`…; giới hạn kích thước/mở rộng macro để không treo trình duyệt; lỗi cú pháp không
 * ném mà hiện nguyên văn.
 */
const OPTIONS = {
  throwOnError: false,
  trust: false,
  strict: 'ignore',
  maxSize: 10,
  maxExpand: 200,
  output: 'htmlAndMathml',
} as const

/**
 * Một công thức LaTeX (Đợt 3): trong câu (`$…$`) hoặc khối riêng (`$$…$$`, cuộn ngang khi dài). KaTeX tự dựng phần tử
 * vào `span` (không dùng `dangerouslySetInnerHTML` — W13) và tự thoát mọi ký tự của chuỗi đầu vào; trước khi dựng
 * xong hoặc khi dựng lỗi thì hiện nguyên văn.
 */
export function MathTex({ tex, display = false }: { tex: string; display?: boolean }) {
  const ref = useRef<HTMLSpanElement>(null)

  useLayoutEffect(() => {
    const el = ref.current
    if (!el) return
    try {
      katex.render(tex, el, { ...OPTIONS, displayMode: display })
      el.dataset.math = 'katex'
    } catch {
      el.textContent = display ? `$$${tex}$$` : `$${tex}$`
      el.dataset.math = 'raw'
    }
  }, [tex, display])

  return (
    <span
      ref={ref}
      className={cn(display ? 'block overflow-x-auto py-1 text-center' : 'whitespace-nowrap')}
    />
  )
}
