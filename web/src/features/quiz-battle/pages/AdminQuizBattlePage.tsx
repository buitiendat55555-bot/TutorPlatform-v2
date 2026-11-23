import { PencilSimpleIcon, PlusIcon, ProhibitIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { DataTable, TableSkeleton, type Column } from '@/components/DataTable'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { StatusBadge } from '@/components/StatusBadge'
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
import { Button } from '@/components/ui/button'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { pageFrom } from '@/features/admin/status'
import { useSubjects } from '@/features/catalog/queries'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { QuestionFormDialog } from '../components/QuestionFormDialog'
import { OPTION_KEYS } from '../matchState'
import { useAdminQuestions, useDeactivateQuestion } from '../queries'
import type { AdminQuestion } from '../types'

const t = strings.quizBattle.admin
const STATUS_SLUG = { active: 'dang-dung', inactive: 'ngung-dung' } as const
type StatusFilter = keyof typeof STATUS_SLUG | ''

const short = (text: string, max = 60) => (text.length > max ? `${text.slice(0, max - 1)}…` : text)

/**
 * `/quan-tri/dau-tri`: ngân hàng câu hỏi Đấu trí — lọc môn/trạng thái trên URL, phân trang, thêm/sửa
 * trong hộp thoại (kiểm 4 đáp án khác nhau + đáp án đúng), ngừng dùng có xác nhận (không xoá cứng).
 */
export function AdminQuizBattlePage() {
  const [params, setParams] = useSearchParams()
  const subjectKey = params.get('mon') ?? ''
  const slug = params.get('trang-thai')
  const status: StatusFilter =
    slug === STATUS_SLUG.active ? 'active' : slug === STATUS_SLUG.inactive ? 'inactive' : ''
  const page = pageFrom(params)
  const subjects = useSubjects()
  const query = useAdminQuestions({
    subjectKey,
    isActive: status === '' ? undefined : status === 'active',
    page,
  })
  const deactivate = useDeactivateQuestion()
  const [editing, setEditing] = useState<AdminQuestion | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [confirming, setConfirming] = useState<AdminQuestion | null>(null)

  const subjectName = (key: string) => subjects.data?.find((s) => s.slug === key)?.name ?? key

  const update = (next: { subjectKey?: string; status?: StatusFilter; page?: number }) => {
    const p = new URLSearchParams()
    const s = next.subjectKey ?? subjectKey
    const st = next.status ?? status
    if (s) p.set('mon', s)
    if (st) p.set('trang-thai', STATUS_SLUG[st])
    const pg = next.page ?? 1
    if (pg > 1) p.set('trang', String(pg))
    setParams(p)
  }

  const openForm = (q: AdminQuestion | null) => {
    setEditing(q)
    setFormOpen(true)
  }

  const onDeactivate = () => {
    if (!confirming) return
    deactivate.mutate(confirming.id, {
      onSuccess: () => {
        toast.success(t.deactivated)
        setConfirming(null)
      },
      onError: (err) => toast.error(getErrorMessage(err)),
    })
  }

  const columns: Column<AdminQuestion>[] = [
    {
      key: 'text',
      header: t.columns.text,
      mobile: 'title',
      cell: (q) => (
        <p className="max-w-[48ch] font-medium [overflow-wrap:anywhere] text-foreground">
          {q.text}
        </p>
      ),
    },
    { key: 'subject', header: t.columns.subject, cell: (q) => subjectName(q.subjectKey) },
    {
      key: 'answer',
      header: t.columns.answer,
      cell: (q) => {
        const i = Number(q.correctIndex)
        return (
          <span className="[overflow-wrap:anywhere]">
            {format(t.answerKey, { key: OPTION_KEYS[i] ?? '', text: short(q.options[i] ?? '') })}
          </span>
        )
      },
    },
    {
      key: 'status',
      header: t.columns.status,
      mobile: 'badge',
      cell: (q) =>
        q.isActive ? (
          <StatusBadge tone="success">{t.active}</StatusBadge>
        ) : (
          <StatusBadge tone="muted">{t.inactive}</StatusBadge>
        ),
    },
  ]

  const actions = (q: AdminQuestion) => (
    <div className="flex items-center justify-end gap-1">
      <Button
        size="sm"
        variant="ghost"
        onClick={() => openForm(q)}
        aria-label={format(t.editLabel, { text: short(q.text, 40) })}
      >
        <PencilSimpleIcon aria-hidden="true" />
        <span className="max-lg:sr-only">{t.edit}</span>
      </Button>
      {q.isActive && (
        <Button
          size="sm"
          variant="ghost"
          onClick={() => setConfirming(q)}
          aria-label={format(t.deactivateLabel, { text: short(q.text, 40) })}
        >
          <ProhibitIcon aria-hidden="true" />
          <span className="max-lg:sr-only">{t.deactivate}</span>
        </Button>
      )}
    </div>
  )

  const filtered = Boolean(subjectKey || status)
  let body
  if (query.isPending) body = <TableSkeleton label={t.loading} />
  else if (query.isError)
    body = <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body = filtered ? (
      <EmptyState
        title={strings.common.table.noMatch}
        description={strings.common.table.noMatchBody}
        action={
          <Button variant="secondary" onClick={() => setParams(new URLSearchParams())}>
            {strings.common.table.clearFilters}
          </Button>
        }
      />
    ) : (
      <EmptyState
        title={t.emptyTitle}
        description={t.emptyBody}
        action={
          <Button onClick={() => openForm(null)}>
            <PlusIcon aria-hidden="true" />
            {t.create}
          </Button>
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
          rowKey={(q) => q.id}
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

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        title={t.title}
        description={t.description}
        actions={
          <Button onClick={() => openForm(null)}>
            <PlusIcon aria-hidden="true" />
            {t.create}
          </Button>
        }
      />
      <div className="grid gap-3 sm:grid-cols-2 lg:max-w-xl">
        <div className="flex flex-col gap-2">
          <Label htmlFor="qb-filter-subject">{t.subject}</Label>
          <NativeSelect
            id="qb-filter-subject"
            value={subjectKey}
            onChange={(e) => update({ subjectKey: e.target.value })}
          >
            <option value="">{t.subjectAll}</option>
            {(subjects.data ?? []).map((s) => (
              <option key={s.slug} value={s.slug}>
                {s.name}
              </option>
            ))}
          </NativeSelect>
        </div>
        <div className="flex flex-col gap-2">
          <Label htmlFor="qb-filter-status">{t.status}</Label>
          <NativeSelect
            id="qb-filter-status"
            value={status}
            onChange={(e) => update({ status: e.target.value as StatusFilter })}
          >
            <option value="">{t.statusAll}</option>
            <option value="active">{t.statusActive}</option>
            <option value="inactive">{t.statusInactive}</option>
          </NativeSelect>
        </div>
      </div>
      {body}

      <QuestionFormDialog
        question={editing}
        open={formOpen}
        onOpenChange={setFormOpen}
        defaultSubject={subjectKey}
      />
      <AlertDialog open={confirming !== null} onOpenChange={(o) => !o && setConfirming(null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t.confirmDeactivate.title}</AlertDialogTitle>
            <AlertDialogDescription>{t.confirmDeactivate.body}</AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>{strings.common.actions.cancel}</AlertDialogCancel>
            <AlertDialogAction
              variant="danger"
              disabled={deactivate.isPending}
              onClick={(e) => {
                e.preventDefault()
                onDeactivate()
              }}
            >
              {t.confirmDeactivate.confirm}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
