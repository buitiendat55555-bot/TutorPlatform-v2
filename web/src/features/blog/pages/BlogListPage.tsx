import { MagnifyingGlassIcon, XIcon } from '@phosphor-icons/react'
import { useRef, useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { NotebookIllustration } from '@/components/Illustrations'
import { Pagination } from '@/components/Pagination'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { formatDate, formatNumber } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { TagChip } from '../components/TagChip'
import { PAGE_PARAM, QUERY_PARAM, TAG_PARAM, blogListPath, blogPostPath } from '../paths'
import { useBlogPosts, type BlogPostSummary } from '../queries'
import { safeUrl } from '../safeUrl'
import { useDocumentMeta } from '../useDocumentMeta'

const t = strings.blog.list

function pageFrom(params: URLSearchParams): number {
  return Math.max(1, Number.parseInt(params.get(PAGE_PARAM) ?? '1', 10) || 1)
}

function PostItem({ post }: { post: BlogPostSummary }) {
  const href = blogPostPath(post.slug)
  // Phòng thủ thêm: backend đã chỉ nhận https, web cũng chỉ hiển thị ảnh https.
  const cover = post.coverImageUrl ? safeUrl(post.coverImageUrl, 'src') : undefined
  return (
    <li className="border-t border-border py-8 first:border-t-0 first:pt-0 md:py-10">
      <article className="grid gap-5 md:grid-cols-12 md:gap-8">
        <div className="flex flex-col gap-3 md:col-span-8">
          <p className="text-sm text-muted-foreground tabular-nums">
            <time dateTime={post.publishedAt}>{formatDate(post.publishedAt)}</time>
            <span aria-hidden="true"> · </span>
            {post.authorName}
          </p>
          <h2 className="text-[1.375rem] leading-tight font-semibold text-foreground md:text-[1.75rem]">
            <Link
              to={href}
              className="rounded-control decoration-primary decoration-2 underline-offset-4 hover:underline focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
            >
              {post.title}
            </Link>
          </h2>
          <p className="max-w-[65ch] text-base text-muted-foreground">{post.summary}</p>
          {post.tags.length > 0 && (
            <ul aria-label={strings.blog.post.tagsLabel} className="flex flex-wrap gap-2 pt-1">
              {post.tags.map((tag) => (
                <li key={tag}>
                  <TagChip tag={tag} />
                </li>
              ))}
            </ul>
          )}
        </div>
        {cover && (
          <Link
            to={href}
            tabIndex={-1}
            aria-hidden="true"
            className="order-first block overflow-hidden rounded-card border border-border md:order-none md:col-span-4"
          >
            <img
              src={cover}
              alt=""
              loading="lazy"
              decoding="async"
              referrerPolicy="no-referrer"
              className="aspect-[4/3] w-full bg-muted object-cover"
            />
          </Link>
        )}
      </article>
    </li>
  )
}

function ListSkeleton() {
  return (
    <div role="status" aria-label={t.loading} className="flex flex-col">
      {[0, 1, 2].map((i) => (
        <div key={i} className="flex flex-col gap-3 border-t border-border py-8 first:border-t-0">
          <Skeleton className="h-4 w-40" />
          <Skeleton className="h-7 w-3/4" />
          <Skeleton className="h-4 w-full max-w-[60ch]" />
          <Skeleton className="h-4 w-2/3 max-w-[50ch]" />
        </div>
      ))}
    </div>
  )
}

/**
 * Blog công khai `/blog`: danh sách bài đã xuất bản (mới nhất trước) kiểu mục lục tạp chí — ngày,
 * tác giả, tiêu đề đậm `font-display`, tóm tắt, chủ đề; ảnh bìa bên phải nếu có. Tìm theo `q`, lọc `chu-de`,
 * phân trang `trang` trên URL.
 */
export function BlogListPage() {
  const [params, setParams] = useSearchParams()
  const q = params.get(QUERY_PARAM)?.trim() ?? ''
  const tag = params.get(TAG_PARAM)?.trim() ?? ''
  const page = pageFrom(params)
  const [draft, setDraft] = useState(q)
  const topRef = useRef<HTMLDivElement>(null)
  const query = useBlogPosts({ tag, q, page })
  useDocumentMeta(t.metaTitle, t.description)

  const go = (next: { tag?: string; q?: string; page?: number }) => {
    const target = blogListPath({ tag, q, ...next })
    setParams(new URLSearchParams(target.split('?')[1] ?? ''))
  }
  const onSearch = (e: FormEvent) => {
    e.preventDefault()
    go({ q: draft.trim(), page: 1 })
  }
  const clearAll = () => {
    setDraft('')
    setParams(new URLSearchParams())
  }

  // Chủ đề gợi ý: gom từ các bài đang hiển thị (+ chủ đề đang lọc), không cần thêm API.
  const tags = Array.from(
    new Set([...(tag ? [tag] : []), ...(query.data?.items.flatMap((p) => p.tags) ?? [])]),
  )

  let body
  if (query.isPending) body = <ListSkeleton />
  else if (query.isError)
    body = <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body =
      q || tag ? (
        <EmptyState
          title={t.noMatchTitle}
          description={t.noMatchBody}
          action={
            <Button variant="secondary" onClick={clearAll}>
              {t.clearFilters}
            </Button>
          }
        />
      ) : (
        <EmptyState
          title={t.emptyTitle}
          description={t.emptyBody}
          illustration={<NotebookIllustration className="h-28 w-auto text-primary" />}
          action={
            <Button asChild variant="secondary">
              <Link to="/tim-gia-su">{strings.shell.header.findTutor}</Link>
            </Button>
          }
        />
      )
  else
    body = (
      <div className={cn('flex flex-col gap-10', query.isPlaceholderData && 'opacity-60')}>
        <ol aria-label={t.listLabel} className="flex flex-col">
          {query.data.items.map((post) => (
            <PostItem key={post.slug} post={post} />
          ))}
        </ol>
        <Pagination
          page={Number(query.data.page)}
          pageSize={Number(query.data.pageSize)}
          totalCount={Number(query.data.totalCount)}
          onPageChange={(pg) => {
            go({ page: pg })
            topRef.current?.scrollIntoView({ block: 'start' })
          }}
        />
      </div>
    )

  return (
    <div
      ref={topRef}
      className="mx-auto flex max-w-6xl flex-col gap-10 px-4 py-10 sm:px-6 md:py-16 lg:px-8"
    >
      <header className="grid gap-8 md:grid-cols-12 md:items-end">
        <div className="md:col-span-7">
          <p className="flex items-center gap-3 text-sm font-medium text-muted-foreground">
            <span aria-hidden="true" className="h-px w-8 bg-highlight" />
            {t.eyebrow}
          </p>
          <h1 className="mt-4 text-4xl font-extrabold text-foreground md:text-5xl">{t.title}</h1>
          <p className="mt-4 max-w-[55ch] text-lg text-muted-foreground">{t.description}</p>
        </div>
        <form role="search" onSubmit={onSearch} className="flex gap-2 md:col-span-5">
          <div className="flex flex-1 flex-col gap-2">
            <Label htmlFor="blog-search">{t.search}</Label>
            <Input
              id="blog-search"
              type="search"
              value={draft}
              onChange={(e) => setDraft(e.target.value)}
              placeholder={t.searchPlaceholder}
              autoComplete="off"
              maxLength={100}
            />
          </div>
          <Button type="submit" variant="secondary" className="self-end">
            <MagnifyingGlassIcon aria-hidden="true" />
            <span className="sr-only sm:not-sr-only">{t.searchSubmit}</span>
          </Button>
        </form>
      </header>

      {(tags.length > 0 || tag) && (
        <nav aria-label={t.tagsLabel} className="flex flex-col gap-3 border-y border-border py-4">
          <ul className="flex flex-wrap items-center gap-2">
            <li>
              <Link
                to={blogListPath({ q })}
                aria-current={!tag ? 'true' : undefined}
                className={cn(
                  'inline-flex min-h-10 items-center rounded-full border px-3 text-sm transition-colors focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-8',
                  !tag
                    ? 'border-primary bg-primary-soft text-foreground'
                    : 'border-border text-muted-foreground hover:border-primary hover:text-foreground',
                )}
              >
                {t.allTags}
              </Link>
            </li>
            {tags.map((tg) => (
              <li key={tg}>
                <TagChip tag={tg} active={tg === tag} />
              </li>
            ))}
          </ul>
          {tag && (
            <p className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
              {format(t.tagFilterActive, { tag })}
              {query.data && (
                <span className="tabular-nums">
                  · {format(t.resultCount, { count: formatNumber(Number(query.data.totalCount)) })}
                </span>
              )}
              <Button variant="link" size="sm" onClick={() => go({ tag: '', page: 1 })}>
                <XIcon aria-hidden="true" />
                {t.clearTag}
              </Button>
            </p>
          )}
        </nav>
      )}

      <section aria-label={t.listLabel}>{body}</section>
    </div>
  )
}
