import {
  BankIcon,
  BellIcon,
  BookOpenTextIcon,
  CalendarCheckIcon,
  ChalkboardTeacherIcon,
  ChartLineUpIcon,
  CpuIcon,
  TicketIcon,
  ChatCircleIcon,
  ClockIcon,
  CreditCardIcon,
  GaugeIcon,
  IdentificationCardIcon,
  MagnifyingGlassIcon,
  MedalIcon,
  NewspaperIcon,
  NotePencilIcon,
  ScalesIcon,
  SealCheckIcon,
  SwordIcon,
  UsersIcon,
  WalletIcon,
  type Icon,
} from '@phosphor-icons/react'

import { strings } from '@/lib/i18n/vi'

export type Role = 'Student' | 'Tutor' | 'Admin'

export const ROLES: readonly Role[] = ['Student', 'Tutor', 'Admin']

export function isRole(value: unknown): value is Role {
  return value === 'Student' || value === 'Tutor' || value === 'Admin'
}

export interface NavItem {
  to: string
  label: string
  /** Nhãn ngắn cho thanh dưới (mobile) khi nhãn đầy đủ bị cắt ở 360–390px. */
  shortLabel?: string
  icon: Icon
  /** Hiện trên thanh dưới (mobile). Tối đa 4 mục; phần còn lại vào "Thêm". */
  bottom?: boolean
  /** Chỉ đánh dấu đang chọn khi khớp chính xác (trang gốc của nhóm). */
  end?: boolean
}

const n = strings.shell.app.nav

/** Menu theo vai trò (thiết kế §2.2). Các trang được dựng dần ở Task 3–10. */
export const NAV_BY_ROLE: Record<Role, NavItem[]> = {
  Student: [
    { to: '/hoc-vien/lich-hoc', label: n.bookings, icon: CalendarCheckIcon, bottom: true },
    { to: '/bai-tap', label: n.assignments, icon: NotePencilIcon },
    { to: '/tim-gia-su', label: n.findTutor, icon: MagnifyingGlassIcon, bottom: true },
    { to: '/tin-nhan', label: n.messages, icon: ChatCircleIcon, bottom: true },
    { to: '/tro-giang', label: n.assistant, icon: BookOpenTextIcon },
    { to: '/vi', label: n.wallet, icon: WalletIcon, bottom: true },
    { to: '/dau-tri', label: n.quizBattle, icon: SwordIcon },
    { to: '/thanh-tich', label: n.achievements, icon: MedalIcon },
    { to: '/thong-bao', label: n.notifications, icon: BellIcon },
  ],
  Tutor: [
    { to: '/gia-su-cua-toi', label: n.tutorHome, icon: GaugeIcon, bottom: true, end: true },
    {
      to: '/gia-su-cua-toi/lich-day',
      label: n.teaching,
      icon: ChalkboardTeacherIcon,
      bottom: true,
    },
    { to: '/gia-su-cua-toi/bai-tap', label: n.assignments, icon: NotePencilIcon },
    { to: '/gia-su-cua-toi/ho-so', label: n.profile, icon: IdentificationCardIcon },
    { to: '/gia-su-cua-toi/lich-ranh', label: n.availability, icon: ClockIcon },
    { to: '/tin-nhan', label: n.messages, icon: ChatCircleIcon, bottom: true },
    { to: '/tro-giang', label: n.assistant, icon: BookOpenTextIcon },
    {
      to: '/vi',
      label: n.walletWithdraw,
      shortLabel: n.wallet,
      icon: WalletIcon,
      bottom: true,
    },
    { to: '/thanh-tich', label: n.achievements, icon: MedalIcon },
    { to: '/thong-bao', label: n.notifications, icon: BellIcon },
  ],
  Admin: [
    { to: '/quan-tri', label: n.adminHome, icon: GaugeIcon, end: true },
    { to: '/quan-tri/gia-su', label: n.adminTutors, icon: SealCheckIcon },
    { to: '/quan-tri/nguoi-dung', label: n.adminUsers, icon: UsersIcon },
    { to: '/quan-tri/thanh-toan', label: n.adminPayments, icon: CreditCardIcon },
    { to: '/quan-tri/khieu-nai', label: n.adminDisputes, icon: ScalesIcon },
    { to: '/quan-tri/rut-tien', label: n.adminWithdrawals, icon: BankIcon },
    { to: '/quan-tri/tai-chinh', label: n.adminFinance, icon: ChartLineUpIcon },
    { to: '/quan-tri/ma-giam-gia', label: n.adminCoupons, icon: TicketIcon },
    { to: '/quan-tri/blog', label: n.adminBlog, icon: NewspaperIcon },
    { to: '/quan-tri/tro-giang', label: n.adminAi, icon: CpuIcon },
    { to: '/quan-tri/dau-tri', label: n.adminQuizBattle, icon: SwordIcon },
  ],
}

/** Trang tài khoản (ảnh đại diện) — mọi vai trò đã đăng nhập. */
export const ACCOUNT_PATH = '/tai-khoan'

/** Trang chủ của từng vai trò (sau đăng nhập / khi đổi vai trò). */
export const HOME_BY_ROLE: Record<Role, string> = {
  Student: '/hoc-vien/lich-hoc',
  Tutor: '/gia-su-cua-toi',
  Admin: '/quan-tri',
}
