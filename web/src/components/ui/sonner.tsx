import {
  CheckCircleIcon,
  InfoIcon,
  SpinnerGapIcon,
  WarningIcon,
  XCircleIcon,
} from '@phosphor-icons/react'
import { useSyncExternalStore } from 'react'
import { Toaster as Sonner, type ToasterProps } from 'sonner'

import { strings } from '@/lib/i18n/vi'
import { useResolvedTheme } from '@/lib/theme'

const MOBILE_QUERY = '(max-width: 767px)'

function subscribeMobile(listener: () => void) {
  const mq = window.matchMedia(MOBILE_QUERY)
  mq.addEventListener('change', listener)
  return () => mq.removeEventListener('change', listener)
}

/**
 * Toast (thiết kế §3.4): góc dưới-phải trên desktop, trên cùng ở mobile; viền trái theo loại
 * (thành công `success`, lỗi `danger`). Sonner tự đặt `aria-live="polite"`.
 */
function Toaster(props: ToasterProps) {
  const theme = useResolvedTheme()
  const mobile = useSyncExternalStore(
    subscribeMobile,
    () => window.matchMedia(MOBILE_QUERY).matches,
    () => false,
  )

  return (
    <Sonner
      theme={theme}
      position={mobile ? 'top-center' : 'bottom-right'}
      offset={mobile ? { top: 64 } : undefined}
      containerAriaLabel={strings.common.states.toastRegion}
      icons={{
        success: <CheckCircleIcon size={20} className="text-success" />,
        info: <InfoIcon size={20} className="text-primary" />,
        warning: <WarningIcon size={20} className="text-warning" />,
        error: <XCircleIcon size={20} className="text-danger" />,
        loading: <SpinnerGapIcon size={20} className="animate-spin text-muted-foreground" />,
      }}
      toastOptions={{
        classNames: {
          toast:
            'group !rounded-card !border !border-border !border-l-4 !bg-surface !text-foreground !shadow-soft !font-sans',
          title: '!text-sm !font-semibold',
          description: '!text-sm !text-muted-foreground',
          success: '!border-l-success',
          error: '!border-l-danger',
          warning: '!border-l-warning',
          info: '!border-l-primary',
          actionButton: '!rounded-control !bg-primary !text-primary-foreground',
          cancelButton: '!rounded-control !bg-muted !text-foreground',
        },
      }}
      {...props}
    />
  )
}

export { Toaster }
