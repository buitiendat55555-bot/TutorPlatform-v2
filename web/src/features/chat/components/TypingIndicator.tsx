import { format, strings } from '@/lib/i18n/vi'

/** "Lan đang nhập…" — vùng `aria-live` luôn có mặt để trình đọc màn hình đọc khi đổi. */
export function TypingIndicator({ name, active }: { name: string; active: boolean }) {
  return (
    <div aria-live="polite" className="min-h-6 px-4 text-sm text-muted-foreground sm:px-6">
      {active && (
        <p className="flex items-center gap-2 pb-1">
          <span aria-hidden="true" className="flex gap-0.5">
            <span className="size-1.5 animate-pulse rounded-full bg-muted-foreground motion-reduce:animate-none" />
            <span className="size-1.5 animate-pulse rounded-full bg-muted-foreground [animation-delay:150ms] motion-reduce:animate-none" />
            <span className="size-1.5 animate-pulse rounded-full bg-muted-foreground [animation-delay:300ms] motion-reduce:animate-none" />
          </span>
          {format(strings.chat.typing, { name })}
        </p>
      )}
    </div>
  )
}
