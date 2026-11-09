import { MagnifyingGlassIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { NavLink } from 'react-router'

import { Input } from '@/components/ui/input'
import { cn } from '@/lib/cn'
import { formatShortDay, formatTime, toVnDate } from '@/lib/format'
import { strings } from '@/lib/i18n/vi'

import type { AiConversation } from '../api'

const t = strings.ai.assistant

type Group = 'today' | 'week' | 'older'

function dayNumber(value: string | number | Date) {
  const p = toVnDate(value)
  return Date.UTC(p.year, p.month - 1, p.day) / 86_400_000
}

function groupOf(value: string, now: number): Group {
  const diff = dayNumber(now) - dayNumber(value)
  if (diff <= 0) return 'today'
  if (diff < 7) return 'week'
  return 'older'
}

/** Bỏ dấu để tìm "dao ham" khớp "Đạo hàm". */
const fold = (s: string) => s.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/gi, 'd').toLowerCase()

/** Cột danh sách cuộc trò chuyện (thiết kế §2.1): nhóm theo ngày, tìm, mục chọn `primary-soft`. */
export function ConversationList({ conversations }: { conversations: AiConversation[] }) {
  const [query, setQuery] = useState('')
  const [now] = useState(() => Date.now())
  const q = fold(query.trim())
  const shown = q
    ? conversations.filter((c) => fold(c.title || t.untitled).includes(q))
    : conversations
  const groups: Record<Group, AiConversation[]> = { today: [], week: [], older: [] }
  for (const c of shown) groups[groupOf(c.lastMessageAt, now)].push(c)

  return (
    <div className="flex min-h-0 flex-1 flex-col gap-3">
      <label className="relative mx-4 block">
        <span className="sr-only">{t.searchLabel}</span>
        <MagnifyingGlassIcon
          size={18}
          aria-hidden="true"
          className="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-muted-foreground"
        />
        <Input
          type="search"
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          placeholder={t.searchPlaceholder}
          className="pl-9"
        />
      </label>
      <nav aria-label={t.listLabel} className="min-h-0 flex-1 overflow-y-auto px-2 pb-4">
        {shown.length === 0 && (
          <p className="px-2 py-3 text-sm text-muted-foreground">{t.noMatch}</p>
        )}
        {(['today', 'week', 'older'] as const).map(
          (g) =>
            groups[g].length > 0 && (
              <section key={g} className="mt-2">
                <h2 className="px-2 pb-1 font-sans text-xs font-semibold tracking-wide text-muted-foreground uppercase">
                  {t.groups[g]}
                </h2>
                <ul className="flex flex-col gap-0.5">
                  {groups[g].map((c) => (
                    <li key={c.id}>
                      <NavLink
                        to={`/tro-giang/${c.id}`}
                        className={({ isActive }) =>
                          cn(
                            'flex min-h-11 flex-col justify-center rounded-control px-2 py-2 outline-none hover:bg-accent focus-visible:ring-2 focus-visible:ring-primary/40',
                            isActive && 'bg-primary-soft',
                          )
                        }
                      >
                        {({ isActive }) => (
                          <>
                            <span
                              className={cn(
                                'truncate text-sm text-foreground',
                                isActive && 'font-semibold text-primary',
                              )}
                            >
                              {c.title || t.untitled}
                            </span>
                            <span className="text-xs text-muted-foreground tabular-nums">
                              {g === 'today'
                                ? formatTime(c.lastMessageAt)
                                : formatShortDay(c.lastMessageAt)}
                            </span>
                          </>
                        )}
                      </NavLink>
                    </li>
                  ))}
                </ul>
              </section>
            ),
        )}
      </nav>
    </div>
  )
}
