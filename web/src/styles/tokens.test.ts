/// <reference types="node" />
import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'

import { describe, expect, it } from 'vitest'

// Đọc file gốc: cấu hình Vitest `css: false` làm `?raw` của file .css trả chuỗi rỗng.
const tokensCss = readFileSync(resolve(process.cwd(), 'src/styles/tokens.css'), 'utf8')

/**
 * Bảng màu bắt buộc của skill `ui-design-system` (mục 3), theo tên token web (quy ước shadcn/ui):
 * "muted" của skill (chữ phụ) là `muted-foreground`, "accent" của skill (cam đất nung) là `highlight`.
 * Mobile kiểm cùng giá trị màu này.
 */
const SKILL_LIGHT = {
  background: '#fbf8f3',
  surface: '#ffffff',
  foreground: '#1b1f23',
  'muted-foreground': '#6b6560',
  border: '#e8e1d6',
  primary: '#0f5c4d',
  'primary-soft': '#e3efeb',
  highlight: '#e07a3f',
  success: '#2f7d4f',
  warning: '#b7791f',
  danger: '#b42318',
}

const SKILL_DARK = {
  background: '#14171a',
  surface: '#1c2024',
  foreground: '#ece7df',
  'muted-foreground': '#a8a29a',
  border: '#2c3238',
  primary: '#3fb59a',
  'primary-soft': '#183a33',
  highlight: '#f0935c',
  success: '#5cc489',
  warning: '#e3a845',
  danger: '#f06a5d',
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

  it('chữ trên nền primary là trắng ở chế độ sáng và nền tối ở chế độ tối (khớp onPrimary của mobile)', () => {
    expect(lightVars['primary-foreground']).toBe('#ffffff')
    expect(systemDarkVars['primary-foreground']).toBe(SKILL_DARK.background)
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
  ])('chế độ %s: --muted là nền nhạt, chữ phụ trên nó đạt tương phản ≥ 4.5:1', (_, vars) => {
    const bg = vars['muted']
    const fg = vars['muted-foreground']
    expect(bg).toBeDefined()
    expect(fg).toBeDefined()
    expect(contrast(fg!, bg!)).toBeGreaterThanOrEqual(4.5)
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
