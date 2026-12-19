import {
  ArrowLeftIcon,
  ArrowRightIcon,
  ListIcon,
  ShuffleIcon,
  SquaresFourIcon,
} from '@phosphor-icons/react'
import { useEffect, useState } from 'react'

import { Button } from '@/components/ui/button'
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table'
import { cn } from '@/lib/cn'
import { useMediaQuery } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

import type { Flashcard } from '../api'

const t = strings.ai.flashcards
type Memory = Record<number, 'known' | 'unknown'>

function loadMemory(deckId: string): Memory {
  try {
    const raw = localStorage.getItem(`tp.ai.flash.${deckId}`)
    return raw ? (JSON.parse(raw) as Memory) : {}
  } catch {
    return {}
  }
}

function saveMemory(deckId: string, memory: Memory) {
  try {
    localStorage.setItem(`tp.ai.flash.${deckId}`, JSON.stringify(memory))
  } catch {
    // Trình duyệt chặn bộ nhớ: trạng thái nhớ chỉ sống trong phiên.
  }
}

/**
 * Bộ flashcard (thiết kế §2.5): thẻ là `button` lật bằng Space/Enter/chạm, ←/→ chuyển, 1 = chưa
 * nhớ, 2 = đã nhớ. Lật bằng `rotateY` 200ms; `prefers-reduced-motion` ⇒ đổi mặt bằng crossfade.
 * Trạng thái nhớ lưu cục bộ theo id bộ thẻ (GĐ7 chưa có API).
 */
export function FlashcardDeck({ deckId, cards }: { deckId: string; cards: Flashcard[] }) {
  const reduced = useMediaQuery('(prefers-reduced-motion: reduce)')
  const [order, setOrder] = useState(() => cards.map((_, i) => i))
  const [pos, setPos] = useState(0)
  const [flipped, setFlipped] = useState(false)
  const [list, setList] = useState(false)
  const [memory, setMemory] = useState<Memory>(() => loadMemory(deckId))
  const index = order[pos] ?? 0
  const card = cards[index]!

  const go = (delta: number) => {
    setFlipped(false)
    setPos((p) => Math.min(cards.length - 1, Math.max(0, p + delta)))
  }
  const mark = (value: 'known' | 'unknown') => {
    const next = { ...memory, [index]: value }
    setMemory(next)
    saveMemory(deckId, next)
    if (pos < cards.length - 1) go(1)
  }

  useEffect(() => {
    if (list) return
    function onKey(e: KeyboardEvent) {
      const target = e.target as HTMLElement | null
      if (target && ['INPUT', 'TEXTAREA', 'SELECT'].includes(target.tagName)) return
      if (e.key === 'ArrowRight') go(1)
      else if (e.key === 'ArrowLeft') go(-1)
      else if (e.key === '1') mark('unknown')
      else if (e.key === '2') mark('known')
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  })

  const known = Object.values(memory).filter((v) => v === 'known').length
  const unknown = Object.values(memory).filter((v) => v === 'unknown').length

  const toolbar = (
    <div className="flex flex-wrap items-center gap-2">
      {!list && (
        <span className="mr-auto text-sm text-muted-foreground tabular-nums">
          {format(t.progress, { current: pos + 1, total: cards.length })}
        </span>
      )}
      {!list && (
        <Button
          variant="ghost"
          size="sm"
          onClick={() => {
            setOrder((o) => [...o].sort(() => Math.random() - 0.5))
            setPos(0)
            setFlipped(false)
          }}
        >
          <ShuffleIcon aria-hidden="true" />
          {t.shuffle}
        </Button>
      )}
      <Button
        variant="ghost"
        size="sm"
        className={cn(list && 'mr-auto')}
        onClick={() => setList((l) => !l)}
      >
        {list ? <SquaresFourIcon aria-hidden="true" /> : <ListIcon aria-hidden="true" />}
        {list ? t.cardMode : t.listMode}
      </Button>
    </div>
  )

  if (list)
    return (
      <div className="flex flex-col gap-4">
        {toolbar}
        <div className="overflow-x-auto rounded-card border border-border bg-surface">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>{t.tableFront}</TableHead>
                <TableHead>{t.tableBack}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {cards.map((c, i) => (
                <TableRow key={i}>
                  <TableCell className="align-top font-medium whitespace-normal">
                    {c.front}
                  </TableCell>
                  <TableCell className="align-top whitespace-normal">{c.back}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      </div>
    )

  const face = (side: 'front' | 'back') => (
    <span
      className={cn(
        'absolute inset-0 flex flex-col rounded-card border border-border p-6 [backface-visibility:hidden]',
        side === 'front' ? 'bg-surface' : 'bg-primary-soft/60',
        !reduced && side === 'back' && '[transform:rotateY(180deg)]',
        reduced && 'transition-opacity duration-150 ease-standard',
        reduced &&
          (side === 'front'
            ? flipped
              ? 'opacity-0'
              : 'opacity-100'
            : flipped
              ? 'opacity-100'
              : 'opacity-0'),
      )}
      aria-hidden={side === 'front' ? flipped : !flipped}
    >
      {side === 'front' ? (
        <span className="m-auto text-center font-display text-xl leading-snug font-extrabold text-foreground md:text-[22px]">
          {card.front}
        </span>
      ) : (
        <span className="my-auto text-left text-base leading-relaxed text-foreground">
          {card.back}
          {card.citation !== null && card.citation !== undefined && (
            <span className="ml-1 text-xs text-primary tabular-nums">
              [{Number(card.citation)}]
            </span>
          )}
        </span>
      )}
      <span className="self-end text-xs text-muted-foreground">
        {side === 'front' ? t.front : t.back} · {t.flipHint}
      </span>
    </span>
  )

  return (
    <div className="flex flex-col gap-5">
      {toolbar}
      <div className="mx-auto w-full max-w-[560px] [perspective:1200px]">
        <button
          type="button"
          data-motion={reduced ? 'fade' : 'rotate'}
          aria-pressed={flipped}
          aria-label={format(flipped ? t.cardLabelBack : t.cardLabelFront, {
            text: flipped ? card.back : card.front,
          })}
          onClick={() => setFlipped((f) => !f)}
          className={cn(
            'relative block aspect-[4/3] w-full rounded-card outline-none focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:ring-offset-2 focus-visible:ring-offset-background sm:aspect-[56/34]',
            !reduced &&
              'transition-transform duration-200 ease-standard [transform-style:preserve-3d]',
            !reduced && flipped && '[transform:rotateY(180deg)]',
          )}
        >
          {face('front')}
          {face('back')}
        </button>
      </div>
      <div className="sticky bottom-0 flex flex-wrap items-center justify-center gap-2 bg-background py-3">
        <Button
          variant="ghost"
          size="icon"
          aria-label={t.previous}
          disabled={pos === 0}
          onClick={() => go(-1)}
        >
          <ArrowLeftIcon aria-hidden="true" />
        </Button>
        <Button variant="secondary" onClick={() => mark('unknown')}>
          {t.unknown}
        </Button>
        <Button onClick={() => mark('known')}>{t.known}</Button>
        <Button
          variant="ghost"
          size="icon"
          aria-label={t.next}
          disabled={pos === cards.length - 1}
          onClick={() => go(1)}
        >
          <ArrowRightIcon aria-hidden="true" />
        </Button>
      </div>
      <p className="text-center text-sm text-muted-foreground tabular-nums">
        {format(t.stats, { known, unknown, left: Math.max(0, cards.length - known - unknown) })}
      </p>
      <p className="hidden text-center text-xs text-muted-foreground md:block">{t.keys}</p>
    </div>
  )
}
