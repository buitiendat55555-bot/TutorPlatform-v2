export type PageItem = number | 'ellipsis-start' | 'ellipsis-end'

/** Danh sách số trang rút gọn: luôn có trang đầu, cuối và ±1 quanh trang hiện tại. */
export function pageItems(page: number, totalPages: number): PageItem[] {
  if (totalPages <= 7) return Array.from({ length: totalPages }, (_, i) => i + 1)
  const items: PageItem[] = [1]
  const start = Math.max(2, page - 1)
  const end = Math.min(totalPages - 1, page + 1)
  if (start > 2) items.push('ellipsis-start')
  for (let p = start; p <= end; p++) items.push(p)
  if (end < totalPages - 1) items.push('ellipsis-end')
  items.push(totalPages)
  return items
}
