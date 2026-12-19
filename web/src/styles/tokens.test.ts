/// <reference types="node" />
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'

import { describe, expect, it } from 'vitest'

// Đọc file gốc: cấu hình Vitest `css: false` làm `?raw` của file .css trả chuỗi rỗng.
const tokensCss = readFileSync(resolve(process.cwd(), 'src/styles/tokens.css'), 'utf8')

/**
 * Bảng màu nhận diện "Vở ô li" (ADR 0026, skill `ui-design-system` mục 3), theo tên token web (quy ước
 * shadcn/ui). Nguồn sự thật: mobile/lib/core/theme/app_colors.dart — "muted" của app (chữ phụ) là
 * `muted-foreground`, "surfaceAlt" là `muted`, "accent" (vàng mai) là `highlight`.
 */
const SKILL_LIGHT = {
  background: '#f4f6f3',
  surface: '#ffffff',
  foreground: '#14201b',
  muted: '#eaefeb',
  'muted-foreground': '#566660',
  border: '#dae2dd',
  primary: '#0b6b55',
  'primary-foreground': '#ffffff',
  'primary-soft': '#ddf0e8',
  highlight: '#f5b300',
  'highlight-foreground': '#14201b',
  success: '#1f7a4a',
  warning: '#a0600a',
  danger: '#c2352b',
  ink: '#5b3fc4',
  'grid-line': '#e2e0f0',
  'margin-line': '#f0b9b0',
}

const SKILL_DARK = {
  background: '#0e1613',
  surface: '#15201c',
  foreground: '#e8efea',
  muted: '#1c2a25',
  'muted-foreground': '#9aaca4',
  border: '#26372f',
  primary: '#4ccfa5',
  'primary-foreground': '#04201a',
  'primary-soft': '#173a30',
  highlight: '#ffce4a',
  'highlight-foreground': '#14201b',
  success: '#5cd08e',
  warning: '#f0b44c',
  danger: '#ff7a6b',
  ink: '#b7a4ff',
  'grid-line': '#1d2b26',
  'margin-line': '#4b2c2a',
}

/** Lấy nội dung khối `{ ... }` ngay sau selector (khối không lồng nhau). */
function blockAfter(selector: string, from = 0): string {
  const start = tokensCss.indexOf(selector, from)
  expect(start, `không tìm thấy selector ${selector}`).toBeGreaterThanOrEqual(0)
  const open = tokensCss.indexOf('{', start)
  const close = tokensCss.indexOf('}', open)
  return tokensCss.slice(open + 1, close)
}

function colorVars(block: string): Record<string, string> {
  const vars: Record<string, string> = {}
  for (const match of block.matchAll(/--([a-z-]+):\s*(#[0-9a-fA-F]{3,8})\s*;/g)) {
    const [, name, value] = match
    if (name && value) vars[name] = value.toLowerCase()
  }
  return vars
}

const lightVars = colorVars(blockAfter(':root {'))
const systemDarkVars = colorVars(
  blockAfter(
    ":root:not([data-theme='light'])",
    tokensCss.indexOf('@media (prefers-color-scheme: dark)'),
  ),
)
const forcedDarkVars = colorVars(blockAfter(':root.dark'))

describe('tokens.css', () => {
  it('chế độ sáng khớp bảng màu của skill ui-design-system', () => {
    expect(lightVars).toMatchObject(SKILL_LIGHT)
  })

  it('chế độ tối theo hệ điều hành khớp bảng màu của skill', () => {
    expect(systemDarkVars).toMatchObject(SKILL_DARK)
  })

  it('tối ép bằng data-theme/.dark giống hệt tối theo hệ điều hành (hai khối khai báo trùng không được lệch nhau)', () => {
    expect(forcedDarkVars).toEqual(systemDarkVars)
  })
})

/** Tỉ lệ tương phản WCAG giữa hai màu hex #rrggbb. */
function contrast(a: string, b: string): number {
  const luminance = (hex: string) => {
    const [r = 0, g = 0, bl = 0] = [1, 3, 5].map((i) => {
      const v = parseInt(hex.slice(i, i + 2), 16) / 255
      return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4
    })
    return 0.2126 * r + 0.7152 * g + 0.0722 * bl
  }
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x) as [number, number]
  return (hi + 0.05) / (lo + 0.05)
}

describe('tokens.css — quy ước tên shadcn/ui', () => {
  it.each([
    ['sáng', lightVars],
    ['tối', systemDarkVars],
  ])('chế độ %s: chữ trên nền vàng mai (--highlight-foreground) đạt ≥ 4.5:1', (_, vars) => {
    expect(contrast(vars['highlight-foreground']!, vars['highlight']!)).toBeGreaterThanOrEqual(4.5)
  })

  it.each([
    ['sáng', lightVars],
    ['tối', systemDarkVars],
  ])('chế độ %s: --muted là nền nhạt, chữ phụ trên nó đạt tương phản ≥ 4.5:1', (_, vars) => {
    const bg = vars['muted']
    const fg = vars['muted-foreground']
    expect(bg).toBeDefined()
    expect(fg).toBeDefined()
    expect(contrast(fg!, bg!)).toBeGreaterThanOrEqual(4.5)
  })

  it.each([
    ['sáng', lightVars],
    ['tối', systemDarkVars],
  ])('chế độ %s: chữ và chữ trạng thái đạt AA (≥ 4.5:1) trên nền trang và nền thẻ', (_, vars) => {
    for (const fg of [
      'foreground',
      'muted-foreground',
      'primary',
      'success',
      'warning',
      'danger',
    ]) {
      for (const bg of ['background', 'surface']) {
        expect(contrast(vars[fg]!, vars[bg]!), `${fg} trên ${bg}`).toBeGreaterThanOrEqual(4.5)
      }
    }
    expect(contrast(vars['primary-foreground']!, vars['primary']!)).toBeGreaterThanOrEqual(4.5)
  })

  it('vàng mai (highlight) không đủ tương phản làm chữ trên nền sáng — chỉ dùng làm nền/icon/vạch', () => {
    // Nếu test này đổi kết quả thì xem lại quy ước "không làm màu chữ" trong tokens.css và skill.
    expect(contrast(lightVars['highlight']!, lightVars['surface']!)).toBeLessThan(3)
  })

  it('khai báo đủ biến bí danh shadcn trong :root', () => {
    const root = blockAfter(':root {')
    for (const name of [
      'card',
      'card-foreground',
      'popover',
      'popover-foreground',
      'secondary',
      'secondary-foreground',
      'accent',
      'accent-foreground',
      'destructive',
      'input',
      'ring',
      'radius',
    ]) {
      expect(root, `thiếu --${name}`).toMatch(new RegExp(`--${name}:`))
    }
  })
})

describe('thang cỡ chữ (Đợt 17)', () => {
  it('có đủ bậc tới 8xl — lớp text-6xl/7xl/8xl đang được dùng cho số lớn', () => {
    for (const step of ['5xl', '6xl', '7xl', '8xl']) {
      expect(tokensCss).toMatch(new RegExp(`--text-${step}:\\s*[\\d.]+rem`))
    }
  })
})
