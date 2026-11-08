import { formatShortDay, formatTime } from '@/lib/format'

import { sessionAmount } from './slots'

export function bookingTotal(hourlyRate: number, durationMinutes: number, weeks: number) {
  return sessionAmount(hourlyRate, durationMinutes) * weeks
}

/** `T4, 11/11 · 19:00–20:30` */
export function formatSlot(startsAt: Date, durationMinutes: number) {
  const end = new Date(startsAt.getTime() + durationMinutes * 60_000)
  return `${formatShortDay(startsAt)} · ${formatTime(startsAt)}–${formatTime(end)}`
}
