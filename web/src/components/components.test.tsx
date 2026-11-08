import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'

import { ApiError } from '@/api/problem'
import { DateTime } from '@/components/DateTime'
import { ErrorState } from '@/components/ErrorState'
import { Money } from '@/components/Money'
import { pageItems } from '@/components/pageItems'
import { Pagination } from '@/components/Pagination'
import { StatusBadge } from '@/components/StatusBadge'
import { ThemeToggle } from '@/components/ThemeToggle'

describe('pageItems', () => {
  it('ít trang thì hiện đủ', () => {
    expect(pageItems(1, 5)).toEqual([1, 2, 3, 4, 5])
  })

  it('nhiều trang thì rút gọn quanh trang hiện tại', () => {
    expect(pageItems(1, 10)).toEqual([1, 2, 'ellipsis-end', 10])
    expect(pageItems(5, 10)).toEqual([1, 'ellipsis-start', 4, 5, 6, 'ellipsis-end', 10])
    expect(pageItems(10, 10)).toEqual([1, 'ellipsis-start', 9, 10])
  })
})

describe('Pagination', () => {
  it('hiển thị khoảng đang xem và đánh dấu trang hiện tại bằng aria-current', () => {
    render(<Pagination page={2} pageSize={12} totalCount={37} onPageChange={() => {}} />)
    expect(screen.getByText('Hiển thị 13–24 trên 37')).toBeInTheDocument()
    const nav = screen.getByRole('navigation', { name: 'Phân trang' })
    expect(within(nav).getByRole('button', { name: 'Trang 2' })).toHaveAttribute(
      'aria-current',
      'page',
    )
    expect(within(nav).getByRole('button', { name: 'Trang 1' })).not.toHaveAttribute('aria-current')
  })

  it('trang đầu khoá nút Trước, trang cuối khoá nút Sau', () => {
    const { rerender } = render(
      <Pagination page={1} pageSize={12} totalCount={37} onPageChange={() => {}} />,
    )
    expect(screen.getByRole('button', { name: 'Trước' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Sau' })).toBeEnabled()
    rerender(<Pagination page={4} pageSize={12} totalCount={37} onPageChange={() => {}} />)
    expect(screen.getByRole('button', { name: 'Sau' })).toBeDisabled()
    expect(screen.getByText('Hiển thị 37–37 trên 37')).toBeInTheDocument()
  })

  it('bấm số trang hoặc Sau gọi onPageChange', async () => {
    const onPageChange = vi.fn()
    render(<Pagination page={1} pageSize={10} totalCount={30} onPageChange={onPageChange} />)
    await userEvent.click(screen.getByRole('button', { name: 'Trang 3' }))
    await userEvent.click(screen.getByRole('button', { name: 'Sau' }))
    expect(onPageChange.mock.calls).toEqual([[3], [2]])
  })

  it('một trang hoặc rỗng thì không có điều hướng', () => {
    render(<Pagination page={1} pageSize={10} totalCount={0} onPageChange={() => {}} />)
    expect(screen.getByText('Không có mục nào')).toBeInTheDocument()
    expect(screen.queryByRole('navigation')).not.toBeInTheDocument()
  })
})

describe('ThemeToggle', () => {
  it('nút gọn xoay vòng Hệ thống → Sáng → Tối, đặt data-theme và lưu tp.theme', async () => {
    render(<ThemeToggle />)
    const btn = screen.getByRole('button', { name: /giao diện: theo hệ thống/i })
    await userEvent.click(btn)
    expect(document.documentElement).toHaveAttribute('data-theme', 'light')
    expect(localStorage.getItem('tp.theme')).toBe('light')
    await userEvent.click(screen.getByRole('button', { name: /giao diện: sáng/i }))
    expect(document.documentElement).toHaveAttribute('data-theme', 'dark')
    await userEvent.click(screen.getByRole('button', { name: /giao diện: tối/i }))
    expect(document.documentElement).not.toHaveAttribute('data-theme')
    expect(localStorage.getItem('tp.theme')).toBeNull()
  })

  it('dạng nhóm radio có aria-checked đúng', async () => {
    localStorage.setItem('tp.theme', 'dark')
    render(<ThemeToggle variant="segmented" />)
    const group = screen.getByRole('radiogroup', { name: 'Giao diện' })
    expect(within(group).getByRole('radio', { name: 'Tối' })).toHaveAttribute(
      'aria-checked',
      'true',
    )
    await userEvent.click(within(group).getByRole('radio', { name: 'Sáng' }))
    expect(within(group).getByRole('radio', { name: 'Sáng' })).toHaveAttribute(
      'aria-checked',
      'true',
    )
    expect(document.documentElement).toHaveAttribute('data-theme', 'light')
  })
})

describe('Money, DateTime, StatusBadge, ErrorState', () => {
  it('Money dùng tabular-nums và dấu + khi signed', () => {
    render(<Money value="225000" signed />)
    const el = screen.getByText(/225\.000/)
    expect(el).toHaveClass('tabular-nums')
    expect(el.textContent?.startsWith('+')).toBe(true)
  })

  it('DateTime bọc <time> với ISO và hiển thị giờ VN', () => {
    render(<DateTime value="2026-11-12T12:00:00Z" />)
    const time = screen.getByText('12/11/2026 19:00')
    expect(time.tagName).toBe('TIME')
    expect(time).toHaveAttribute('dateTime', '2026-11-12T12:00:00.000Z')
  })

  it('StatusBadge có chữ, không chỉ dựa vào màu', () => {
    render(<StatusBadge tone="warning">Chờ xác nhận</StatusBadge>)
    expect(screen.getByText('Chờ xác nhận')).toHaveAttribute('data-tone', 'warning')
  })

  it('ErrorState hiển thị câu dễ hiểu và nút Thử lại', async () => {
    const onRetry = vi.fn()
    render(<ErrorState error={new ApiError({ status: 0 })} onRetry={onRetry} />)
    expect(screen.getByRole('alert')).toHaveTextContent(/không kết nối được máy chủ/i)
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }))
    expect(onRetry).toHaveBeenCalledOnce()
  })
})
