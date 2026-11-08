/**
 * Chuỗi hiển thị tiếng Việt, tách theo khu vực. Mọi văn bản người dùng nhìn thấy đặt ở đây,
 * không rải trong component. Dùng `format()` để thay biến `{ten}` trong mẫu câu.
 */
import { auth } from './auth'
import { common } from './common'
import { design } from './design'
import { errors } from './errors'
import { home } from './home'
import { shell } from './shell'

export const strings = {
  app: common.app,
  common,
  home,
  shell,
  errors,
  auth,
  design,
} as const

/** Thay `{ten}` trong mẫu câu bằng giá trị tương ứng; biến thiếu giữ nguyên. */
export function format(template: string, vars: Record<string, string | number>): string {
  return template.replace(/\{(\w+)\}/g, (match, key: string) =>
    key in vars ? String(vars[key]) : match,
  )
}
