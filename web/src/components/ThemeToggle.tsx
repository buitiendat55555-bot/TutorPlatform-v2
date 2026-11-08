import { DesktopIcon, MoonIcon, SunIcon, type Icon } from '@phosphor-icons/react'

import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'
import { THEME_MODES, useThemeMode, type ThemeMode } from '@/lib/theme'

const t = strings.common.theme
const icons: Record<ThemeMode, Icon> = { system: DesktopIcon, light: SunIcon, dark: MoonIcon }

/**
 * Chuyển giao diện 3 trạng thái (W17).
 * - `compact`: một nút xoay vòng Hệ thống → Sáng → Tối (header).
 * - `segmented`: nhóm 3 nút radio (sidebar, menu mobile, trang /_design).
 */
export function ThemeToggle({
  variant = 'compact',
  className,
}: {
  variant?: 'compact' | 'segmented'
  className?: string
}) {
  const [mode, setMode] = useThemeMode()

  if (variant === 'compact') {
    const next = THEME_MODES[(THEME_MODES.indexOf(mode) + 1) % THEME_MODES.length] as ThemeMode
    const CurrentIcon = icons[mode]
    return (
      <button
        type="button"
        onClick={() => setMode(next)}
        aria-label={format(t.current, { mode: t[mode], next: t[next] })}
        title={t.label}
        className={cn(
          'inline-flex size-11 items-center justify-center rounded-control text-muted-foreground transition-colors hover:bg-accent hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:size-10',
          className,
        )}
      >
        <CurrentIcon size={20} aria-hidden="true" />
      </button>
    )
  }

  return (
    <div
      role="radiogroup"
      aria-label={t.label}
      className={cn('inline-flex rounded-control border border-border bg-surface p-0.5', className)}
    >
      {THEME_MODES.map((m) => {
        const ModeIcon = icons[m]
        const checked = m === mode
        return (
          <button
            key={m}
            type="button"
            role="radio"
            aria-checked={checked}
            aria-label={t[m]}
            title={t[m]}
            onClick={() => setMode(m)}
            className={cn(
              'inline-flex h-10 w-11 items-center justify-center rounded-control transition-colors focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:h-8 md:w-9',
              checked
                ? 'bg-primary-soft text-primary'
                : 'text-muted-foreground hover:text-foreground',
            )}
          >
            <ModeIcon size={18} aria-hidden="true" />
          </button>
        )
      })}
    </div>
  )
}
