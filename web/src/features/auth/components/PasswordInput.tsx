import { EyeIcon, EyeSlashIcon } from '@phosphor-icons/react'
import { useState, type ComponentProps } from 'react'

import { Input } from '@/components/ui/input'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

/** Ô mật khẩu có nút hiện/ẩn (nhãn đọc màn hình đổi theo trạng thái). */
export function PasswordInput({ className, ...props }: Omit<ComponentProps<'input'>, 'type'>) {
  const [visible, setVisible] = useState(false)
  const f = strings.auth.fields
  return (
    <div className="relative">
      <Input {...props} type={visible ? 'text' : 'password'} className={cn('pr-12', className)} />
      <button
        type="button"
        onClick={() => setVisible((v) => !v)}
        aria-label={visible ? f.hidePassword : f.showPassword}
        aria-pressed={visible}
        className="absolute inset-y-0 right-0 inline-flex w-11 items-center justify-center rounded-r-control text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
      >
        {visible ? (
          <EyeSlashIcon size={20} aria-hidden="true" />
        ) : (
          <EyeIcon size={20} aria-hidden="true" />
        )}
      </button>
    </div>
  )
}
