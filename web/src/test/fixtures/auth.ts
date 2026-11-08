import type { components } from '@/api/generated/schema'

type AuthResponse = components['schemas']['AuthResponse']
type AuthUser = components['schemas']['AuthUserDto']

export const studentUser: AuthUser = {
  id: '11111111-1111-4111-8111-111111111111',
  email: 'minhanh@vidu.vn',
  fullName: 'Lê Minh Anh',
  roles: ['Student'],
}

export const tutorUser: AuthUser = {
  id: '22222222-2222-4222-8222-222222222222',
  email: 'lan@vidu.vn',
  fullName: 'Nguyễn Thị Lan',
  roles: ['Tutor'],
}

let counter = 0

/** Phản hồi đăng nhập/refresh giả: mỗi lần gọi sinh cặp token mới (xoay vòng như backend). */
export function authResponse(user: AuthUser = studentUser, ttlMs = 15 * 60_000): AuthResponse {
  counter += 1
  return {
    accessToken: `access-${counter}`,
    accessTokenExpiresAt: new Date(Date.now() + ttlMs).toISOString(),
    refreshToken: `refresh-${counter}`,
    refreshTokenExpiresAt: new Date(Date.now() + 7 * 86_400_000).toISOString(),
    user,
  }
}

export function meResponse(user: AuthUser = studentUser) {
  return { ...user, emailConfirmed: true, createdAt: '2026-11-01T00:00:00Z' }
}
