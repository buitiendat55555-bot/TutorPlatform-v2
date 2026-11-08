import { authStore } from './authStore'

/**
 * Một chỗ duy nhất phát hiện "phiên của người này đã kết thúc" (S-M1): rời trạng thái đã đăng nhập
 * (đăng xuất ở tab này, tab khác báo `logout`, refresh bị từ chối) hoặc đổi sang **người dùng khác**
 * (tab khác đăng nhập tài khoản khác) ⇒ gọi `onReset` để xoá cache dữ liệu + ngắt hub của người
 * trước. Đổi vai trò/cập nhật tên của cùng người dùng không tính. Trả hàm huỷ theo dõi.
 */
export function watchSessionChanges(onReset: () => void): () => void {
  let prev = authStore.getState()
  return authStore.subscribe(() => {
    const next = authStore.getState()
    const lost = prev.status === 'authenticated' && next.status !== 'authenticated'
    const switched =
      prev.status === 'authenticated' &&
      next.status === 'authenticated' &&
      prev.user?.id !== next.user?.id
    prev = next
    if (lost || switched) onReset()
  })
}
