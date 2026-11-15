import { useState } from 'react'

import { cn } from '@/lib/cn'

import { useAvatarImage } from './avatarSource'

/**
 * Ảnh đại diện: có `src` (`avatarUrl` thật từ API) ⇒ ảnh; chưa có ảnh hoặc tải lỗi ⇒ vẽ chân
 * dung nét đơn sắc `primary`.
 * Kiểu tóc (4), nền (`primary-soft` / `muted`), kính và cổ áo chọn theo hash của id — mỗi người
 * một dáng khác nhau để danh sách không lặp một hình; không dùng chữ viết tắt.
 */
const HAIR = [
  // tóc ngắn
  'M30 40c0-12 9-20 20-20s20 8 20 20c-4-6-12-9-20-9s-16 3-20 9z',
  // tóc dài
  'M28 44c0-15 10-24 22-24s22 9 22 24v20c-3-4-5-10-5-18-5-3-11-6-17-10-4 6-10 9-17 10 0 8-2 14-5 18z',
  // búi tóc
  'M31 40c0-11 8-19 19-19s19 8 19 19c-5-5-11-8-19-8s-14 3-19 8zM44 17a6 6 0 1 1 12 0 6 6 0 0 1-12 0z',
  // tóc mái lệch
  'M30 42c0-13 9-22 20-22 9 0 17 5 19 14-8-1-17-4-24-9-3 7-9 13-15 17z',
] as const

const COLLAR = [
  // áo cổ tròn
  'M40 76c3 4 7 6 10 6s7-2 10-6',
  // áo sơ mi cổ bẻ
  'M38 74l12 12 12-12',
  // áo len cổ chữ V
  'M36 76l14 14 14-14',
] as const

function hash(input: string): number {
  let h = 0
  for (let i = 0; i < input.length; i++) h = (h * 31 + input.charCodeAt(i)) | 0
  return Math.abs(h)
}

const sizes = {
  sm: 'size-10',
  md: 'size-[72px]',
  lg: 'size-24',
  xl: 'size-40',
} as const

interface AvatarProps {
  /** Id ổn định (người dùng/gia sư) để kiểu minh hoạ không đổi giữa các lần render. */
  id: string
  /** `avatarUrl` từ API; `null`/lỗi tải ⇒ rơi về chân dung vẽ tay. */
  src?: string | null
  /** Tên để đọc màn hình; bỏ trống nếu tên đã hiển thị ngay cạnh (ảnh khi đó là trang trí). */
  name?: string
  size?: keyof typeof sizes
  className?: string
}

export function Avatar({ id, src, name, size = 'md', className }: AvatarProps) {
  const image = useAvatarImage(src)
  const [failed, setFailed] = useState<string | null>(null)
  if (image && failed !== image) {
    return (
      <span
        className={cn(
          'inline-flex shrink-0 overflow-hidden rounded-avatar bg-muted ring-1 ring-border ring-inset',
          sizes[size],
          className,
        )}
      >
        <img
          src={image}
          alt={name ?? ''}
          loading="lazy"
          decoding="async"
          onError={() => setFailed(image)}
          className="size-full object-cover"
        />
      </span>
    )
  }
  return <DrawnAvatar id={id} name={name} size={size} className={className} />
}

function DrawnAvatar({ id, name, size = 'md', className }: Omit<AvatarProps, 'src'>) {
  const h = hash(id)
  const hair = HAIR[h % HAIR.length]
  const collar = COLLAR[Math.floor(h / 4) % COLLAR.length]
  const glasses = Math.floor(h / 16) % 3 === 0
  const soft = Math.floor(h / 64) % 2 === 0
  return (
    <span
      role={name ? 'img' : undefined}
      aria-label={name}
      aria-hidden={name ? undefined : true}
      className={cn(
        'inline-flex shrink-0 overflow-hidden rounded-avatar text-primary ring-1 ring-border ring-inset',
        soft ? 'bg-primary-soft' : 'bg-muted',
        sizes[size],
        className,
      )}
    >
      <svg
        viewBox="0 0 100 100"
        className="size-full"
        fill="none"
        stroke="currentColor"
        strokeWidth="2.5"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <path d="M18 100c2-18 15-28 32-28s30 10 32 28" />
        <path d={collar} opacity=".7" />
        <path d="M42 64v8c0 4 4 7 8 7s8-3 8-7v-8" />
        <ellipse cx="50" cy="44" rx="17" ry="20" />
        <path d={hair} fill="currentColor" fillOpacity=".18" />
        {glasses && (
          <path d="M34 44a7 6 0 1 0 14 0 7 6 0 1 0-14 0zM52 44a7 6 0 1 0 14 0 7 6 0 1 0-14 0zM48 44h4" />
        )}
        <path d="M44 50c2 2 10 2 12 0" opacity=".7" />
      </svg>
    </span>
  )
}
