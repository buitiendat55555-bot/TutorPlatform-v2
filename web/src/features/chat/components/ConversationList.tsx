import { MagnifyingGlassIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { NavLink } from 'react-router'

import { Avatar } from '@/components/Avatar'
import { Input } from '@/components/ui/input'
import { cn } from '@/lib/cn'
import { formatRelative, formatTime, toVnDate } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import type { Conversation } from '../queries'

const t = strings.chat

function preview(c: Conversation, myId: string): string {
  const m = c.lastMessage
  if (!m) return t.noMessages
  const body =
    m.preview ?? (m.type === 'Image' ? t.previewImage : m.type === 'File' ? t.attachmentLabel : '')
  return m.senderId === myId ? `${t.you}: ${body}` : body
}

function shortTime(iso: string, now = new Date()): string {
  const a = toVnDate(iso)
  const b = toVnDate(now)
  const sameDay = a.year === b.year && a.month === b.month && a.day === b.day
  return sameDay ? formatTime(iso) : formatRelative(iso, now)
}

const normalize = (s: string) =>
  s.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/gi, 'd').toLowerCase()

/** Danh sách hội thoại (thiết kế §4.14): tìm theo tên (bỏ dấu), mục đang chọn nền `primary-soft`. */
export function ConversationList({
  conversations,
  myId,
}: {
  conversations: Conversation[]
  myId: string
}) {
  const [query, setQuery] = useState('')
  const q = normalize(query.trim())
  const items = q
    ? conversations.filter((c) => normalize(c.counterpart.fullName).includes(q))
    : conversations

  return (
    <div className="flex min-h-0 flex-1 flex-col">
      <div className="px-4 pb-3">
        <label htmlFor="chat-search" className="sr-only">
          {t.searchLabel}
        </label>
        <div className="relative">
          <MagnifyingGlassIcon
            size={18}
            aria-hidden="true"
            className="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-muted-foreground"
          />
          <Input
            id="chat-search"
            type="search"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder={t.searchPlaceholder}
            className="pl-9"
          />
        </div>
      </div>
      <nav aria-label={t.listLabel} className="min-h-0 flex-1 overflow-y-auto px-2 pb-4">
        {items.length === 0 ? (
          <p className="px-3 py-6 text-sm text-muted-foreground">{t.noMatch}</p>
        ) : (
          <ul className="flex flex-col gap-0.5">
            {items.map((c) => {
              const unread = Number(c.unreadCount)
              return (
                <li key={c.id}>
                  <NavLink
                    to={`/tin-nhan/${c.id}`}
                    className={({ isActive }) =>
                      cn(
                        'flex items-center gap-3 rounded-control border-l-2 px-3 py-2.5 transition-colors focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
                        isActive
                          ? 'border-primary bg-primary-soft'
                          : 'border-transparent hover:bg-accent',
                      )
                    }
                  >
                    <Avatar id={c.counterpart.id} src={c.counterpart.avatarUrl} size="sm" />
                    <span className="flex min-w-0 flex-1 flex-col">
                      <span className="flex items-baseline justify-between gap-2">
                        <span
                          className={cn(
                            'truncate text-sm text-foreground',
                            unread > 0 ? 'font-semibold' : 'font-medium',
                          )}
                        >
                          {c.counterpart.fullName}
                        </span>
                        {c.lastMessageAt && (
                          <time
                            dateTime={c.lastMessageAt}
                            className="shrink-0 text-xs text-muted-foreground tabular-nums"
                          >
                            {shortTime(c.lastMessageAt)}
                          </time>
                        )}
                      </span>
                      <span className="flex items-center justify-between gap-2">
                        <span
                          className={cn(
                            'truncate text-sm',
                            unread > 0 ? 'text-foreground' : 'text-muted-foreground',
                          )}
                        >
                          {preview(c, myId)}
                        </span>
                        {unread > 0 && (
                          <span className="shrink-0 text-xs font-semibold text-primary tabular-nums">
                            <span aria-hidden="true">{unread > 99 ? '99+' : unread}</span>
                            <span className="sr-only">{format(t.unread, { count: unread })}</span>
                          </span>
                        )}
                      </span>
                    </span>
                  </NavLink>
                </li>
              )
            })}
          </ul>
        )}
      </nav>
    </div>
  )
}
