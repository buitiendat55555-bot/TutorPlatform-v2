import { BellIcon } from '@phosphor-icons/react'
import { useState, type ReactNode } from 'react'
import { toast } from 'sonner'

import { ApiError } from '@/api/problem'
import { Avatar } from '@/components/Avatar'
import { DateTime } from '@/components/DateTime'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { Money } from '@/components/Money'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { StatusBadge } from '@/components/StatusBadge'
import { ThemeToggle } from '@/components/ThemeToggle'
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from '@/components/ui/alert-dialog'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from '@/components/ui/dialog'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group'
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select'
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from '@/components/ui/sheet'
import { Skeleton } from '@/components/ui/skeleton'
import { Switch } from '@/components/ui/switch'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { Textarea } from '@/components/ui/textarea'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { strings } from '@/lib/i18n/vi'

const t = strings.design

const COLOR_TOKENS = [
  'background',
  'surface',
  'foreground',
  'muted',
  'muted-foreground',
  'border',
  'primary',
  'primary-soft',
  'highlight',
  'success',
  'warning',
  'danger',
  'ink',
  'grid-line',
  'margin-line',
] as const

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section aria-labelledby={`design-${title}`} className="border-t border-border pt-8">
      <h2 id={`design-${title}`} className="text-xl font-semibold text-foreground">
        {title}
      </h2>
      <div className="mt-6">{children}</div>
    </section>
  )
}

/** Trang duyệt hệ thống thiết kế (W15) — chỉ đăng ký route khi `import.meta.env.DEV`. */
export function DesignPage() {
  const [page, setPage] = useState(3)
  const sampleWhen = '2026-11-12T12:00:00Z'

  return (
    <div className="mx-auto flex max-w-6xl flex-col gap-12 px-4 py-10 sm:px-6 lg:px-8 lg:py-16">
      <PageHeader
        title={t.title}
        description={t.description}
        actions={<ThemeToggle variant="segmented" />}
      />

      <Section title={t.sections.colors}>
        <ul className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6">
          {COLOR_TOKENS.map((token) => (
            <li key={token} className="rounded-card border border-border bg-surface p-2">
              <span
                className="block h-14 rounded-control border border-border"
                style={{ backgroundColor: `var(--${token})` }}
              />
              <code className="mt-2 block truncate text-xs text-muted-foreground">{token}</code>
            </li>
          ))}
        </ul>
      </Section>

      <Section title={t.sections.type}>
        <div className="flex max-w-[70ch] flex-col gap-4">
          <p className="font-display text-4xl font-extrabold">{t.typeSamples.display}</p>
          <p className="font-display text-2xl font-extrabold">{t.typeSamples.heading}</p>
          <p className="text-base">{t.typeSamples.body}</p>
          <p className="text-sm text-muted-foreground">{t.typeSamples.small}</p>
          <p className="text-xl tabular-nums">
            <Money value={1250000} /> · <Money value="375000" />
          </p>
        </div>
      </Section>

      <Section title={t.sections.buttons}>
        <div className="flex flex-wrap items-center gap-3">
          <Button>{t.buttons.primary}</Button>
          <Button variant="secondary">{t.buttons.secondary}</Button>
          <Button variant="ghost">{t.buttons.ghost}</Button>
          <Button variant="danger">{t.buttons.danger}</Button>
          <Button variant="link">{t.buttons.link}</Button>
          <Button disabled>{t.buttons.disabled}</Button>
          <Button variant="ghost" size="icon" aria-label={t.buttons.icon}>
            <BellIcon aria-hidden="true" />
          </Button>
        </div>
      </Section>

      <Section title={t.sections.forms}>
        <div className="grid max-w-3xl gap-6 md:grid-cols-2">
          <div className="flex flex-col gap-2">
            <Label htmlFor="d-email">{t.forms.email}</Label>
            <Input
              id="d-email"
              type="email"
              placeholder={t.forms.emailPlaceholder}
              aria-describedby="d-email-hint"
            />
            <p id="d-email-hint" className="text-sm text-muted-foreground">
              {t.forms.emailHint}
            </p>
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="d-rate">{t.forms.rate}</Label>
            <Input
              id="d-rate"
              inputMode="numeric"
              defaultValue="30.000"
              aria-invalid="true"
              aria-describedby="d-rate-error"
            />
            <p id="d-rate-error" className="text-sm text-danger">
              {t.forms.rateError}
            </p>
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="d-subject">{t.forms.subject}</Label>
            <Select>
              <SelectTrigger id="d-subject" className="w-full">
                <SelectValue placeholder={t.forms.subjectPlaceholder} />
              </SelectTrigger>
              <SelectContent>
                {t.forms.subjects.map((s) => (
                  <SelectItem key={s} value={s}>
                    {s}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
          <fieldset className="flex flex-col gap-3">
            <legend className="mb-2 text-sm font-medium">{t.forms.mode}</legend>
            <RadioGroup defaultValue={t.forms.modes[0]} className="flex gap-6">
              {t.forms.modes.map((m) => (
                <div key={m} className="flex items-center gap-2">
                  <RadioGroupItem id={`d-mode-${m}`} value={m} />
                  <Label htmlFor={`d-mode-${m}`}>{m}</Label>
                </div>
              ))}
            </RadioGroup>
          </fieldset>
          <div className="flex flex-col gap-2 md:col-span-2">
            <Label htmlFor="d-note">{t.forms.note}</Label>
            <Textarea id="d-note" placeholder={t.forms.notePlaceholder} />
          </div>
          <div className="flex items-center gap-2">
            <Checkbox id="d-recurring" defaultChecked />
            <Label htmlFor="d-recurring">{t.forms.recurring}</Label>
          </div>
          <div className="flex items-center gap-3">
            <Switch id="d-unread" />
            <Label htmlFor="d-unread">{t.forms.unreadOnly}</Label>
          </div>
        </div>
      </Section>

      <Section title={t.sections.status}>
        <div className="flex flex-wrap gap-3">
          <StatusBadge tone="warning">{t.status.awaitingPayment}</StatusBadge>
          <StatusBadge tone="warning">{t.status.pending}</StatusBadge>
          <StatusBadge tone="primary">{t.status.confirmed}</StatusBadge>
          <StatusBadge tone="success">{t.status.completed}</StatusBadge>
          <StatusBadge tone="muted">{t.status.cancelled}</StatusBadge>
          <StatusBadge tone="danger">{t.status.disputed}</StatusBadge>
          <StatusBadge tone="warning">{t.status.escrow}</StatusBadge>
          <StatusBadge tone="success">{t.status.released}</StatusBadge>
          <StatusBadge tone="primary">{t.status.refunded}</StatusBadge>
          <Badge>{t.forms.subjects[0]}</Badge>
          <Badge variant="soft">{t.forms.subjects[2]}</Badge>
        </div>
      </Section>

      <Section title={t.sections.data}>
        <div className="flex flex-col gap-6">
          <dl className="grid max-w-xl grid-cols-[auto_1fr] gap-x-6 gap-y-2 text-sm">
            <dt className="text-muted-foreground">datetime</dt>
            <dd>
              <DateTime value={sampleWhen} />
            </dd>
            <dt className="text-muted-foreground">short</dt>
            <dd>
              <DateTime value={sampleWhen} format="short" />
            </dd>
            <dt className="text-muted-foreground">long</dt>
            <dd>
              <DateTime value={sampleWhen} format="long" />
            </dd>
            <dt className="text-muted-foreground">money</dt>
            <dd>
              <Money value={-375000} /> · <Money value={225000} signed className="text-success" />
            </dd>
          </dl>
          <Pagination page={page} pageSize={12} totalCount={137} onPageChange={setPage} />
        </div>
      </Section>

      <Section title={t.sections.overlays}>
        <div className="flex flex-wrap gap-3">
          <Dialog>
            <DialogTrigger asChild>
              <Button variant="secondary">{t.overlays.openDialog}</Button>
            </DialogTrigger>
            <DialogContent>
              <DialogHeader>
                <DialogTitle>{t.overlays.dialogTitle}</DialogTitle>
                <DialogDescription>{t.overlays.dialogBody}</DialogDescription>
              </DialogHeader>
              <div className="flex flex-col gap-2">
                <Label htmlFor="d-reason">{t.overlays.reason}</Label>
                <Textarea id="d-reason" />
              </div>
              <DialogFooter showCloseButton>
                <Button>{strings.common.actions.confirm}</Button>
              </DialogFooter>
            </DialogContent>
          </Dialog>

          <AlertDialog>
            <AlertDialogTrigger asChild>
              <Button variant="secondary">{t.overlays.openAlert}</Button>
            </AlertDialogTrigger>
            <AlertDialogContent>
              <AlertDialogHeader>
                <AlertDialogTitle>{t.overlays.alertTitle}</AlertDialogTitle>
                <AlertDialogDescription>{t.overlays.alertBody}</AlertDialogDescription>
              </AlertDialogHeader>
              <AlertDialogFooter>
                <AlertDialogCancel>{strings.common.actions.cancel}</AlertDialogCancel>
                <AlertDialogAction variant="danger">{t.overlays.alertConfirm}</AlertDialogAction>
              </AlertDialogFooter>
            </AlertDialogContent>
          </AlertDialog>

          <Sheet>
            <SheetTrigger asChild>
              <Button variant="secondary">{t.overlays.openSheet}</Button>
            </SheetTrigger>
            <SheetContent side="bottom" className="rounded-t-card">
              <SheetHeader>
                <SheetTitle>{t.overlays.sheetTitle}</SheetTitle>
                <SheetDescription>{t.description}</SheetDescription>
              </SheetHeader>
            </SheetContent>
          </Sheet>

          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button variant="secondary">{t.overlays.menu}</Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="start">
              <DropdownMenuItem>{t.overlays.menuItems[0]}</DropdownMenuItem>
              <DropdownMenuItem>{t.overlays.menuItems[1]}</DropdownMenuItem>
              <DropdownMenuSeparator />
              <DropdownMenuItem variant="danger">{t.overlays.menuItems[2]}</DropdownMenuItem>
            </DropdownMenuContent>
          </DropdownMenu>

          <Tooltip>
            <TooltipTrigger asChild>
              <Button variant="ghost">{t.overlays.tooltip}</Button>
            </TooltipTrigger>
            <TooltipContent>{t.overlays.tooltipBody}</TooltipContent>
          </Tooltip>

          <Button
            variant="ghost"
            onClick={() => {
              toast.success(t.overlays.toastSuccess)
              toast.error(t.overlays.toastError)
            }}
          >
            {t.overlays.toast}
          </Button>
        </div>

        <Tabs defaultValue="0" className="mt-8 max-w-xl">
          <TabsList>
            {t.overlays.tabs.map((label, i) => (
              <TabsTrigger key={label} value={String(i)}>
                {label}
              </TabsTrigger>
            ))}
          </TabsList>
          {t.overlays.tabBodies.map((body, i) => (
            <TabsContent key={body} value={String(i)} className="text-sm text-muted-foreground">
              {body}
            </TabsContent>
          ))}
        </Tabs>
      </Section>

      <Section title={t.sections.states}>
        <div className="grid gap-6 lg:grid-cols-2">
          <div className="flex flex-col gap-3 rounded-card border border-border bg-surface p-5">
            <div className="flex gap-4">
              <Skeleton className="size-[72px] rounded-avatar" />
              <div className="flex flex-1 flex-col gap-2">
                <Skeleton className="h-5 w-2/3" />
                <Skeleton className="h-4 w-1/2" />
                <Skeleton className="h-4 w-1/3" />
              </div>
            </div>
          </div>
          <ErrorState
            error={new ApiError({ status: 0 })}
            onRetry={() => toast(strings.common.actions.retry)}
          />
          <EmptyState
            className="lg:col-span-2"
            title={t.states.emptyTitle}
            description={t.states.emptyBody}
            action={<Button variant="secondary">{t.states.emptyAction}</Button>}
          />
        </div>
      </Section>

      <Section title={t.sections.avatars}>
        <ul className="flex flex-wrap items-end gap-4">
          {t.sampleNames.map((name, i) => (
            <li key={name}>
              <Avatar id={`demo-${i}`} name={name} size={i === 0 ? 'lg' : 'md'} />
            </li>
          ))}
        </ul>
      </Section>
    </div>
  )
}
