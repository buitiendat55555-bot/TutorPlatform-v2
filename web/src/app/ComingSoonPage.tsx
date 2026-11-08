import { HourglassMediumIcon } from '@phosphor-icons/react'

import { PageHeader } from '@/components/PageHeader'
import { strings } from '@/lib/i18n/vi'

/** Chỗ giữ cho trang của vai trò chưa dựng (thay dần ở Task 3–10). */
export function ComingSoonPage({ title }: { title: string }) {
  const t = strings.auth.comingSoon
  return (
    <div className="flex flex-col gap-8">
      <PageHeader title={title} />
      <div className="flex items-start gap-4 rounded-card border border-border bg-surface p-6">
        <HourglassMediumIcon size={24} aria-hidden="true" className="shrink-0 text-primary" />
        <div>
          <h2 className="font-sans text-base font-semibold tracking-normal">{t.title}</h2>
          <p className="mt-1 text-sm text-muted-foreground">{t.body}</p>
        </div>
      </div>
    </div>
  )
}
