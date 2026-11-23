import { describe, expect, it } from 'vitest'

import { ApiError } from '@/api/problem'

import { aiFailure } from './aiErrors'
import {
  bookingAcceptsAssignments,
  canAiGrade,
  canGrade,
  canSubmit,
  isPastDue,
  isValidScore,
  parseScoreInput,
  statusFromSlug,
  statusTone,
  timeLeftParts,
  toScore,
} from './rules'
import type { Assignment } from './queries'

const NOW = Date.parse('2026-11-16T00:00:00Z')

const asg = (over: Partial<Assignment>) =>
  ({ status: 'Open', dueAt: '2026-11-20T00:00:00Z', submissionText: null, ...over }) as Assignment

describe('canSubmit', () => {
  it('chưa chấm + còn hạn ⇒ nộp được; cho phép nộp lại khi đã nộp', () => {
    expect(canSubmit(asg({}), NOW)).toBe(true)
    expect(canSubmit(asg({ status: 'Submitted' }), NOW)).toBe(true)
  })
  it('đã chấm cuối ⇒ không nộp được dù còn hạn', () => {
    expect(canSubmit(asg({ status: 'Graded' }), NOW)).toBe(false)
  })
  it('đúng thời điểm hạn là đã quá hạn (biên), trước 1 ms còn nộp được', () => {
    const a = asg({ dueAt: new Date(NOW).toISOString() })
    expect(isPastDue(a, NOW)).toBe(true)
    expect(canSubmit(a, NOW)).toBe(false)
    expect(canSubmit(a, NOW - 1)).toBe(true)
  })
})

describe('AI chấm và chấm cuối', () => {
  it('AI chỉ chấm khi đã nộp và bài nộp không rỗng', () => {
    expect(canAiGrade(asg({ status: 'Submitted', submissionText: 'bài làm' }))).toBe(true)
    expect(canAiGrade(asg({ status: 'Submitted', submissionText: '' }))).toBe(false)
    expect(canAiGrade(asg({ status: 'Submitted', submissionText: null }))).toBe(false)
    expect(canAiGrade(asg({ status: 'Open', submissionText: 'x' }))).toBe(false)
    expect(canAiGrade(asg({ status: 'Graded', submissionText: 'x' }))).toBe(false)
  })
  it('gia sư chỉ chấm cuối bài đang ở trạng thái đã nộp', () => {
    expect(canGrade(asg({ status: 'Submitted' }))).toBe(true)
    expect(canGrade(asg({ status: 'Open' }))).toBe(false)
    expect(canGrade(asg({ status: 'Graded' }))).toBe(false)
  })
})

describe('statusTone', () => {
  it('quá hạn chưa nộp ⇒ danger; đã nộp quá hạn vẫn warning; đã chấm ⇒ success', () => {
    const past = '2026-11-10T00:00:00Z'
    expect(statusTone({ status: 'Open', dueAt: past }, NOW)).toBe('danger')
    expect(statusTone({ status: 'Open', dueAt: '2026-11-20T00:00:00Z' }, NOW)).toBe('primary')
    expect(statusTone({ status: 'Submitted', dueAt: past }, NOW)).toBe('warning')
    expect(statusTone({ status: 'Graded', dueAt: past }, NOW)).toBe('success')
  })
})

describe('điểm', () => {
  it('toScore: chuỗi decimal, null, rỗng, rác', () => {
    expect(toScore('8.5')).toBe(8.5)
    expect(toScore(0)).toBe(0)
    expect(toScore(null)).toBeNull()
    expect(toScore('')).toBeNull()
    expect(toScore('abc')).toBeNull()
  })
  it('parseScoreInput từ chối nhiều dấu phân cách và số âm/mũ', () => {
    expect(parseScoreInput('1.2.3')).toBeNaN()
    expect(parseScoreInput('1e1')).toBeNaN()
    expect(parseScoreInput('')).toBeNaN()
    expect(parseScoreInput('7')).toBe(7)
  })
  it('isValidScore: NaN, âm, vượt thang tối đa tuỳ biến, bước 0,5', () => {
    expect(isValidScore(Number.NaN, 10)).toBe(false)
    expect(isValidScore(-0.5, 10)).toBe(false)
    expect(isValidScore(5, 5)).toBe(true)
    expect(isValidScore(5.5, 5)).toBe(false)
    expect(isValidScore(0.5, 10)).toBe(true)
    expect(isValidScore(0.25, 10)).toBe(false)
  })
})

describe('khác', () => {
  it('timeLeftParts quá hạn ⇒ 0/0/0, không âm; lẻ phút bị cắt xuống', () => {
    expect(timeLeftParts('2026-11-10T00:00:00Z', NOW)).toEqual({ d: 0, h: 0, m: 0 })
    expect(timeLeftParts('2026-11-16T00:12:59Z', NOW)).toEqual({ d: 0, h: 0, m: 12 })
  })
  it('lịch đã huỷ/từ chối không nhận bài tập', () => {
    expect(bookingAcceptsAssignments('Completed')).toBe(true)
    expect(bookingAcceptsAssignments('Pending')).toBe(true)
    expect(bookingAcceptsAssignments('Cancelled' as never)).toBe(false)
  })
  it('statusFromSlug(null) ⇒ không lọc', () => {
    expect(statusFromSlug(null)).toBeUndefined()
  })
})

describe('aiFailure: nhánh còn lại', () => {
  it('503 không mã ⇒ ngoại tuyến; 503 mã lạ ⇒ lỗi; lỗi không phải ApiError ⇒ lỗi', () => {
    expect(aiFailure(new ApiError({ status: 503 })).kind).toBe('offline')
    expect(aiFailure(new ApiError({ status: 503, code: 'xyz' })).kind).toBe('error')
    expect(aiFailure(new Error('boom')).kind).toBe('error')
    expect(aiFailure(new ApiError({ status: 0 })).kind).toBe('error')
  })
})
