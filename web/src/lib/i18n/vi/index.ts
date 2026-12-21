/**
 * Chuỗi hiển thị tiếng Việt, tách theo khu vực. Mọi văn bản người dùng nhìn thấy đặt ở đây,
 * không rải trong component. Dùng `format()` để thay biến `{ten}` trong mẫu câu.
 */
import { admin } from './admin'
import { ai } from './ai'
import { assignments } from './assignments'
import { auth } from './auth'
import { blog } from './blog'
import { booking } from './booking'
import { chat } from './chat'
import { classroom } from './classroom'
import { common } from './common'
import { coupons } from './coupons'
import { design } from './design'
import { errors } from './errors'
import { gamification } from './gamification'
import { guest } from './guest'
import { legal } from './legal'
import { notifications } from './notifications'
import { publicPages } from './public'
import { quizBattle } from './quizBattle'
import { shell } from './shell'
import { student } from './student'
import { tutor } from './tutor'
import { wallet } from './wallet'

export const strings = {
  app: common.app,
  common,
  public: publicPages,
  booking,
  shell,
  errors,
  auth,
  design,
  student,
  wallet,
  tutor,
  admin,
  notifications,
  legal,
  chat,
  classroom,
  ai,
  gamification,
  assignments,
  coupons,
  blog,
  quizBattle,
  guest,
} as const

/** Thay `{ten}` trong mẫu câu bằng giá trị tương ứng; biến thiếu giữ nguyên. */
export function format(template: string, vars: Record<string, string | number>): string {
  return template.replace(/\{(\w+)\}/g, (match, key: string) =>
    key in vars ? String(vars[key]) : match,
  )
}
