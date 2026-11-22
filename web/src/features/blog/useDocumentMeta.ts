import { useEffect } from 'react'

/**
 * Đặt `<title>` và `<meta name="description">` (đã có sẵn trong index.html) khi trang mở; trả lại
 * giá trị cũ khi rời trang. `undefined` ⇒ giữ nguyên (vd. đang tải).
 */
export function useDocumentMeta(title: string | undefined, description?: string) {
  useEffect(() => {
    if (title === undefined) return
    const prevTitle = document.title
    const meta = document.querySelector<HTMLMetaElement>('meta[name="description"]')
    const prevDescription = meta?.getAttribute('content') ?? null
    document.title = title
    if (meta && description) meta.setAttribute('content', description)
    return () => {
      document.title = prevTitle
      if (meta && prevDescription !== null) meta.setAttribute('content', prevDescription)
    }
  }, [title, description])
}
