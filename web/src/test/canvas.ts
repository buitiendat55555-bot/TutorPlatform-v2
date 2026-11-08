import type { Ctx2D } from '@/features/classroom/whiteboard/renderer'

/** Canvas giả: ghi lại lời gọi và giá trị thuộc tính tại thời điểm vẽ. */
export function recordingCtx() {
  const calls: { fn: string; args: unknown[]; style?: unknown; alpha?: number }[] = []
  const ctx = {
    strokeStyle: '' as unknown,
    fillStyle: '' as unknown,
    lineWidth: 1,
    lineCap: 'butt',
    lineJoin: 'miter',
    globalAlpha: 1,
    font: '',
    textBaseline: 'alphabetic',
  } as Record<string, unknown>
  for (const fn of [
    'save',
    'restore',
    'beginPath',
    'moveTo',
    'lineTo',
    'stroke',
    'fill',
    'arc',
    'ellipse',
    'rect',
    'fillRect',
    'clearRect',
    'fillText',
    'setTransform',
  ]) {
    ctx[fn] = (...args: unknown[]) =>
      calls.push({
        fn,
        args,
        style:
          fn === 'fillText' || fn === 'fill' || fn === 'fillRect' ? ctx.fillStyle : ctx.strokeStyle,
        alpha: ctx.globalAlpha as number,
      })
  }
  return { ctx: ctx as unknown as Ctx2D, calls }
}
