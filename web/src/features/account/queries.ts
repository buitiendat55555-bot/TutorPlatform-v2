import { useMutation, useQueryClient } from '@tanstack/react-query'

import { api } from '@/api/client'
import { meQueryOptions } from '@/features/auth'
import { formatBytes } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

const t = strings.auth.avatar

/** Giới hạn khớp backend (`AvatarSignature.MaxBytes`, PNG/JPEG/WebP) — kiểm sớm ở client cho nhanh. */
export const AVATAR_MAX_BYTES = 2 * 1024 * 1024
export const AVATAR_TYPES = ['image/png', 'image/jpeg', 'image/webp'] as const
export const AVATAR_ACCEPT = '.png,.jpg,.jpeg,.webp,image/png,image/jpeg,image/webp'

/**
 * Kiểm tệp trước khi gửi: loại theo MIME của trình duyệt (backend vẫn kiểm magic bytes) và cỡ ≤ 2 MB.
 * Trả thông điệp lỗi tiếng Việt, hoặc `null` khi hợp lệ.
 */
export function validateAvatarFile(file: File): string | null {
  if (!(AVATAR_TYPES as readonly string[]).includes(file.type)) return t.invalidType
  if (file.size > AVATAR_MAX_BYTES) return format(t.tooLarge, { size: formatBytes(file.size) })
  return null
}

/** Đổi ảnh ⇒ cập nhật `['me']`, bỏ blob cũ và làm mới dữ liệu gia sư (thẻ/hồ sơ dùng `?v=` mới). */
function useAvatarChanged() {
  const queryClient = useQueryClient()
  return (avatarUrl: string | null) => {
    queryClient.setQueryData(meQueryOptions.queryKey, (me) => (me ? { ...me, avatarUrl } : me))
    void queryClient.invalidateQueries({ queryKey: meQueryOptions.queryKey })
    void queryClient.invalidateQueries({ queryKey: ['tutors'] })
    void queryClient.invalidateQueries({ queryKey: ['tutor-me'] })
  }
}

export function useUploadAvatar() {
  const changed = useAvatarChanged()
  return useMutation({
    mutationFn: async (file: File) => {
      const form = new FormData()
      form.append('file', file)
      // openapi-fetch gửi nguyên FormData (trình duyệt tự đặt boundary multipart).
      return (
        await api.PUT('/api/users/me/avatar', {
          body: form as unknown as { file?: string },
        })
      ).data!
    },
    meta: { silent: true },
    onSuccess: (dto) => changed(dto.avatarUrl),
  })
}

export function useDeleteAvatar() {
  const changed = useAvatarChanged()
  return useMutation({
    mutationFn: async () => {
      await api.DELETE('/api/users/me/avatar')
    },
    meta: { silent: true },
    onSuccess: () => changed(null),
  })
}
