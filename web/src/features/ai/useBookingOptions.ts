import { useAuthState } from '@/features/auth'
import { useMyBookings } from '@/features/booking/queries'

import type { BookingOption } from './components/DocumentDialogs'

/** Lựa chọn buổi học đã xác nhận để gắn tài liệu (học viên và gia sư của buổi đều đọc được). */
export function useBookingOptions(): BookingOption[] {
  const { activeRole } = useAuthState()
  const bookings = useMyBookings({
    as: activeRole === 'Tutor' ? 'tutor' : 'student',
    status: 'Confirmed',
    page: 1,
    pageSize: 50,
  })
  return (bookings.data?.items ?? []).map((b) => ({
    id: b.id,
    label: `${b.subjectName} ${b.gradeLevelName} · ${b.counterpartName}`,
  }))
}
