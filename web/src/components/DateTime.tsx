import {
  formatDate,
  formatDateTime,
  formatLongDate,
  formatRelative,
  formatShortDay,
  formatTime,
  type DateInput,
} from '@/lib/format'

const formatters = {
  date: formatDate,
  time: formatTime,
  datetime: formatDateTime,
  short: formatShortDay,
  long: formatLongDate,
  relative: (v: DateInput) => formatRelative(v),
} as const

interface DateTimeProps {
  value: DateInput
  format?: keyof typeof formatters
  className?: string
}

/** Thời điểm hiển thị theo giờ Việt Nam, bọc `<time dateTime=ISO>`; tooltip ngày giờ đầy đủ. */
export function DateTime({ value, format = 'datetime', className }: DateTimeProps) {
  const date = value instanceof Date ? value : new Date(value)
  if (Number.isNaN(date.getTime())) return <span className={className}>—</span>
  return (
    <time
      dateTime={date.toISOString()}
      title={format === 'datetime' ? undefined : formatDateTime(date)}
      className={className}
    >
      {formatters[format](date)}
    </time>
  )
}
