import { LockIcon, LockOpenIcon, MagnifyingGlassIcon } from '@phosphor-icons/react'
import { useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { DataTable, TableSkeleton, type Column } from '@/components/DataTable'
import { DateTime } from '@/components/DateTime'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { InlineAlert } from '@/components/InlineAlert'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { StatusBadge } from '@/components/StatusBadge'
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { useAuthState } from '@/features/auth'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { useAdminUsers, useSetUserLock, type UserSummary } from '../queries'
import { pageFrom } from '../status'

const t = strings.admin.users
const ROLES = ['Student', 'Tutor', 'Admin'] as const

/** Người dùng `/quan-tri/nguoi-dung` (thiết kế §3.1): tìm + lọc vai trò trên URL, khoá/mở khoá. */
export function UsersPage() {
  const { user: me } = useAuthState()
  const [params, setParams] = useSearchParams()
  const search = params.get('q') ?? ''
  const roleParam = params.get('vai-tro') ?? ''
  const role = (ROLES as readonly string[]).includes(roleParam) ? roleParam : ''
  const page = pageFrom(params)
  const [draft, setDraft] = useState(search)
  const query = useAdminUsers({ search, role, page })
  const setLock = useSetUserLock()
  const [target, setTarget] = useState<UserSummary | null>(null)

  const update = (next: { search?: string; role?: string; page?: number }) => {
    const p = new URLSearchParams()
    const s = (next.search ?? search).trim()
    const r = next.role ?? role
    if (s) p.set('q', s)
    if (r) p.set('vai-tro', r)
    const pg = next.page ?? 1
    if (pg > 1) p.set('trang', String(pg))
    setParams(p)
  }

  const onSearch = (e: FormEvent) => {
    e.preventDefault()
    update({ search: draft })
  }

  const closeDialog = (o: boolean) => {
    if (!o) {
      setTarget(null)
      setLock.reset()
    }
  }
  const confirm = () => {
    if (!target) return
    const lock = !target.isLocked
    setLock.mutate(
      { id: target.id, lock },
      {
        onSuccess: () => {
          toast.success(format(lock ? t.lockedDone : t.unlockedDone, { name: target.fullName }))
          closeDialog(false)
        },
      },
    )
  }

  const columns: Column<UserSummary>[] = [
    {
      key: 'user',
      header: t.columns.user,
      mobile: 'title',
      cell: (u) => (
        <div className="min-w-0">
          <p className="font-medium text-foreground">{u.fullName}</p>
          <p className="truncate text-sm font-normal text-muted-foreground">{u.email}</p>
        </div>
      ),
    },
    {
      key: 'roles',
      header: t.columns.roles,
      cell: (u) => u.roles.map((r) => t.roles[r] ?? r).join(', '),
    },
    {
      key: 'created',
      header: t.columns.createdAt,
      cell: (u) => <DateTime value={u.createdAt} format="date" />,
    },
    {
      key: 'status',
      header: t.columns.status,
      mobile: 'badge',
      cell: (u) =>
        u.isLocked ? (
          <StatusBadge tone="danger">{t.locked}</StatusBadge>
        ) : u.emailConfirmed ? (
          <StatusBadge tone="success">{t.active}</StatusBadge>
        ) : (
          <StatusBadge tone="warning">{t.unconfirmed}</StatusBadge>
        ),
    },
  ]

  const actions = (u: UserSummary) => {
    // API chặn khoá quản trị và tự khoá mình; ẩn nút cho đỡ nhầm.
    if (u.roles.includes('Admin') || u.id === me?.id) return null
    return (
      <Button
        size="sm"
        variant={u.isLocked ? 'secondary' : 'ghost'}
        onClick={() => setTarget(u)}
        aria-label={format(u.isLocked ? t.unlockLabel : t.lockLabel, { name: u.fullName })}
      >
        {u.isLocked ? <LockOpenIcon aria-hidden="true" /> : <LockIcon aria-hidden="true" />}
        {u.isLocked ? t.unlock : t.lock}
      </Button>
    )
  }

  const filtered = Boolean(search || role)
  let body
  if (query.isPending) body = <TableSkeleton label={t.loading} />
  else if (query.isError)
    body = <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body = (
      <EmptyState
        title={strings.common.table.noMatch}
        description={strings.common.table.noMatchBody}
        action={
          filtered ? (
            <Button
              variant="secondary"
              onClick={() => {
                setDraft('')
                setParams(new URLSearchParams())
              }}
            >
              {strings.common.table.clearFilters}
            </Button>
          ) : undefined
        }
      />
    )
  else
    body = (
      <div className={cn('flex flex-col gap-4', query.isPlaceholderData && 'opacity-60')}>
        <DataTable
          caption={t.caption}
          columns={columns}
          rows={query.data.items}
          rowKey={(u) => u.id}
          actions={actions}
        />
        <Pagination
          page={Number(query.data.page)}
          pageSize={Number(query.data.pageSize)}
          totalCount={Number(query.data.totalCount)}
          onPageChange={(pg) => update({ page: pg })}
        />
      </div>
    )

  const locking = target ? !target.isLocked : false

  return (
    <div className="flex flex-col gap-6">
      <PageHeader title={t.title} description={t.description} />
      <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <form role="search" onSubmit={onSearch} className="flex flex-1 gap-2">
          <div className="flex flex-1 flex-col gap-2">
            <Label htmlFor="user-search">{t.search}</Label>
            <Input
              id="user-search"
              type="search"
              value={draft}
              onChange={(e) => setDraft(e.target.value)}
              placeholder={t.search}
            />
          </div>
          <Button type="submit" variant="secondary" className="self-end">
            <MagnifyingGlassIcon aria-hidden="true" />
            <span className="sr-only sm:not-sr-only">{t.searchSubmit}</span>
          </Button>
        </form>
        <div className="flex flex-col gap-2 sm:w-52">
          <Label htmlFor="user-role">{t.role}</Label>
          <NativeSelect
            id="user-role"
            value={role}
            onChange={(e) => update({ role: e.target.value })}
          >
            <option value="">{t.allRoles}</option>
            {ROLES.map((r) => (
              <option key={r} value={r}>
                {t.roles[r]}
              </option>
            ))}
          </NativeSelect>
        </div>
      </div>
      {body}

      <AlertDialog open={target !== null} onOpenChange={closeDialog}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>
              {target && format(locking ? t.lockTitle : t.unlockTitle, { name: target.fullName })}
            </AlertDialogTitle>
            <AlertDialogDescription>{locking ? t.lockBody : t.unlockBody}</AlertDialogDescription>
          </AlertDialogHeader>
          {setLock.isError && <InlineAlert>{getErrorMessage(setLock.error)}</InlineAlert>}
          <AlertDialogFooter>
            <AlertDialogCancel>{strings.common.actions.cancel}</AlertDialogCancel>
            <Button
              variant={locking ? 'danger' : 'primary'}
              onClick={confirm}
              disabled={setLock.isPending}
            >
              {setLock.isPending
                ? locking
                  ? t.locking
                  : t.unlocking
                : locking
                  ? t.lock
                  : t.unlock}
            </Button>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
