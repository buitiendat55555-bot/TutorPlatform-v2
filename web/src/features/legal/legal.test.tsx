import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'

import { renderRoute } from '@/test/render'

describe('Trang pháp lý', () => {
  it('/privacy hiện chính sách quyền riêng tư và đặt tiêu đề trang', async () => {
    renderRoute('/privacy')
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Chính sách quyền riêng tư' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: /Dữ liệu chúng tôi thu thập/ })).toBeInTheDocument()
    expect(document.title).toBe('Chính sách quyền riêng tư · Gia Sư Việt')
  })

  it('/terms hiện điều khoản sử dụng', async () => {
    renderRoute('/terms')
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Điều khoản sử dụng' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: /Hủy lịch và hoàn tiền/ })).toBeInTheDocument()
  })

  it('footer trang công khai có link tới hai trang và điều hướng được', async () => {
    const user = userEvent.setup()
    renderRoute('/privacy')
    const footer = await screen.findByRole('contentinfo')
    await user.click(within(footer).getByRole('link', { name: 'Điều khoản sử dụng' }))
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Điều khoản sử dụng' }),
    ).toBeInTheDocument()
    expect(within(footer).getByRole('link', { name: 'Chính sách quyền riêng tư' })).toHaveAttribute(
      'href',
      '/privacy',
    )
  })
})
