import { DotsThreeIcon, ListIcon } from '@phosphor-icons/react'
import { useState, type ReactNode } from 'react'
import { NavLink, Outlet } from 'react-router'

import { Brand } from '@/app/layouts/Brand'
import { PageTransition } from '@/app/layouts/PageTransition'
import { MAIN_ID, SkipLink } from '@/app/layouts/SkipLink'
import { HOME_BY_ROLE, NAV_BY_ROLE, type NavItem, type Role } from '@/app/navigation'
import { ThemeToggle } from '@/components/ThemeToggle'
import { Button } from '@/components/ui/button'
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetTitle,
  SheetTrigger,
} from '@/components/ui/sheet'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

const s = strings.shell.app

export interface AppShellProps {
  role: Role
  /** Chân sidebar: tên người dùng + đổi vai trò (Task 2). */
  sidebarFooter?: ReactNode
  /** Bên phải thanh trên: chuông thông báo, menu tài khoản (Task 2, 9). */
  topbarActions?: ReactNode
  /** Trang tự quản lề và chiều cao (tin nhắn): bỏ padding và giới hạn rộng của vùng nội dung. */
  flush?: boolean
  /** Ẩn thanh dưới trên mobile (màn hội thoại có ô nhập dính đáy). */
  hideBottomNav?: boolean
  /** Nội dung thay cho `<Outlet/>` (test, trang lỗi). */
  children?: ReactNode
}

function SideNav({ role, onNavigate }: { role: Role; onNavigate?: () => void }) {
  return (
    <nav aria-label={s.sidebarLabel} className="flex flex-col gap-1">
      <p className="px-3 pb-2 text-xs font-semibold tracking-wide text-muted-foreground uppercase">
        {s.roles[role]}
      </p>
      <ul className="flex flex-col gap-0.5">
        {NAV_BY_ROLE[role].map((item) => (
          <li key={item.to}>
            <NavLink
              to={item.to}
              end={item.end}
              onClick={onNavigate}
              className={({ isActive }) =>
                cn(
                  'flex min-h-11 items-center gap-3 border-l-2 px-3 text-sm font-medium transition-colors focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-10',
                  isActive
                    ? 'border-primary bg-primary-soft text-primary'
                    : 'border-transparent text-foreground hover:bg-accent',
                )
              }
            >
              <item.icon size={20} aria-hidden="true" />
              {item.label}
            </NavLink>
          </li>
        ))}
      </ul>
    </nav>
  )
}

function BottomNav({ items, onMore }: { items: NavItem[]; onMore: () => void }) {
  return (
    <nav
      aria-label={s.bottomNavLabel}
      className="fixed inset-x-0 bottom-0 z-40 border-t border-border bg-surface pb-[env(safe-area-inset-bottom)] md:hidden"
    >
      <ul className="grid h-16 grid-cols-5">
        {items.map((item) => (
          <li key={item.to}>
            <NavLink
              to={item.to}
              end={item.end}
              className={({ isActive }) =>
                cn(
                  'flex h-full flex-col items-center justify-center gap-1 text-xs font-medium focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none focus-visible:ring-inset',
                  isActive ? 'text-primary' : 'text-muted-foreground',
                )
              }
            >
              <item.icon size={22} aria-hidden="true" />
              <span className="max-w-full truncate px-1">{item.shortLabel ?? item.label}</span>
            </NavLink>
          </li>
        ))}
        <li>
          <button
            type="button"
            onClick={onMore}
            className="flex h-full w-full flex-col items-center justify-center gap-1 text-xs font-medium text-muted-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none focus-visible:ring-inset"
          >
            <DotsThreeIcon size={22} aria-hidden="true" />
            {strings.common.actions.more}
          </button>
        </li>
      </ul>
    </nav>
  )
}

/**
 * Khung ứng dụng sau đăng nhập (thiết kế §2.2): sidebar 248px từ `md`, thanh trên 56px;
 * dưới 768px menu nằm trong Sheet (☰) và có thanh dưới 4 mục + "Thêm" (trừ Admin).
 */
export function AppShell({
  role,
  sidebarFooter,
  topbarActions,
  flush = false,
  hideBottomNav = false,
  children,
}: AppShellProps) {
  const [menuOpen, setMenuOpen] = useState(false)
  const close = () => setMenuOpen(false)
  const bottomItems =
    role === 'Admin' || hideBottomNav ? [] : NAV_BY_ROLE[role].filter((i) => i.bottom).slice(0, 4)

  return (
    <div className="min-h-dvh md:grid md:grid-cols-[248px_minmax(0,1fr)]">
      <SkipLink />

      <aside className="sticky top-0 hidden h-dvh flex-col border-r border-border bg-surface md:flex">
        <div className="flex h-14 items-center px-5">
          <Brand to={HOME_BY_ROLE[role]} />
        </div>
        <div className="flex-1 overflow-y-auto px-2 py-4">
          <SideNav role={role} />
        </div>
        <div className="flex flex-col gap-3 border-t border-border p-4">
          <ThemeToggle variant="segmented" className="self-start" />
          {sidebarFooter}
        </div>
      </aside>

      <div className="flex min-w-0 flex-col">
        <header className="sticky top-0 z-30 flex h-14 items-center gap-2 border-b border-border bg-background px-2 sm:px-4 md:px-6">
          <Sheet open={menuOpen} onOpenChange={setMenuOpen}>
            <SheetTrigger asChild>
              <Button
                variant="ghost"
                size="icon"
                className="md:hidden"
                aria-label={strings.common.actions.openMenu}
              >
                <ListIcon size={24} aria-hidden="true" />
              </Button>
            </SheetTrigger>
            <SheetContent side="left" className="w-[min(18rem,85vw)] gap-0 bg-surface p-0">
              <div className="flex h-14 items-center border-b border-border px-5">
                <SheetTitle className="text-lg">{strings.app.name}</SheetTitle>
                <SheetDescription className="sr-only">{s.sidebarLabel}</SheetDescription>
              </div>
              <div className="flex-1 overflow-y-auto px-2 py-4">
                <SideNav role={role} onNavigate={close} />
              </div>
              <div className="flex flex-col gap-3 border-t border-border p-4">
                <ThemeToggle variant="segmented" className="self-start" />
                {sidebarFooter}
              </div>
            </SheetContent>
          </Sheet>
          <Brand to={HOME_BY_ROLE[role]} className="md:hidden" />
          <div className="ml-auto flex items-center gap-1">{topbarActions}</div>
        </header>

        <main
          id={MAIN_ID}
          tabIndex={-1}
          className={cn(
            'w-full flex-1 outline-none',
            flush
              ? 'min-h-0'
              : cn(
                  'px-4 py-6 sm:px-6 md:py-8 lg:px-8',
                  role === 'Admin' ? 'max-w-7xl' : 'max-w-5xl',
                  bottomItems.length > 0 && 'pb-24 md:pb-8',
                ),
          )}
        >
          {/* Màn "dính đáy" (flush: hội thoại) giữ nguyên bố cục chiều cao, không bọc hiệu ứng. */}
          {flush ? (
            (children ?? <Outlet />)
          ) : (
            <PageTransition>{children ?? <Outlet />}</PageTransition>
          )}
        </main>
      </div>

      {bottomItems.length > 0 && <BottomNav items={bottomItems} onMore={() => setMenuOpen(true)} />}
    </div>
  )
}
