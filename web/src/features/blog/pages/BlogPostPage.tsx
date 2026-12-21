import { ArrowLeftIcon } from '@phosphor-icons/react'
import { Link, useParams } from 'react-router'

import { isApiError } from '@/api/problem'
import { StatusPage } from '@/app/StatusPage'
import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { formatLongDate } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { SafeMarkdown } from '../components/SafeMarkdown'
import { TagChip } from '../components/TagChip'
import { BLOG_PATH } from '../paths'
import { useBlogPost } from '../queries'
import { safeUrl } from '../safeUrl'
import { useDocumentMeta } from '../useDocumentMeta'

const t = strings.blog.post

function BackLink() {
  return (
    <Link
      to={BLOG_PATH}
      className="inline-flex min-h-11 items-center gap-2 rounded-control text-sm font-medium text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-9"
    >
      <ArrowLeftIcon size={18} aria-hidden="true" />
      {t.back}
    </Link>
  )
}

function PostSkeleton() {
  return (
    <div role="status" aria-label={t.loading} className="flex flex-col gap-4">
      <Skeleton className="h-4 w-48" />
      <Skeleton className="h-10 w-full max-w-[30ch]" />
      <Skeleton className="h-5 w-full max-w-[60ch]" />
      <div className="mt-6 flex flex-col gap-3">
        {[0, 1, 2, 3, 4].map((i) => (
          <Skeleton key={i} className="h-4 w-full max-w-[65ch]" />
        ))}
      </div>
    </div>
  )
}

/**
 * Bài blog `/blog/:slug`: cột đọc ~65 ký tự/dòng, tiêu đề đậm `font-display`, tóm tắt làm đoạn mở đầu, nội
 * dung Markdown render an toàn. Bài nháp/không có (404 `blog.not_found`) ⇒ trang 404 riêng.
 */
export function BlogPostPage() {
  const { slug = '' } = useParams()
  const query = useBlogPost(slug)
  const post = query.data
  const cover = post?.coverImageUrl ? safeUrl(post.coverImageUrl, 'src') : undefined
  useDocumentMeta(post ? format(t.metaTitle, { title: post.title }) : undefined, post?.summary)

  if (query.isError && isApiError(query.error) && query.error.status === 404)
    return (
      <StatusPage
        eyebrow={t.notFoundEyebrow}
        title={t.notFoundTitle}
        body={t.notFoundBody}
        actions={
          <Button asChild>
            <Link to={BLOG_PATH}>{t.back}</Link>
          </Button>
        }
      />
    )

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-8 sm:px-6 md:py-12 lg:px-8">
      <BackLink />
      <div className="mt-6 md:mt-10">
        {query.isPending ? (
          <PostSkeleton />
        ) : query.isError ? (
          <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
        ) : (
          <article className="flex flex-col">
            <header className="max-w-[65ch]">
              <p className="text-sm text-muted-foreground tabular-nums">
                {t.published}{' '}
                <time dateTime={post!.publishedAt}>{formatLongDate(post!.publishedAt)}</time>
                <span aria-hidden="true"> · </span>
                {format(t.by, { author: post!.authorName })}
              </p>
              <h1 className="mt-4 text-[2rem] leading-[1.15] font-semibold text-foreground md:text-5xl">
                {post!.title}
              </h1>
              <p className="mt-5 text-lg leading-relaxed text-muted-foreground md:text-xl">
                {post!.summary}
              </p>
              {post!.tags.length > 0 && (
                <ul aria-label={t.tagsLabel} className="mt-5 flex flex-wrap gap-2">
                  {post!.tags.map((tag) => (
                    <li key={tag}>
                      <TagChip tag={tag} />
                    </li>
                  ))}
                </ul>
              )}
            </header>
            {cover && (
              <img
                src={cover}
                alt=""
                decoding="async"
                referrerPolicy="no-referrer"
                className="mt-8 aspect-[16/9] w-full max-w-4xl rounded-card border border-border bg-muted object-cover"
              />
            )}
            <hr className="my-8 w-16 border-t-2 border-highlight md:my-10" />
            <SafeMarkdown className="max-w-[65ch]">{post!.bodyMarkdown}</SafeMarkdown>
            <div className="mt-12 max-w-[65ch] border-t border-border pt-6">
              <BackLink />
            </div>
          </article>
        )}
      </div>
    </div>
  )
}
