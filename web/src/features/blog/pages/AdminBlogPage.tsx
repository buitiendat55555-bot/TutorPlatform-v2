import {
  ArrowSquareOutIcon,
  EyeSlashIcon,
  PaperPlaneTiltIcon,
  PencilSimpleIcon,
  PlusIcon,
  TrashIcon,
} from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { toast } from 'sonner'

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
import { Button, buttonVariants } from '@/components/ui/button'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { pageFrom } from '@/features/admin/status'
import { cn } from '@/lib/cn'
import { formatDate } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { BlogPostFormDialog } from '../components/BlogPostFormDialog'
import { blogPostPath } from '../paths'
import {
  useAdminBlogPosts,
  useDeleteBlogPost,
  useSetBlogPublished,
  type AdminBlogPostSummary,
  type BlogPostStatus,
} from '../queries'

const t = strings.blog.admin
const STATUS_SLUG: Record<BlogPostStatus, string> = { Draft: 'nhap', Published: 'da-xuat-ban' }

function statusFrom(slug: string | null): BlogPostStatus | undefined {
  if (slug === STATUS_SLUG.Draft) return 'Draft'
  if (slug === STATUS_SLUG.Published) return 'Published'
  return undefined
}

/**
 * Quản trị blog `/quan-tri/blog`: bảng bài (lọc trạng thái trên URL, phân trang), viết/sửa trong
 * hộp thoại, xuất bản/gỡ, xoá có xác nhận.
 */
export function AdminBlogPage() {
  const [params, setParams] = useSearchParams()
  const status = statusFrom(params.get('trang-thai'))
  const page = pageFrom(params)
  const query = useAdminBlogPosts({ status, page })
  const publish = useSetBlogPublished()
  const remove = useDeleteBlogPost()
  const [busy, setBusy] = useState<string | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [editingId, setEditingId] = useState<string | null>(null)
  const [deleting, setDeleting] = useState<AdminBlogPostSummary | null>(null)

  const update = (next: { status?: BlogPostStatus | ''; page?: number }) => {
    const p = new URLSearchParams()
    const st = next.status === undefined ? status : next.status || undefined
    if (st) p.set('trang-thai', STATUS_SLUG[st])
    const pg = next.page ?? 1
    if (pg > 1) p.set('trang', String(pg))
    setParams(p)
  }

  const openForm = (id: string | null) => {
    setEditingId(id)
    setFormOpen(true)
  }

  const togglePublish = (p: AdminBlogPostSummary) => {
    const next = p.status !== 'Published'
    setBusy(p.id)
    publish.mutate(
      { id: p.id, publish: next },
      {
        onSuccess: () =>
          toast.success(format(next ? t.published : t.unpublished, { title: p.title })),
        onSettled: () => setBusy(null),
      },
    )
  }

  const confirmDelete = () => {
    if (!deleting) return
    const p = deleting
    remove.mutate(p.id, {
      onSuccess: () => {
        toast.success(format(t.removed, { title: p.title }))
        setDeleting(null)
      },
    })
  }

  const columns: Column<AdminBlogPostSummary>[] = [
    {
      key: 'title',
      header: t.columns.title,
      mobile: 'title',
      cell: (p) => (
        <div className="min-w-0">
          <p className="font-semibold text-foreground">{p.title}</p>
          <p className="truncate font-mono text-xs font-normal text-muted-foreground">/{p.slug}</p>
        </div>
      ),
    },
    {
      key: 'tags',
      header: t.columns.tags,
      cell: (p) =>
        p.tags.length ? (
          <span className="text-sm text-muted-foreground">{p.tags.join(', ')}</span>
        ) : (
          <span aria-hidden="true">—</span>
        ),
    },
    {
      key: 'updated',
      header: t.columns.updated,
      cell: (p) => (
        <span className="flex flex-col text-sm tabular-nums">
          {formatDate(p.updatedAt ?? p.createdAt)}
          <span className="text-xs text-muted-foreground">
            {p.publishedAt
              ? format(t.publishedOn, { date: formatDate(p.publishedAt) })
              : t.notPublished}
          </span>
        </span>
      ),
    },
    {
      key: 'status',
      header: t.columns.status,
      mobile: 'badge',
      cell: (p) => (
        <StatusBadge tone={p.status === 'Published' ? 'success' : 'muted'}>
          {t.statuses[p.status]}
        </StatusBadge>
      ),
    },
  ]

  const actions = (p: AdminBlogPostSummary) => {
    const isPublished = p.status === 'Published'
    return (
      <div className="flex flex-nowrap items-center justify-end gap-1">
        <Button
          size="sm"
          variant="ghost"
          onClick={() => openForm(p.id)}
          aria-label={format(t.editLabel, { title: p.title })}
        >
          <PencilSimpleIcon aria-hidden="true" />
          <span className="max-xl:sr-only">{t.edit}</span>
        </Button>
        <Button
          size="sm"
          variant="ghost"
          disabled={busy === p.id}
          onClick={() => togglePublish(p)}
          aria-label={format(isPublished ? t.unpublishLabel : t.publishLabel, { title: p.title })}
        >
          {isPublished ? (
            <EyeSlashIcon aria-hidden="true" />
          ) : (
            <PaperPlaneTiltIcon aria-hidden="true" />
          )}
          <span className="max-xl:sr-only">{isPublished ? t.unpublish : t.publish}</span>
        </Button>
        {isPublished && (
          <Button
            asChild
            size="sm"
            variant="ghost"
            aria-label={format(t.viewLabel, { title: p.title })}
          >
            <Link to={blogPostPath(p.slug)} target="_blank" rel="noopener noreferrer">
              <ArrowSquareOutIcon aria-hidden="true" />
              <span className="max-2xl:sr-only">{t.view}</span>
            </Link>
          </Button>
        )}
        <Button
          size="sm"
          variant="ghost"
          className="text-danger hover:text-danger"
          onClick={() => setDeleting(p)}
          aria-label={format(t.removeLabel, { title: p.title })}
        >
          <TrashIcon aria-hidden="true" />
          <span className="max-2xl:sr-only">{t.remove}</span>
        </Button>
      </div>
    )
  }

  let body
  if (query.isPending) body = <TableSkeleton label={t.loading} />
  else if (query.isError)
    body = <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body = status ? (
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
          rowKey={(p) => p.id}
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
      <div className="flex flex-col gap-2 sm:w-56">
        <Label htmlFor="blog-status">{t.status}</Label>
        <NativeSelect
          id="blog-status"
          value={status ?? ''}
          onChange={(e) => update({ status: e.target.value as BlogPostStatus | '' })}
        >
          <option value="">{t.statusAll}</option>
          <option value="Draft">{t.statuses.Draft}</option>
          <option value="Published">{t.statuses.Published}</option>
        </NativeSelect>
      </div>
      {body}

      <BlogPostFormDialog postId={editingId} open={formOpen} onOpenChange={setFormOpen} />
      <AlertDialog open={deleting !== null} onOpenChange={(o) => !o && setDeleting(null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t.confirmRemoveTitle}</AlertDialogTitle>
            <AlertDialogDescription>
              {format(t.confirmRemoveBody, { title: deleting?.title ?? '' })}
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>{strings.common.actions.cancel}</AlertDialogCancel>
            <AlertDialogAction
              className={buttonVariants({ variant: 'danger' })}
              disabled={remove.isPending}
              onClick={(e) => {
                e.preventDefault()
                confirmDelete()
              }}
            >
              {remove.isPending ? t.removing : t.confirmRemove}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
