import { describe, expect, it } from 'vitest'

import { safeUrl } from './safeUrl'

describe('safeUrl', () => {
  it.each([
    ['https://a.vn/x', 'href', 'https://a.vn/x'],
    ['http://a.vn', 'href', 'http://a.vn/'],
    ['mailto:a@b.vn', 'href', 'mailto:a@b.vn'],
    ['  https://a.vn  ', 'href', 'https://a.vn/'],
    ['javascript:alert(1)', 'href', undefined],
    ['JaVaScRiPt:alert(1)', 'href', undefined],
    ['data:text/html,<b>', 'href', undefined],
    ['//evil.com', 'href', undefined],
    ['/noi-bo', 'href', undefined],
    ['', 'href', undefined],
    ['https://a.vn/i.png', 'src', 'https://a.vn/i.png'],
    ['http://a.vn/i.png', 'src', undefined],
    ['mailto:a@b.vn', 'src', undefined],
    ['https://a.vn', 'cite', undefined],
  ])('safeUrl(%j, %s) = %s', (url, key, expected) => {
    expect(safeUrl(url, key)).toBe(expected)
  })
})
