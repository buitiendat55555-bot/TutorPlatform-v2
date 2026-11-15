import {
  ArrowsLeftRightIcon,
  CaretDownIcon,
  SignOutIcon,
  SquaresFourIcon,
  UserCircleIcon,
} from '@phosphor-icons/react'
import { useNavigate } from 'react-router'

import { ACCOUNT_PATH, HOME_BY_ROLE, isRole, type Role } from '@/app/navigation'
import { Avatar } from '@/components/Avatar'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { useAccountActions } from '../useAccountActions'
import { useMe } from '../useMeSync'

const t = strings.auth.account
const roleLabels = strings.shell.app.roles

/**
 * Menu tài khoản (thiết kế §2.1): avatar + tên ▾ → Bảng của tôi, Đổi vai trò, Đăng xuất.
 * `compact`: chỉ avatar (thanh trên mobile).
 */
export function AccountMenu({ compact = false }: { compact?: boolean }) {
  const { user, activeRole, roles, changeRole, logout } = useAccountActions()
  const navigate = useNavigate()
  const avatarUrl = useMe().data?.avatarUrl
  if (!user) return null

  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        // Tên hiển thị phải nằm trong tên truy cập (WCAG 2.5.3 Label in Name).
        aria-label={compact ? t.menu : `${t.menu}: ${user.fullName}`}
        className={cn(
          'inline-flex min-h-11 items-center gap-2 rounded-control px-1.5 text-sm font-medium text-foreground hover:bg-accent focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-10',
          !compact && 'md:pr-2',
        )}
      >
        <Avatar id={user.id} src={avatarUrl} size="sm" className="size-8 rounded-control" />
        {!compact && (
          <>
            <span className="hidden max-w-[12rem] truncate md:inline">{user.fullName}</span>
            <CaretDownIcon
              size={16}
              aria-hidden="true"
              className="hidden text-muted-foreground md:inline"
            />
          </>
        )}
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="w-64">
        <DropdownMenuLabel className="flex flex-col gap-0.5">
          <span className="truncate text-sm font-semibold">{user.fullName}</span>
          <span className="truncate text-xs font-normal text-muted-foreground">{user.email}</span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        {activeRole && (
          <DropdownMenuItem onSelect={() => navigate(HOME_BY_ROLE[activeRole])}>
            <SquaresFourIcon aria-hidden="true" />
            {t.dashboard}
          </DropdownMenuItem>
        )}
        <DropdownMenuItem onSelect={() => navigate(ACCOUNT_PATH)}>
          <UserCircleIcon aria-hidden="true" />
          {t.settings}
        </DropdownMenuItem>
        {roles.length > 1 && (
          <>
            <DropdownMenuSeparator />
            <DropdownMenuLabel className="flex items-center gap-2 text-xs font-medium text-muted-foreground">
              <ArrowsLeftRightIcon size={16} aria-hidden="true" />
              {t.switchRole}
            </DropdownMenuLabel>
            <DropdownMenuRadioGroup
              value={activeRole ?? undefined}
              onValueChange={(v) => isRole(v) && changeRole(v)}
            >
              {roles.map((r) => (
                <DropdownMenuRadioItem key={r} value={r}>
                  {roleLabels[r]}
                </DropdownMenuRadioItem>
              ))}
            </DropdownMenuRadioGroup>
          </>
        )}
        <DropdownMenuSeparator />
        <DropdownMenuItem onSelect={() => void logout()}>
          <SignOutIcon aria-hidden="true" />
          {t.logout}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}

/** Chân sidebar: tên + vai trò đang dùng; người nhiều vai trò có nút đổi nhanh. */
export function SidebarAccount() {
  const { user, activeRole, roles, changeRole } = useAccountActions()
  const avatarUrl = useMe().data?.avatarUrl
  if (!user || !activeRole) return null
  const others = roles.filter((r) => r !== activeRole)
  return (
    <div className="flex items-center gap-3">
      <Avatar id={user.id} src={avatarUrl} size="sm" />
      <div className="min-w-0 flex-1">
        <p className="truncate text-sm font-semibold text-foreground">{user.fullName}</p>
        <p className="truncate text-xs text-muted-foreground">
          {format(t.currentRole, { role: roleLabels[activeRole] })}
        </p>
      </div>
      {others.length === 1 && others[0] && (
        <button
          type="button"
          onClick={() => changeRole(others[0] as Role)}
          title={t.switchRole}
          aria-label={`${t.switchRole}: ${roleLabels[others[0]]}`}
          className="inline-flex size-10 items-center justify-center rounded-control text-muted-foreground hover:bg-accent hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
        >
          <ArrowsLeftRightIcon size={20} aria-hidden="true" />
        </button>
      )}
    </div>
  )
}
