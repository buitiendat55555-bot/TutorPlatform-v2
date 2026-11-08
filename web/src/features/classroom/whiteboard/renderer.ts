import { BOARD_PAPER } from './palette'
import type { Stroke } from './tools'

/** Phần của `CanvasRenderingContext2D` renderer dùng (test thay bằng bản ghi lời gọi). */
export type Ctx2D = Pick<
  CanvasRenderingContext2D,
  | 'save'
  | 'restore'
  | 'beginPath'
  | 'moveTo'
  | 'lineTo'
  | 'stroke'
  | 'fill'
  | 'arc'
  | 'ellipse'
  | 'rect'
  | 'fillRect'
  | 'clearRect'
  | 'fillText'
> & {
  strokeStyle: CanvasRenderingContext2D['strokeStyle']
  fillStyle: CanvasRenderingContext2D['fillStyle']
  lineWidth: number
  lineCap: CanvasLineCap
  lineJoin: CanvasLineJoin
  globalAlpha: number
  font: string
  textBaseline: CanvasTextBaseline
}

/** Tỉ lệ khung bảng cố định (16:10) để toạ độ chuẩn hoá khớp ở mọi thiết bị. */
export const BOARD_ASPECT = 16 / 10

const round4 = (v: number) => Math.round(v * 10_000) / 10_000
const clamp01 = (v: number) => (v < 0 ? 0 : v > 1 ? 1 : v)

/** Điểm con trỏ (px trong viewport) ⇒ toạ độ chuẩn hoá 0..1 theo khung bảng, 4 chữ số thập phân. */
export function normalizePoint(
  clientX: number,
  clientY: number,
  rect: { left: number; top: number; width: number; height: number },
): [number, number] {
  if (rect.width <= 0 || rect.height <= 0) return [0, 0]
  return [
    round4(clamp01((clientX - rect.left) / rect.width)),
    round4(clamp01((clientY - rect.top) / rect.height)),
  ]
}

/** Độ dày nét theo px: đơn vị là phần nghìn chiều rộng bảng. */
export function strokeWidthPx(width: number, boardWidth: number): number {
  return Math.max(1, (width * boardWidth) / 1000)
}

/** Cắt danh sách điểm thành các đoạn ≤ `max` điểm; đoạn sau bắt đầu bằng điểm cuối đoạn trước (liền nét). */
export function splitPoints(points: [number, number][], max: number): [number, number][][] {
  if (points.length <= max) return [points]
  const out: [number, number][][] = []
  let start = 0
  while (start < points.length - 1) {
    const end = Math.min(points.length, start + max)
    out.push(points.slice(start, end))
    start = end - 1
  }
  return out
}

/** Vẽ một nét (đã chuẩn hoá) lên canvas cỡ `w × h` px. Chữ vẽ bằng `fillText` (không DOM/HTML). */
export function drawStroke(ctx: Ctx2D, s: Stroke, w: number, h: number) {
  const pts = s.points
  if (pts.length === 0) return
  const lw = strokeWidthPx(s.width, w)
  ctx.save()
  ctx.lineCap = 'round'
  ctx.lineJoin = 'round'
  ctx.lineWidth = lw
  ctx.strokeStyle = s.tool === 'eraser' ? BOARD_PAPER : s.color
  ctx.fillStyle = s.tool === 'eraser' ? BOARD_PAPER : s.color
  ctx.globalAlpha = s.tool === 'highlighter' ? 0.35 : 1
  const [x0, y0] = [pts[0]![0] * w, pts[0]![1] * h]

  switch (s.tool) {
    case 'text': {
      if (s.text) {
        ctx.font = `500 ${Math.max(10, lw)}px "Be Vietnam Pro", system-ui, sans-serif`
        ctx.textBaseline = 'top'
        s.text.split('\n').forEach((line, i) => ctx.fillText(line, x0, y0 + i * lw * 1.3))
      }
      break
    }
    case 'line':
    case 'rect':
    case 'ellipse': {
      const last = pts[pts.length - 1]!
      const [x1, y1] = [last[0] * w, last[1] * h]
      ctx.beginPath()
      if (s.tool === 'line') {
        ctx.moveTo(x0, y0)
        ctx.lineTo(x1, y1)
      } else if (s.tool === 'rect') {
        ctx.rect(Math.min(x0, x1), Math.min(y0, y1), Math.abs(x1 - x0), Math.abs(y1 - y0))
      } else {
        ctx.ellipse(
          (x0 + x1) / 2,
          (y0 + y1) / 2,
          Math.abs(x1 - x0) / 2,
          Math.abs(y1 - y0) / 2,
          0,
          0,
          Math.PI * 2,
        )
      }
      ctx.stroke()
      break
    }
    default: {
      ctx.beginPath()
      if (pts.length === 1) {
        // Một chấm: vẽ hình tròn đặc.
        ctx.arc(x0, y0, lw / 2, 0, Math.PI * 2)
        ctx.fill()
        break
      }
      ctx.moveTo(x0, y0)
      for (let i = 1; i < pts.length; i++) ctx.lineTo(pts[i]![0] * w, pts[i]![1] * h)
      ctx.stroke()
    }
  }
  ctx.restore()
}

/** Vẽ lại toàn bộ bảng từ danh sách nét (khi resize/devicePixelRatio, undo, xoá). */
export function renderBoard(ctx: Ctx2D, strokes: readonly Stroke[], w: number, h: number) {
  ctx.save()
  ctx.globalAlpha = 1
  ctx.fillStyle = BOARD_PAPER
  ctx.fillRect(0, 0, w, h)
  ctx.restore()
  for (const s of strokes) drawStroke(ctx, s, w, h)
}
