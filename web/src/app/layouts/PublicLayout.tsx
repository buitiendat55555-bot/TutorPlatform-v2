import { ListIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, NavLink, Outlet } from 'react-router'

import { Brand } from '@/app/layouts/Brand'
import { PageTransition } from '@/app/layouts/PageTransition'
import { MAIN_ID, SkipLink } from '@/app/layouts/SkipLink'
import { HOME_BY_ROLE } from '@/app/navigation'
import { ThemeToggle } from '@/components/ThemeToggle'
import { Button } from '@/components/ui/button'
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetTitle,
  SheetTrigger,
} from '@/components/ui/sheet'
import { AccountMenu, useAccountActions } from '@/features/auth'
import { NotificationCenter } from '@/features/notifications'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

const h = strings.shell.header
const f = strings.shell.footer

const NAV = [
  { to: '/tim-gia-su', label: h.findTutor },
  { to: '/blog', label: h.blog },
  { to: '/dang-ky?vai-tro=gia-su', label: h.becomeTutor },
]

const navLinkClass = ({ isActive }: { isActive: boolean }) =>
  cn(
    'inline-flex min-h-11 items-center rounded-control px-3 text-sm font-medium transition-colors hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
    isActive ? 'text-primary' : 'text-muted-foreground',
  )

function PublicHeader() {
  const [open, setOpen] = useState(false)
  const close = () => setOpen(false)
  const { isAuthenticated, activeRole, logout } = useAccountActions()
  const a = strings.auth.account

  return (
    <header className="border-b border-border bg-background">
      <div className="mx-auto flex h-16 max-w-6xl items-center gap-6 px-4 sm:px-6 lg:px-8">
        <Brand />
        <nav aria-label={h.mainNav} className="hidden md:block">
          <ul className="flex items-center gap-1">
            {NAV.map((item) => (
              <li key={item.to}>
                <NavLink to={item.to} className={navLinkClass}>
                  {item.label}
                </NavLink>
              </li>
            ))}
          </ul>
        </nav>

        <div className="ml-auto flex items-center gap-2">
          <ThemeToggle />
          {isAuthenticated ? (
            <>
              <NotificationCenter />
              <AccountMenu />
            </>
          ) : (
            <div className="hidden items-center gap-2 md:flex">
              <Button asChild variant="secondary">
                <Link to="/dang-nhap">{h.login}</Link>
              </Button>
              <Button asChild>
                <Link to="/dang-ky">{h.register}</Link>
              </Button>
            </div>
          )}

          <Sheet open={open} onOpenChange={setOpen}>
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
            <SheetContent side="right" className="w-[min(20rem,85vw)] gap-0 p-0">
              <div className="flex h-16 items-center border-b border-border px-4">
                <SheetTitle className="text-lg">{h.menuTitle}</SheetTitle>
                <SheetDescription className="sr-only">{h.mainNav}</SheetDescription>
              </div>
              <nav aria-label={h.mainNav} className="p-2">
                <ul className="flex flex-col">
                  {NAV.map((item) => (
                    <li key={item.to}>
                      <NavLink
                        to={item.to}
                        onClick={close}
                        className={({ isActive }) =>
                          cn(
                            'flex min-h-12 items-center rounded-control px-3 text-base font-medium hover:bg-accent focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
                            isActive ? 'text-primary' : 'text-foreground',
                          )
                        }
                      >
                        {item.label}
                      </NavLink>
                    </li>
                  ))}
                </ul>
              </nav>
              <div className="mt-auto flex flex-col gap-2 border-t border-border p-4">
                {isAuthenticated && activeRole ? (
                  <>
                    <Button asChild onClick={close}>
                      <Link to={HOME_BY_ROLE[activeRole]}>{a.dashboard}</Link>
                    </Button>
                    <Button
                      variant="secondary"
                      onClick={() => {
                        close()
                        void logout()
                      }}
                    >
                      {a.logout}
                    </Button>
                  </>
                ) : (
                  <>
                    <Button asChild variant="secondary" onClick={close}>
                      <Link to="/dang-nhap">{h.login}</Link>
                    </Button>
                    <Button asChild onClick={close}>
                      <Link to="/dang-ky">{h.register}</Link>
                    </Button>
                  </>
                )}
              </div>
            </SheetContent>
          </Sheet>
        </div>
      </div>
    </header>
  )
}

function PublicFooter() {
  const columns = [
    {
      title: f.explore,
      links: [
        { to: '/tim-gia-su', label: h.findTutor },
        { to: '/blog', label: h.blog },
      ],
    },
    { title: f.forTutors, links: [{ to: '/dang-ky?vai-tro=gia-su', label: h.becomeTutor }] },
    {
      title: strings.legal.footerLabel,
      links: [
        { to: '/privacy', label: strings.legal.privacyLink },
        { to: '/terms', label: strings.legal.termsLink },
      ],
    },
  ]
  return (
    <footer className="border-t border-border">
      <div className="mx-auto grid max-w-6xl gap-8 px-4 py-10 text-sm sm:grid-cols-2 sm:px-6 lg:grid-cols-4 lg:px-8">
        {columns.map((col) => (
          <div key={col.title}>
            <h2 className="font-sans text-xs font-semibold tracking-wide text-muted-foreground uppercase">
              {col.title}
            </h2>
            <ul className="mt-3 flex flex-col gap-1">
              {col.links.map((l) => (
                <li key={l.to}>
                  <Link
                    to={l.to}
                    className="inline-flex min-h-11 items-center text-muted-foreground hover:text-foreground md:min-h-9"
                  >
                    {l.label}
                  </Link>
                </li>
              ))}
            </ul>
          </div>
        ))}
        <div>
          <h2 className="font-sans text-xs font-semibold tracking-wide text-muted-foreground uppercase">
            {f.about}
          </h2>
          <p className="mt-3 max-w-[40ch] text-muted-foreground">{f.aboutBody}</p>
          <p className="mt-3 text-muted-foreground">{strings.app.footer}</p>
        </div>
      </div>
    </footer>
  )
}

/** Khung trang công khai (thiết kế §2.1): header ngang + nội dung + footer. */
export function PublicLayout() {
  return (
    <div className="flex min-h-dvh flex-col">
      <SkipLink />
      <PublicHeader />
      <main id={MAIN_ID} tabIndex={-1} className="flex-1 outline-none">
        <PageTransition>
          <Outlet />
        </PageTransition>
      </main>
      <PublicFooter />
    </div>
  )
}
