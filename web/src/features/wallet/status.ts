import type { StatusTone } from '@/components/StatusBadge'

import type { WithdrawalStatus } from './queries'

/** Màu trạng thái yêu cầu rút tiền (dùng chung trang gia sư và admin). */
export const WITHDRAWAL_TONE: Record<WithdrawalStatus, StatusTone> = {
  Requested: 'warning',
  Paid: 'success',
  Rejected: 'danger',
  Cancelled: 'muted',
}
