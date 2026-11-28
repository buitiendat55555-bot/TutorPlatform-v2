import { render } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { parseBlocks, parseInline } from '../markdown'
import { Markdown } from './Markdown'

const r = String.raw

/** Công thức LaTeX trong câu trả lời trợ giảng (Đợt 3, prompt system-tutor v3) — cùng quy tắc với app. */
describe('công thức LaTeX', () => {
  it('nhận $…$ và \\(…\\) trong câu; không nhầm tiền "$5 và $10"', () => {
    expect(parseInline('Đạo hàm của $x^2$ là $2x$.')).toEqual([
      { kind: 'text', text: 'Đạo hàm của ' },
      { kind: 'math', tex: 'x^2' },
      { kind: 'text', text: ' là ' },
      { kind: 'math', tex: '2x' },
      { kind: 'text', text: '.' },
    ])
    expect(parseInline(r`Vận tốc \(v = \frac{s}{t}\)`)).toContainEqual({
      kind: 'math',
      tex: r`v = \frac{s}{t}`,
    })
    expect(parseInline('Giá $5 và $10')).toEqual([{ kind: 'text', text: 'Giá $5 và $10' }])
    // Trong `code` giữ nguyên.
    expect(parseInline('`$x$`')).toEqual([{ kind: 'code', text: '$x$' }])
  })

  it('công thức khối một dòng, nhiều dòng; khối chưa đóng (đang stream) là chữ', () => {
    expect(parseBlocks(r`Ta có` + '\n' + r`$$x = \frac{-b}{2a}$$` + '\nxong')).toEqual([
      { kind: 'p', lines: ['Ta có'] },
      { kind: 'math', tex: r`x = \frac{-b}{2a}` },
      { kind: 'p', lines: ['xong'] },
    ])
    expect(parseBlocks(r`\[` + '\na^2 + b^2\n' + r`\]`)).toEqual([
      { kind: 'math', tex: 'a^2 + b^2' },
    ])
    expect(parseBlocks('$$\nx^2')).toEqual([{ kind: 'p', lines: ['x^2'] }])
  })

  it('dựng bằng KaTeX; lệnh nguy hiểm (\\href javascript:) không thành link', () => {
    const { container } = render(
      <Markdown text={r`Ta có $\sqrt{x}$` + '\n\n' + r`$$\href{javascript:alert(1)}{bấm}$$`} />,
    )
    expect(container.querySelectorAll('.katex').length).toBe(2)
    expect(container.querySelector('a')).toBeNull()
    expect(container.querySelector('[href]')).toBeNull()
  })

  it('chuỗi HTML trong công thức chỉ là chữ', () => {
    const { container } = render(<Markdown text={'$<img src=x onerror=alert(1)>$'} />)
    expect(container.querySelector('img')).toBeNull()
  })
})
