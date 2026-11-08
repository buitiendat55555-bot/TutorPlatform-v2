import { strings } from '@/lib/i18n/vi'

export const MAIN_ID = 'noi-dung'

/** Link "bỏ qua, tới nội dung chính" — hiện khi được focus bằng bàn phím. */
export function SkipLink() {
  return (
    <a
      href={`#${MAIN_ID}`}
      className="sr-only rounded-control border border-border bg-surface px-4 py-2 text-sm font-medium text-foreground focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:z-[60]"
    >
      {strings.app.skipToContent}
    </a>
  )
}
