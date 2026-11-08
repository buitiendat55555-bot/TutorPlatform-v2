import { ChatCircleIcon } from '@phosphor-icons/react'
import { useLocation, useNavigate } from 'react-router'

import { Button } from '@/components/ui/button'
import { loginPath, useAuthState } from '@/features/auth'
import { cn } from '@/lib/cn'

import { useStartConversation } from '../queries'

interface StartChatButtonProps {
  /** Học viên nhắn gia sư: id hồ sơ gia sư. */
  tutorId?: string
  /** Gia sư nhắn học viên: id tài khoản học viên (đã có lịch đã thanh toán). */
  studentId?: string
  label: string
  variant?: 'primary' | 'secondary' | 'ghost'
  className?: string
}

/**
 * Mở (hoặc lấy lại) hội thoại 1-1 rồi chuyển tới `/tin-nhan/:id`. Chưa đăng nhập ⇒ trang đăng nhập
 * với `next` là trang hiện tại. Lỗi (gia sư bị khoá, chưa có lịch đã trả…) ⇒ toast chung.
 */
export function StartChatButton({
  tutorId,
  studentId,
  label,
  variant = 'secondary',
  className,
}: StartChatButtonProps) {
  const { status } = useAuthState()
  const navigate = useNavigate()
  const location = useLocation()
  const start = useStartConversation()

  function onClick() {
    if (status !== 'authenticated') {
      void navigate(loginPath(location.pathname + location.search))
      return
    }
    start.mutate({ tutorId, studentId }, { onSuccess: (c) => void navigate(`/tin-nhan/${c.id}`) })
  }

  return (
    <Button
      variant={variant}
      className={cn(className)}
      disabled={start.isPending}
      onClick={onClick}
    >
      <ChatCircleIcon aria-hidden="true" />
      {label}
    </Button>
  )
}
