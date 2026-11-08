/**
 * Định dạng tiền và thời gian cho người dùng Việt Nam.
 * - Tiền: số nguyên VND, `vi-VN` (vd. `1.250.000 ₫`). API trả `number | string` ⇒ `toMoney()`.
 * - Giờ: luôn theo múi `Asia/Ho_Chi_Minh` (UTC+7, không có giờ mùa hè) bất kể múi giờ máy.
 *   Tính bằng cách dịch mốc UTC +7 giờ rồi đọc các trường `getUTC*` — kết quả ổn định,
 *   không phụ thuộc dữ liệu ICU của trình duyệt.
 */

export const VN_TIME_ZONE = 'Asia/Ho_Chi_Minh'
const VN_OFFSET_MS = 7 * 60 * 60 * 1000

const SHORT_WEEKDAYS = ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'] as const
const LONG_WEEKDAYS = [
  'Chủ Nhật',
  'Thứ Hai',
  'Thứ Ba',
  'Thứ Tư',
  'Thứ Năm',
  'Thứ Sáu',
  'Thứ Bảy',
] as const

const vndFormatter = new Intl.NumberFormat('vi-VN', {
  style: 'currency',
  currency: 'VND',
  maximumFractionDigits: 0,
})

const numberFormatter = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 })

/** Đổi giá trị tiền từ API (`number | string`) về số nguyên VND. Không hợp lệ ⇒ `NaN`. */
export function toMoney(value: number | string | null | undefined): number {
  if (value === null || value === undefined || value === '') return Number.NaN
  const n = typeof value === 'number' ? value : Number(value)
  return Number.isFinite(n) ? Math.round(n) : Number.NaN
}

/** `1250000` ⇒ `1.250.000 ₫`. Giá trị không hợp lệ ⇒ `—`. */
export function formatVnd(value: number | string | null | undefined): string {
  const n = toMoney(value)
  return Number.isNaN(n) ? '—' : vndFormatter.format(n)
}

/** Số có dấu chấm ngăn cách hàng nghìn, không ký hiệu tiền (dùng trong ô nhập). */
export function formatNumber(value: number): string {
  return numberFormatter.format(value)
}

const decimalFormatter = new Intl.NumberFormat('vi-VN', {
  minimumFractionDigits: 0,
  maximumFractionDigits: 1,
})

/** Số thập phân một chữ số kiểu Việt Nam: `4.5` ⇒ `4,5`, `1.5` ⇒ `1,5`, `2` ⇒ `2`. */
export function formatDecimal(value: number | string): string {
  const n = typeof value === 'number' ? value : Number(value)
  return Number.isFinite(n) ? decimalFormatter.format(n) : '—'
}

export type DateInput = Date | string | number

function toDate(value: DateInput): Date {
  return value instanceof Date ? value : new Date(value)
}

/** Các trường lịch theo giờ Việt Nam của một thời điểm. `month` từ 1, `weekday` 0 = Chủ Nhật. */
export interface VnDateParts {
  year: number
  month: number
  day: number
  hour: number
  minute: number
  weekday: number
}

export function toVnDate(value: DateInput): VnDateParts {
  const shifted = new Date(toDate(value).getTime() + VN_OFFSET_MS)
  return {
    year: shifted.getUTCFullYear(),
    month: shifted.getUTCMonth() + 1,
    day: shifted.getUTCDate(),
    hour: shifted.getUTCHours(),
    minute: shifted.getUTCMinutes(),
    weekday: shifted.getUTCDay(),
  }
}

/** Giờ địa phương Việt Nam ⇒ thời điểm thật (Date, gửi API bằng `.toISOString()`). */
export function fromVnLocal(year: number, month: number, day: number, hour = 0, minute = 0): Date {
  return new Date(Date.UTC(year, month - 1, day, hour, minute) - VN_OFFSET_MS)
}

const pad = (n: number) => String(n).padStart(2, '0')

/** `12/11/2026` */
export function formatDate(value: DateInput): string {
  const p = toVnDate(value)
  return `${pad(p.day)}/${pad(p.month)}/${p.year}`
}

/** `19:00` */
export function formatTime(value: DateInput): string {
  const p = toVnDate(value)
  return `${pad(p.hour)}:${pad(p.minute)}`
}

/** `12/11/2026 19:00` */
export function formatDateTime(value: DateInput): string {
  return `${formatDate(value)} ${formatTime(value)}`
}

/** `T5, 12/11` */
export function formatShortDay(value: DateInput): string {
  const p = toVnDate(value)
  return `${SHORT_WEEKDAYS[p.weekday]}, ${pad(p.day)}/${pad(p.month)}`
}

/** `Thứ Năm, 12 tháng 11, 2026` */
export function formatLongDate(value: DateInput): string {
  const p = toVnDate(value)
  return `${LONG_WEEKDAYS[p.weekday]}, ${p.day} tháng ${p.month}, ${p.year}`
}

export function shortWeekday(weekday: number): string {
  return SHORT_WEEKDAYS[weekday] ?? ''
}

export function longWeekday(weekday: number): string {
  return LONG_WEEKDAYS[weekday] ?? ''
}

const relativeFormatter = new Intl.RelativeTimeFormat('vi', { numeric: 'auto' })

/** `2 phút trước`, `Hôm qua`, `sau 3 giờ nữa`… Quá 7 ngày ⇒ ngày đầy đủ dạng số. */
export function formatRelative(value: DateInput, now: DateInput = new Date()): string {
  const diffMs = toDate(value).getTime() - toDate(now).getTime()
  const abs = Math.abs(diffMs)
  const minute = 60_000
  const hour = 60 * minute
  const day = 24 * hour
  if (abs < minute) return relativeFormatter.format(0, 'second')
  if (abs < hour) return relativeFormatter.format(Math.round(diffMs / minute), 'minute')
  if (abs < day) return relativeFormatter.format(Math.round(diffMs / hour), 'hour')
  if (abs < 7 * day) return relativeFormatter.format(Math.round(diffMs / day), 'day')
  return formatDate(value)
}

/** Dung lượng tệp: `220 KB`, `1,5 MB` (định dạng số vi-VN). */
export function formatBytes(bytes: number): string {
  if (bytes >= 1024 * 1024)
    return `${formatDecimal(Math.round((bytes / 1024 / 1024) * 10) / 10)} MB`
  return `${Math.max(1, Math.round(bytes / 1024))} KB`
}

/** Cắt giữa tên dài, giữ đuôi tệp: `bao-cao-thang-…-cuoi.pdf`. */
export function truncateMiddle(text: string, max = 36): string {
  if (text.length <= max) return text
  const keep = max - 1
  const tail = Math.ceil(keep * 0.4)
  return `${text.slice(0, keep - tail)}…${text.slice(-tail)}`
}
