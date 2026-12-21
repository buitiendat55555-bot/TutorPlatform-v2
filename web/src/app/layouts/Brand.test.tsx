import { render } from '@testing-library/react'
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'

import { BrandMark } from './Brand'

// Đợt 16: logo mới (vở mở + bóng nói, docs/brand/). Component, public/logo.svg và favicon phải cùng hình.
describe('BrandMark', () => {
  it('là logo vở mở + bóng nói, trang trí (ẩn với trình đọc màn hình)', () => {
    const { container } = render(<BrandMark size={48} />)
    const svg = container.querySelector('svg')!
    expect(svg.getAttribute('aria-hidden')).toBe('true')
    expect(svg.getAttribute('width')).toBe('48')
    // Hai trang vở + bóng nói = 3 path tô màu, ba chấm "đang trả lời".
    expect(container.querySelectorAll('circle')).toHaveLength(3)
    const fills = Array.from(container.querySelectorAll('[fill]')).map((n) =>
      n.getAttribute('fill'),
    )
    expect(fills).toContain('var(--brand-sun)')
    expect(fills).toContain('var(--brand-page)')
  })

  it('cùng hình học với public/logo.svg và favicon.svg', () => {
    const { container } = render(<BrandMark />)
    const paths = Array.from(container.querySelectorAll('path')).map((p) => p.getAttribute('d'))
    for (const file of ['public/logo.svg', 'public/favicon.svg']) {
      const svg = readFileSync(resolve(__dirname, '../../..', file), 'utf8')
      for (const d of paths) expect(svg, file).toContain(`d="${d}"`)
      expect(svg).toContain('#1E8A6E')
      expect(svg).toContain('#F4B400')
    }
  })
})
