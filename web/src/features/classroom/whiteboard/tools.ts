export type Tool = 'pen' | 'highlighter' | 'eraser' | 'line' | 'rect' | 'ellipse' | 'text'

export const TOOLS: readonly Tool[] = [
  'pen',
  'highlighter',
  'eraser',
  'line',
  'rect',
  'ellipse',
  'text',
]

/** Nét tự do (nhiều điểm) — còn lại là hình 2 điểm [đầu, cuối] hoặc chữ 1 điểm. */
export const FREEHAND: ReadonlySet<Tool> = new Set(['pen', 'highlighter', 'eraser'])
export const SHAPES: ReadonlySet<Tool> = new Set(['line', 'rect', 'ellipse'])

/**
 * Độ dày (1–50, theo hợp đồng) mặc định của từng công cụ. Đơn vị: phần nghìn chiều rộng bảng
 * (`width * boardWidth / 1000` px) để nét trông như nhau trên mọi cỡ màn hình. Với `text` là cỡ chữ.
 */
export const TOOL_WIDTH: Record<Tool, number> = {
  pen: 3,
  highlighter: 18,
  eraser: 28,
  line: 3,
  rect: 3,
  ellipse: 3,
  text: 22,
}

export const MAX_POINTS_PER_STROKE = 2000
export const MAX_TEXT_LENGTH = 500

/** Nét vẽ theo hợp đồng `StrokeDto` (toạ độ chuẩn hoá 0..1 theo khung bảng). */
export interface Stroke {
  id: string
  tool: Tool
  color: string
  width: number
  points: [number, number][]
  text?: string | null
}
