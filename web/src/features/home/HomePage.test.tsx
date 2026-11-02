import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { renderRoute } from '@/test/render'

describe('HomePage', () => {
  it('hiển thị tiêu đề chính chứa tên TutorPlatform', async () => {
    renderRoute('/')

    const heading = await screen.findByRole('heading', { level: 1 })
    expect(heading).toHaveTextContent('TutorPlatform')
  })

  it('có đoạn mô tả tiếng Việt về gia sư và trợ giảng AI chạy cục bộ', async () => {
    renderRoute('/')

    expect(await screen.findByText(/kết nối .*gia sư/i)).toBeInTheDocument()
    expect(screen.getByText(/trợ giảng AI chạy ngay trên máy/i)).toBeInTheDocument()
  })

  it('có đúng một nút hành động chính', async () => {
    renderRoute('/')

    const primary = await screen.findAllByTestId('primary-cta')
    expect(primary).toHaveLength(1)
    expect(primary[0]).toHaveAccessibleName(/tìm gia sư/i)
  })

  it('không hiển thị số liệu thống kê bịa đặt', async () => {
    renderRoute('/')

    await screen.findByRole('heading', { level: 1 })
    expect(document.body.textContent).not.toMatch(/\d[\d.,]*\s*\+/)
  })
})
