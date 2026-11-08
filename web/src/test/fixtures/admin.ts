import { http, HttpResponse } from 'msw'

import type { components } from '@/api/generated/schema'
import { authStore } from '@/features/auth'
import { authResponse, meResponse } from '@/test/fixtures/auth'
import { apiUrl, server } from '@/test/msw'

type AuthUser = components['schemas']['AuthUserDto']

export const adminUser: AuthUser = {
  id: '99999999-9999-4999-8999-999999999999',
  email: 'admin@tutorplatform.local',
  fullName: 'Quản trị viên',
  roles: ['Admin'],
}

/** Đăng nhập sẵn admin (access token trong bộ nhớ) + `/api/users/me`, `/api/auth/refresh`. */
export function signInAdmin() {
  authStore.setSession(authResponse(adminUser))
  server.use(
    http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(adminUser))),
    http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(adminUser))),
  )
}

export function paged<T>(items: T[], page = 1, pageSize = 20, totalCount = items.length) {
  return { items, page, pageSize, totalCount, totalPages: Math.ceil(totalCount / pageSize) }
}

/** Bật/tắt bố cục desktop (`min-width: 768px`) cho bảng dữ liệu. */
export function setDesktop(desktop: boolean) {
  window.matchMedia = (query: string) =>
    ({
      matches: desktop && query.includes('min-width: 768px'),
      media: query,
      onchange: null,
      addEventListener: () => {},
      removeEventListener: () => {},
      addListener: () => {},
      removeListener: () => {},
      dispatchEvent: () => false,
    }) as MediaQueryList
}
