import { Avatar } from '@/components/Avatar'
import { Money } from '@/components/Money'
import { usePolicy } from '@/features/config/policy'
import { cn } from '@/lib/cn'
import { formatDecimal, formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { bookingTotal, formatSlot } from '../format'
import { sessionAmount } from '../slots'

const t = strings.booking.summary

export interface BookingSummaryProps {
  tutorId: string
  tutorName: string
  /** `avatarUrl` từ hồ sơ gia sư; không có ⇒ chân dung vẽ tay. */
  tutorAvatarUrl?: string | null
  subjectName?: string
  gradeName?: string
  mode?: 'Online' | 'Offline'
  startsAt?: Date | null
  durationMinutes: number
  weeks: number
  hourlyRate: number
  className?: string
}

/** Tóm tắt đặt lịch (thiết kế §3.2): gia sư, môn, thời gian, cách tính tiền, tổng. */
export function BookingSummary({
  tutorId,
  tutorName,
  tutorAvatarUrl,
  subjectName,
  gradeName,
  mode,
  startsAt,
  durationMinutes,
  weeks,
  hourlyRate,
  className,
}: BookingSummaryProps) {
  const policy = usePolicy()
  const total = bookingTotal(hourlyRate, durationMinutes, weeks)
  const hours = formatDecimal(durationMinutes / 60)
  const details = [subjectName, gradeName, mode && strings.public.modes[mode]].filter(Boolean)

  return (
    <section
      aria-label={t.title}
      className={cn(
        'flex flex-col gap-4 overflow-hidden rounded-card border border-border bg-surface p-5 pt-4',
        className,
      )}
    >
      <div aria-hidden="true" className="-mx-5 -mt-4 h-1 bg-primary" />
      <div className="flex items-center gap-3">
        <Avatar id={tutorId} src={tutorAvatarUrl} size="sm" className="size-12" />
        <div className="min-w-0">
          <p className="truncate font-serif text-lg font-semibold text-foreground">{tutorName}</p>
          {details.length > 0 && (
            <p className="text-sm text-muted-foreground">{details.join(' · ')}</p>
          )}
        </div>
      </div>
      <dl className="flex flex-col gap-1 text-sm">
        <dt className="text-muted-foreground">{t.when}</dt>
        <dd className="font-medium text-foreground tabular-nums">
          {startsAt ? formatSlot(startsAt, durationMinutes) : t.notChosen}
        </dd>
        {weeks > 1 && <dd className="text-muted-foreground">{format(t.recurring, { weeks })}</dd>}
      </dl>
      <div className="flex flex-col gap-1 border-t border-border pt-4 text-sm">
        <p className="flex justify-between gap-3 text-muted-foreground">
          <span>{format(t.perSession, { hours, rate: formatVnd(hourlyRate) })}</span>
          <Money value={sessionAmount(hourlyRate, durationMinutes)} />
        </p>
        {weeks > 1 && (
          <p className="flex justify-between gap-3 text-muted-foreground">
            <span>{format(t.sessions, { count: weeks })}</span>
          </p>
        )}
        <p className="mt-3 flex items-baseline justify-between gap-3 border-t border-dashed border-border pt-3 text-foreground">
          <span className="font-medium">{t.total}</span>
          <Money value={total} className="font-serif text-2xl font-semibold" />
        </p>
      </div>
      <p className="text-xs text-muted-foreground">
        {policy ? format(t.escrow, { hours: policy.disputeWindowHours }) : t.escrowGeneric}
      </p>
    </section>
  )
}
