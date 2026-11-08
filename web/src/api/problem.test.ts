import { http, HttpResponse } from 'msw'
import { afterEach, describe, expect, it, vi } from 'vitest'

import { api, configureAuth } from '@/api/client'
import { ApiError, getErrorMessage, toApiError, toFieldName } from '@/api/problem'
import { apiUrl, problem, server } from '@/test/msw'

afterEach(() => configureAuth(null))

describe('toApiError', () => {
  it('đọc ProblemDetails kèm code, errors và traceId', async () => {
    const res = new Response(
      JSON.stringify({
        title: 'One or more validation errors occurred.',
        status: 400,
        detail: 'Dữ liệu không hợp lệ',
        code: 'validation',
        traceId: '00-abc',
        errors: { Email: ['Email không hợp lệ'] },
      }),
      { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
    )
    const err = await toApiError(res)
    expect(err).toBeInstanceOf(ApiError)
    expect(err).toMatchObject({
      status: 400,
      code: 'validation',
      detail: 'Dữ liệu không hợp lệ',
      traceId: '00-abc',
      errors: { Email: ['Email không hợp lệ'] },
    })
  })

  it('body không phải JSON vẫn ra ApiError với status', async () => {
    const err = await toApiError(new Response('<html>Bad gateway</html>', { status: 502 }))
    expect(err.status).toBe(502)
    expect(err.code).toBeUndefined()
    expect(getErrorMessage(err)).toBe('Máy chủ đang gặp sự cố. Bạn thử lại sau ít phút.')
  })
})

describe('getErrorMessage', () => {
  it('ánh xạ mã lỗi backend sang câu tiếng Việt', () => {
    expect(getErrorMessage(new ApiError({ status: 409, code: 'booking.slot_taken' }))).toBe(
      'Khung giờ này vừa có người đặt. Bạn chọn khung khác nhé.',
    )
    expect(getErrorMessage(new ApiError({ status: 401, code: 'auth.invalid_credentials' }))).toBe(
      'Email hoặc mật khẩu không đúng.',
    )
  })

  it('mã chưa có trong bảng ⇒ dùng detail của server', () => {
    expect(
      getErrorMessage(new ApiError({ status: 409, code: 'x.unknown', detail: 'Chi tiết từ API' })),
    ).toBe('Chi tiết từ API')
  })

  it('429, lỗi mạng và lỗi lạ có câu riêng', () => {
    expect(getErrorMessage(new ApiError({ status: 429 }))).toMatch(/thao tác quá nhanh/i)
    expect(getErrorMessage(new ApiError({ status: 0 }))).toMatch(/không kết nối được máy chủ/i)
    expect(getErrorMessage(new Error('boom'))).toMatch(/đã có lỗi xảy ra/i)
  })

  it('5xx không lộ detail thô', () => {
    const err = new ApiError({ status: 500, detail: 'System.NullReferenceException at ...' })
    expect(getErrorMessage(err)).not.toMatch(/Exception/)
  })
})

describe('toFieldName', () => {
  it('đổi khoá PascalCase của ASP.NET sang camelCase', () => {
    expect(toFieldName('Email')).toBe('email')
    expect(toFieldName('Slots[0].StartTime')).toBe('slots[0].startTime')
  })
})

describe('api client', () => {
  it('ném ApiError cho status ≥ 400', async () => {
    server.use(http.post(apiUrl('/api/auth/login'), () => problem(401, 'auth.invalid_credentials')))
    await expect(
      api.POST('/api/auth/login', { body: { email: 'a@b.vn', password: 'x' } }),
    ).rejects.toMatchObject({ status: 401, code: 'auth.invalid_credentials' })
  })

  it('lỗi mạng ⇒ ApiError status 0', async () => {
    server.use(http.get(apiUrl('/api/catalog/subjects'), () => HttpResponse.error()))
    const err = await api.GET('/api/catalog/subjects').catch((e: unknown) => e)
    expect(err).toBeInstanceOf(ApiError)
    expect((err as ApiError).isNetworkError).toBe(true)
  })

  it('gắn Authorization từ chỗ cắm token, không gắn cho endpoint đăng nhập', async () => {
    const seen: Record<string, string | null> = {}
    server.use(
      http.get(apiUrl('/api/users/me'), ({ request }) => {
        seen.me = request.headers.get('Authorization')
        return HttpResponse.json({})
      }),
      http.post(apiUrl('/api/auth/login'), ({ request }) => {
        seen.login = request.headers.get('Authorization')
        return HttpResponse.json({})
      }),
    )
    configureAuth({
      getAccessToken: async () => 'tok-1',
      refreshAfterUnauthorized: vi.fn(async () => null),
    })
    await api.GET('/api/users/me')
    await api.POST('/api/auth/login', { body: { email: 'a@b.vn', password: 'x' } })
    expect(seen.me).toBe('Bearer tok-1')
    expect(seen.login).toBeNull()
  })

  it('401 ⇒ gọi refresh một lần rồi gửi lại request (kể cả body)', async () => {
    const bodies: unknown[] = []
    server.use(
      http.post(apiUrl('/api/conversations'), async ({ request }) => {
        bodies.push(await request.json())
        return request.headers.get('Authorization') === 'Bearer fresh'
          ? HttpResponse.json({ id: 'c1' })
          : problem(401)
      }),
    )
    const refresh = vi.fn(async () => 'fresh')
    configureAuth({ getAccessToken: async () => 'stale', refreshAfterUnauthorized: refresh })

    const { data } = await api.POST('/api/conversations', {
      body: { tutorId: 't1', studentId: null } as never,
    })
    expect(data).toEqual({ id: 'c1' })
    expect(refresh).toHaveBeenCalledTimes(1)
    expect(refresh).toHaveBeenCalledWith('stale')
    expect(bodies).toHaveLength(2)
    expect(bodies[1]).toEqual(bodies[0])
  })
})
