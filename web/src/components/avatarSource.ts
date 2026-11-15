import { useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'

import { API_BASE_URL, apiFetch } from '@/api/client'

/**
 * `avatarUrl` từ API là đường dẫn tương đối:
 * - `/api/tutors/{id}/avatar?v=…` công khai ⇒ dùng thẳng làm `src` (trình duyệt tự cache theo `v`).
 * - `/api/users/{id}/avatar?v=…` cần đăng nhập ⇒ không đặt token lên URL (W13): tải qua client
 *   có token thành blob rồi dùng object URL.
 * URL tuyệt đối chỉ nhận `https:`/`http:` (vd. CDN ảnh sau này); còn lại ⇒ không dùng.
 */
export type AvatarSource =
  { kind: 'public'; url: string } | { kind: 'private'; path: string } | { kind: 'none' }

const PRIVATE_PREFIX = '/api/users/'

export function classifyAvatarUrl(url: string | null | undefined): AvatarSource {
  const value = url?.trim()
  if (!value) return { kind: 'none' }
  if (value.startsWith('/')) {
    if (value.startsWith('//')) return { kind: 'none' }
    if (value.startsWith(PRIVATE_PREFIX)) return { kind: 'private', path: value }
    return { kind: 'public', url: `${API_BASE_URL}${value}` }
  }
  try {
    const parsed = new URL(value)
    return parsed.protocol === 'https:' || parsed.protocol === 'http:'
      ? { kind: 'public', url: parsed.href }
      : { kind: 'none' }
  } catch {
    return { kind: 'none' }
  }
}

/** Query key ảnh riêng tư (theo cả `?v=` nên đổi ảnh ⇒ khoá mới). */
export const avatarBlobKey = (path: string) => ['avatar-blob', path] as const

/** Đường dẫn ảnh dùng được cho `<img src>`; `null` khi không có, đang tải hoặc tải lỗi. */
export function useAvatarImage(url: string | null | undefined): string | null {
  const source = classifyAvatarUrl(url)
  const path = source.kind === 'private' ? source.path : null
  const queryClient = useQueryClient()
  useEffect(() => watchRevocation(queryClient), [queryClient])
  const objectUrl = useQuery({
    queryKey: avatarBlobKey(path ?? ''),
    // Object URL nằm trong cache: mọi Avatar cùng ảnh dùng chung, thu hồi khi query bị dọn.
    queryFn: async ({ signal }) => {
      const response = await apiFetch(new Request(`${API_BASE_URL}${path}`, { signal }))
      return URL.createObjectURL(await response.blob())
    },
    enabled: path !== null,
    staleTime: Infinity,
    gcTime: 30 * 60_000,
    retry: false,
  })

  if (source.kind === 'public') return source.url
  if (source.kind === 'private') return objectUrl.data ?? null
  return null
}

const watched = new WeakSet<QueryClient>()

/** Một lần mỗi QueryClient: query ảnh bị dọn/thay dữ liệu ⇒ thu hồi object URL cũ. */
function watchRevocation(queryClient: QueryClient) {
  if (watched.has(queryClient)) return
  watched.add(queryClient)
  queryClient.getQueryCache().subscribe((event) => {
    if (event.query.queryKey[0] !== 'avatar-blob') return
    if (event.type === 'removed') {
      const data: unknown = event.query.state.data
      if (typeof data === 'string') URL.revokeObjectURL(data)
    }
  })
}
