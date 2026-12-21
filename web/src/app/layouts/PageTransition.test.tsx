import { act, render } from '@testing-library/react'
import { useEffect } from 'react'
import { MemoryRouter, useNavigate } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'

import { PageTransition } from './PageTransition'

const nav: { go: (to: string) => void } = { go: () => {} }
function Nav() {
  const navigate = useNavigate()
  useEffect(() => {
    nav.go = (to) => void navigate(to)
  }, [navigate])
  return null
}

function setup(reduce = false) {
  const animate = vi.fn(() => ({ cancel: vi.fn() }))
  Object.defineProperty(HTMLElement.prototype, 'animate', {
    value: animate,
    configurable: true,
    writable: true,
  })
  vi.stubGlobal(
    'matchMedia',
    (q: string) => ({ matches: reduce && q.includes('reduce'), media: q }) as MediaQueryList,
  )
  const view = render(
    <MemoryRouter initialEntries={['/a']}>
      <Nav />
      <PageTransition>
        <input aria-label="giữ trạng thái" defaultValue="" />
      </PageTransition>
    </MemoryRouter>,
  )
  return { animate, view }
}

describe('PageTransition', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
    delete (HTMLElement.prototype as { animate?: unknown }).animate
  })

  it('không chạy lúc vẽ đầu; đổi đường dẫn ⇒ chạy một lần; đổi ?query ⇒ không', () => {
    const { animate } = setup()
    expect(animate).not.toHaveBeenCalled()
    act(() => nav.go('/b'))
    expect(animate).toHaveBeenCalledTimes(1)
    act(() => nav.go('/b?page=2'))
    expect(animate).toHaveBeenCalledTimes(1)
  })

  it('không gắn lại nội dung khi chuyển trang (giữ giá trị ô nhập)', () => {
    const { view } = setup()
    const input = view.getByLabelText('giữ trạng thái') as HTMLInputElement
    input.value = 'Toán 9'
    act(() => nav.go('/c'))
    expect((view.getByLabelText('giữ trạng thái') as HTMLInputElement).value).toBe('Toán 9')
  })

  it('giảm chuyển động ⇒ không có hiệu ứng', () => {
    const { animate } = setup(true)
    act(() => nav.go('/b'))
    expect(animate).not.toHaveBeenCalled()
  })
})
