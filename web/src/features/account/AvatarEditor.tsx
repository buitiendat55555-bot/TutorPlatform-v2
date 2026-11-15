import { CircleNotchIcon, TrashIcon, UploadSimpleIcon } from '@phosphor-icons/react'
import { useId, useRef, useState, type ChangeEvent } from 'react'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { Avatar } from '@/components/Avatar'
import { InlineAlert } from '@/components/InlineAlert'
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button, buttonVariants } from '@/components/ui/button'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { AVATAR_ACCEPT, useDeleteAvatar, useUploadAvatar, validateAvatarFile } from './queries'

const t = strings.auth.avatar

/** Lỗi API ⇒ tiếng Việt; 413 (proxy/Kestrel chặn trước handler) cũng báo quá 2 MB. */
function avatarError(error: unknown): string {
  if (isApiError(error) && error.status === 413)
    return strings.errors.codes['avatar.file_too_large'] as string
  return getErrorMessage(error)
}

/**
 * Đổi/gỡ ảnh đại diện của chính mình (`PUT`/`DELETE /api/users/me/avatar`). Ảnh hiện tại lấy từ
 * `avatarUrl` của `GET /api/users/me`; chưa có ⇒ chân dung vẽ tay.
 */
export function AvatarEditor({
  userId,
  avatarUrl,
  name,
  hint,
  className,
}: {
  userId: string
  avatarUrl: string | null | undefined
  name: string
  /** Dòng giải thích thêm theo ngữ cảnh (vd. gia sư: học viên thấy ảnh ở đâu). */
  hint?: string
  className?: string
}) {
  const inputRef = useRef<HTMLInputElement>(null)
  const hintId = useId()
  const upload = useUploadAvatar()
  const remove = useDeleteAvatar()
  const [error, setError] = useState<string | null>(null)
  const [confirmOpen, setConfirmOpen] = useState(false)
  const busy = upload.isPending || remove.isPending

  const onPick = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0]
    // Cho phép chọn lại đúng tệp đó sau khi sửa.
    e.target.value = ''
    if (!file) return
    const invalid = validateAvatarFile(file)
    if (invalid) {
      setError(invalid)
      return
    }
    setError(null)
    upload.mutate(file, {
      onSuccess: () => toast.success(t.uploaded),
      onError: (err) => setError(avatarError(err)),
    })
  }

  const onRemove = () => {
    setError(null)
    remove.mutate(undefined, {
      onSuccess: () => {
        setConfirmOpen(false)
        toast.success(t.removed)
      },
      onError: (err) => {
        setConfirmOpen(false)
        setError(avatarError(err))
      },
    })
  }

  return (
    <section
      aria-labelledby={`${hintId}-title`}
      className={cn(
        'flex flex-col gap-4 rounded-card border border-border bg-surface p-5',
        className,
      )}
    >
      <h2 id={`${hintId}-title`} className="text-lg font-semibold text-foreground">
        {t.title}
      </h2>
      <div className="flex flex-col gap-5 sm:flex-row sm:items-center">
        <div className="relative w-fit">
          <Avatar id={userId} src={avatarUrl} name={`${t.current}: ${name}`} size="lg" />
          {busy && (
            <span
              role="status"
              className="absolute inset-0 flex items-center justify-center rounded-avatar bg-surface/80"
            >
              <CircleNotchIcon
                size={24}
                aria-hidden="true"
                className="text-primary motion-safe:animate-spin"
              />
              <span className="sr-only">{upload.isPending ? t.uploading : t.removing}</span>
            </span>
          )}
        </div>
        <div className="flex min-w-0 flex-col gap-3">
          <p id={hintId} className="max-w-[60ch] text-sm text-muted-foreground">
            {avatarUrl ? t.hint : `${t.none} ${t.hint}`}
            {hint && <span className="mt-1 block">{hint}</span>}
          </p>
          <div className="flex flex-wrap gap-2">
            <input
              ref={inputRef}
              type="file"
              accept={AVATAR_ACCEPT}
              onChange={onPick}
              className="sr-only"
              tabIndex={-1}
              aria-hidden="true"
            />
            <Button
              type="button"
              variant="secondary"
              onClick={() => inputRef.current?.click()}
              disabled={busy}
              aria-describedby={hintId}
            >
              <UploadSimpleIcon aria-hidden="true" />
              {avatarUrl ? t.change : t.choose}
            </Button>
            {avatarUrl && (
              <Button
                type="button"
                variant="ghost"
                onClick={() => setConfirmOpen(true)}
                disabled={busy}
              >
                <TrashIcon aria-hidden="true" />
                {t.remove}
              </Button>
            )}
          </div>
        </div>
      </div>
      {error && <InlineAlert>{error}</InlineAlert>}

      <AlertDialog open={confirmOpen} onOpenChange={setConfirmOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t.confirmRemoveTitle}</AlertDialogTitle>
            <AlertDialogDescription>{t.confirmRemoveBody}</AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>{t.cancel}</AlertDialogCancel>
            <AlertDialogAction
              className={buttonVariants({ variant: 'danger' })}
              disabled={remove.isPending}
              onClick={(e) => {
                e.preventDefault()
                onRemove()
              }}
            >
              {t.remove}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  )
}
