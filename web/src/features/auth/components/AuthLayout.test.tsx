import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { strings } from '@/lib/i18n/vi'

import { AuthLayout } from './AuthLayout'

describe('AuthLayout', () => {
  it('lời nhắn viết tay dùng chữ Patrick Hand và mực tím như app (Vở ô li)', () => {
    render(
      <AuthLayout>
        <p>form</p>
      </AuthLayout>,
    )
    const quote = screen.getByText(strings.auth.aside.quote)
    expect(quote).toHaveClass('font-hand', 'text-ink')
    expect(quote).not.toHaveClass('text-foreground')
  })
})
