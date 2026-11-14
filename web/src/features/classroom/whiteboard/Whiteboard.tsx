import {
  ArrowCounterClockwiseIcon,
  CircleIcon,
  EraserIcon,
  FloppyDiskIcon,
  HighlighterIcon,
  LineSegmentIcon,
  PencilSimpleIcon,
  RectangleIcon,
  TextTIcon,
  TrashIcon,
  type Icon,
} from '@phosphor-icons/react'
import { useCallback, useEffect, useLayoutEffect, useRef, useState, type PointerEvent } from 'react'

import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { newStrokeId } from './boardState'
import { BOARD_PAPER, PALETTE } from './palette'
import { drawStroke, normalizePoint, renderBoard, type Ctx2D } from './renderer'
import { createPointBatcher } from './strokeBatcher'
import {
  FREEHAND,
  MAX_POINTS_PER_STROKE,
  MAX_TEXT_LENGTH,
  SHAPES,
  TOOL_WIDTH,
  TOOLS,
  type Stroke,
  type Tool,
} from './tools'

const t = strings.classroom.board

/** Nét tự do dài được gửi từng đoạn để bên kia thấy gần như trực tiếp. */
const LIVE_FLUSH_MS = 400

const TOOL_ICONS: Record<Tool, Icon> = {
  pen: PencilSimpleIcon,
  highlighter: HighlighterIcon,
  eraser: EraserIcon,
  line: LineSegmentIcon,
  rect: RectangleIcon,
  ellipse: CircleIcon,
  text: TextTIcon,
}

interface Drawing {
  tool: Tool
  color: string
  width: number
  points: [number, number][]
  /** Id các đoạn đã gửi của nét đang vẽ (để hoàn tác cả nét). */
  committed: string[]
  lastFlush: number
}

export interface WhiteboardProps {
  strokes: readonly Stroke[]
  userId: string
  /** Gửi nét mới (đã thêm vào bảng cục bộ ở phía cha). */
  onDraw: (stroke: Stroke) => void
  /** Hoàn tác một nét của mình (gồm mọi đoạn của nét). */
  onUndo: (strokeIds: string[]) => void
  onClear: () => void
  onSave: () => void
  disabled?: boolean
  saving?: boolean
}

function IconTool({
  label,
  pressed,
  onClick,
  icon: IconCmp,
  disabled,
}: {
  label: string
  pressed?: boolean
  onClick: () => void
  icon: Icon
  disabled?: boolean
}) {
  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <button
          type="button"
          aria-label={label}
          aria-pressed={pressed}
          disabled={disabled}
          onClick={onClick}
          className={cn(
            'inline-flex size-11 shrink-0 items-center justify-center rounded-control border text-foreground transition-colors focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none disabled:opacity-50 md:size-10',
            pressed
              ? 'border-primary bg-primary-soft text-primary'
              : 'border-transparent hover:bg-accent',
          )}
        >
          <IconCmp size={20} aria-hidden="true" />
        </button>
      </TooltipTrigger>
      <TooltipContent>{label}</TooltipContent>
    </Tooltip>
  )
}

/**
 * Bảng trắng cộng tác (W10, thiết kế §4.16): `<canvas>` 2D tự vẽ, toạ độ chuẩn hoá 0..1, khung
 * 16:10, nền giấy sáng ở cả hai chế độ. Hai lớp canvas: lớp nền vẽ lại toàn bộ từ danh sách nét
 * (resize/devicePixelRatio, undo, xoá); lớp trên vẽ nét đang kéo theo `requestAnimationFrame`.
 * Chữ vẽ bằng `fillText` (không chèn HTML). Ctrl+Z hoàn tác nét của mình.
 */
export function Whiteboard({
  strokes,
  userId,
  onDraw,
  onUndo,
  onClear,
  onSave,
  disabled,
  saving,
}: WhiteboardProps) {
  const containerRef = useRef<HTMLDivElement>(null)
  const baseRef = useRef<HTMLCanvasElement>(null)
  const overlayRef = useRef<HTMLCanvasElement>(null)
  const [size, setSize] = useState({ w: 0, h: 0 })
  const [tool, setTool] = useState<Tool>('pen')
  const [color, setColor] = useState<string>(PALETTE[0].hex)
  const [text, setText] = useState<{ x: number; y: number; value: string } | null>(null)
  const [confirmClear, setConfirmClear] = useState(false)
  const drawing = useRef<Drawing | null>(null)
  const myStrokes = useRef<string[][]>([])

  // ---- Kích thước + devicePixelRatio ----
  useLayoutEffect(() => {
    const el = containerRef.current
    if (!el) return
    const update = () => {
      const rect = el.getBoundingClientRect()
      setSize((s) =>
        s.w === Math.round(rect.width) && s.h === Math.round(rect.height)
          ? s
          : { w: Math.round(rect.width), h: Math.round(rect.height) },
      )
    }
    update()
    const ro = new ResizeObserver(update)
    ro.observe(el)
    return () => ro.disconnect()
  }, [])

  const context = useCallback((canvas: HTMLCanvasElement | null): Ctx2D | null => {
    const ctx = canvas?.getContext('2d') as Ctx2D | null | undefined
    return ctx ?? null
  }, [])

  useEffect(() => {
    const dpr = window.devicePixelRatio || 1
    for (const c of [baseRef.current, overlayRef.current]) {
      if (!c || size.w === 0) continue
      c.width = Math.round(size.w * dpr)
      c.height = Math.round(size.h * dpr)
      ;(c.getContext('2d') as CanvasRenderingContext2D | null)?.setTransform(dpr, 0, 0, dpr, 0, 0)
    }
  }, [size])

  useEffect(() => {
    const ctx = context(baseRef.current)
    if (ctx && size.w > 0) renderBoard(ctx, strokes, size.w, size.h)
  }, [strokes, size, context])

  const drawOverlay = useCallback(() => {
    const ctx = context(overlayRef.current)
    if (!ctx) return
    ctx.clearRect(0, 0, size.w, size.h)
    const d = drawing.current
    if (d && d.points.length > 0)
      drawStroke(
        ctx,
        { id: 'live', tool: d.tool, color: d.color, width: d.width, points: d.points },
        size.w,
        size.h,
      )
  }, [context, size])

  // ---- Gửi nét ----
  const commit = useCallback(
    (d: Drawing, extra: Partial<Stroke> = {}) => {
      const stroke: Stroke = {
        id: newStrokeId(userId),
        tool: d.tool,
        color: d.color,
        width: d.width,
        points: d.points,
        text: null,
        ...extra,
      }
      d.committed.push(stroke.id)
      onDraw(stroke)
      return stroke
    },
    [onDraw, userId],
  )

  const flushChunk = useCallback(
    (d: Drawing) => {
      if (d.points.length < 2) return
      commit(d)
      // Đoạn sau bắt đầu từ điểm cuối đoạn trước để nét liền.
      d.points = [d.points[d.points.length - 1]!]
      d.lastFlush = Date.now()
    },
    [commit],
  )

  const batcher = useRef<ReturnType<typeof createPointBatcher> | null>(null)
  useEffect(() => {
    const b = createPointBatcher((pts) => {
      const d = drawing.current
      if (!d) return
      for (const p of pts) {
        d.points.push(p)
        if (d.points.length >= MAX_POINTS_PER_STROKE) flushChunk(d)
      }
      if (Date.now() - d.lastFlush >= LIVE_FLUSH_MS) flushChunk(d)
      drawOverlay()
    })
    batcher.current = b
    return () => b.dispose()
  }, [drawOverlay, flushChunk])

  function point(e: PointerEvent<HTMLCanvasElement>): [number, number] {
    return normalizePoint(e.clientX, e.clientY, e.currentTarget.getBoundingClientRect())
  }

  function onPointerDown(e: PointerEvent<HTMLCanvasElement>) {
    if (disabled || e.button > 0) return
    const p = point(e)
    if (tool === 'text') {
      e.preventDefault()
      setText({ x: p[0], y: p[1], value: '' })
      return
    }
    e.currentTarget.setPointerCapture(e.pointerId)
    drawing.current = {
      tool,
      color,
      width: TOOL_WIDTH[tool],
      points: SHAPES.has(tool) ? [p, p] : [p],
      committed: [],
      lastFlush: Date.now(),
    }
    drawOverlay()
  }

  function onPointerMove(e: PointerEvent<HTMLCanvasElement>) {
    const d = drawing.current
    if (!d) return
    const p = point(e)
    if (FREEHAND.has(d.tool)) batcher.current?.add(p)
    else {
      d.points = [d.points[0]!, p]
      drawOverlay()
    }
  }

  function onPointerUp() {
    const d = drawing.current
    if (!d) return
    batcher.current?.flush()
    drawing.current = null
    if (FREEHAND.has(d.tool)) {
      // Chấm đơn (chưa gửi đoạn nào) vẫn là một nét; phần thừa 1 điểm sau khi đã gửi đoạn thì bỏ.
      if (d.points.length >= 2 || d.committed.length === 0) commit(d)
    } else {
      const [a, b] = [d.points[0]!, d.points[1]!]
      if (Math.abs(a[0] - b[0]) + Math.abs(a[1] - b[1]) > 0.002) commit(d)
    }
    if (d.committed.length > 0) myStrokes.current.push(d.committed)
    drawOverlay()
  }

  function submitText() {
    if (!text) return
    const value = text.value.trim().slice(0, MAX_TEXT_LENGTH)
    setText(null)
    if (!value) return
    const d: Drawing = {
      tool: 'text',
      color,
      width: TOOL_WIDTH.text,
      points: [[text.x, text.y]],
      committed: [],
      lastFlush: 0,
    }
    commit(d, { text: value })
    myStrokes.current.push(d.committed)
  }

  const undo = useCallback(() => {
    // Bỏ các nét đã bị xoá khỏi bảng (đối phương hoàn tác/xoá bảng).
    const present = new Set(strokes.map((s) => s.id))
    while (myStrokes.current.length > 0) {
      const ids = myStrokes.current.pop()!.filter((id) => present.has(id))
      if (ids.length > 0) {
        onUndo(ids)
        return
      }
    }
  }, [onUndo, strokes])

  useEffect(() => {
    function onKey(e: KeyboardEvent) {
      const target = e.target as HTMLElement | null
      if (target?.closest('input, textarea, [contenteditable="true"]')) return
      if ((e.ctrlKey || e.metaKey) && !e.shiftKey && e.key.toLowerCase() === 'z') {
        e.preventDefault()
        undo()
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [undo])

  return (
    <div className="flex min-h-0 flex-col gap-3">
      <div
        role="toolbar"
        aria-label={t.toolbar}
        // Xuống dòng thay vì cuộn ngang: vùng cuộn chứa toàn nút bị khoá (chưa vào lớp) không nhận
        // focus được bằng bàn phím (axe scrollable-region-focusable).
        className="flex flex-wrap items-center gap-1 rounded-card border border-border bg-surface p-1.5"
      >
        {TOOLS.map((id) => (
          <IconTool
            key={id}
            label={t.tools[id]}
            icon={TOOL_ICONS[id]}
            pressed={tool === id}
            disabled={disabled}
            onClick={() => setTool(id)}
          />
        ))}
        <span aria-hidden="true" className="mx-1 h-6 w-px shrink-0 bg-border max-sm:hidden" />
        <div role="radiogroup" aria-label={t.colors} className="flex shrink-0 items-center gap-0.5">
          {PALETTE.map((c) => (
            <button
              key={c.id}
              type="button"
              role="radio"
              aria-checked={color === c.hex}
              aria-label={t.colorNames[c.id]}
              disabled={disabled}
              onClick={() => setColor(c.hex)}
              className={cn(
                'inline-flex size-11 items-center justify-center rounded-full focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:size-9',
              )}
            >
              <span
                className={cn(
                  'size-5 rounded-full border border-foreground/25',
                  color === c.hex && 'ring-2 ring-primary ring-offset-2 ring-offset-surface',
                )}
                style={{ backgroundColor: c.hex }}
              />
            </button>
          ))}
        </div>
        <span aria-hidden="true" className="mx-1 h-6 w-px shrink-0 bg-border max-sm:hidden" />
        <IconTool
          label={t.undo}
          icon={ArrowCounterClockwiseIcon}
          onClick={undo}
          disabled={disabled}
        />
        <IconTool
          label={t.clear}
          icon={TrashIcon}
          onClick={() => setConfirmClear(true)}
          disabled={disabled}
        />
        <Button
          variant="ghost"
          size="sm"
          className="ml-auto shrink-0"
          disabled={disabled || saving}
          onClick={onSave}
        >
          <FloppyDiskIcon aria-hidden="true" />
          {t.save}
        </Button>
      </div>
      <div
        ref={containerRef}
        className="relative aspect-[16/10] w-full overflow-hidden rounded-card border border-border"
        style={{ backgroundColor: BOARD_PAPER }}
      >
        <canvas
          ref={baseRef}
          role="img"
          aria-label={t.label}
          className="absolute inset-0 size-full"
        />
        <canvas
          ref={overlayRef}
          aria-hidden="true"
          data-testid="board-input"
          className={cn(
            'absolute inset-0 size-full touch-none',
            disabled ? 'cursor-not-allowed' : tool === 'text' ? 'cursor-text' : 'cursor-crosshair',
          )}
          onPointerDown={onPointerDown}
          onPointerMove={onPointerMove}
          onPointerUp={onPointerUp}
          onPointerCancel={onPointerUp}
        />
        {text && (
          <input
            autoFocus
            aria-label={t.textLabel}
            placeholder={t.textPrompt}
            maxLength={MAX_TEXT_LENGTH}
            value={text.value}
            onChange={(e) => setText({ ...text, value: e.target.value })}
            onKeyDown={(e) => {
              if (e.key === 'Enter') submitText()
              if (e.key === 'Escape') setText(null)
            }}
            onBlur={submitText}
            style={{
              left: `${text.x * 100}%`,
              top: `${text.y * 100}%`,
              color,
              backgroundColor: BOARD_PAPER,
            }}
            className="absolute min-w-40 rounded-control border border-primary px-2 py-1 text-base shadow-soft outline-none"
          />
        )}
      </div>

      <AlertDialog open={confirmClear} onOpenChange={setConfirmClear}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t.clearTitle}</AlertDialogTitle>
            <AlertDialogDescription>{t.clearBody}</AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>{strings.common.actions.cancel}</AlertDialogCancel>
            <AlertDialogAction variant="danger" onClick={onClear}>
              {t.clearConfirm}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
