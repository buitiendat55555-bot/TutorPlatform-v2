import { createElement, type JSX } from 'react'
import Markdown, { type Components, type ExtraProps, type UrlTransform } from 'react-markdown'

import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { safeUrl } from '../safeUrl'

const urlTransform: UrlTransform = (url, key) => safeUrl(url, key)

type Props<T extends keyof JSX.IntrinsicElements> = JSX.IntrinsicElements[T] & ExtraProps

/** Bỏ `node` (cây hast react-markdown truyền vào) trước khi đưa props xuống DOM. */
function domProps<T extends ExtraProps>(props: T): Omit<T, 'node'> {
  const out = { ...props }
  delete out.node
  return out
}

/** Phần tử có lớp kiểu chữ cố định (gộp với `className` nếu có). */
function styled<T extends keyof JSX.IntrinsicElements>(tag: T, className: string) {
  function Styled(props: Props<T>) {
    const rest = domProps(props) as Record<string, unknown>
    return createElement(tag, { ...rest, className: cn(className, rest.className as string) })
  }
  Styled.displayName = `Md.${tag}`
  return Styled
}

/** Tiêu đề `#` trong bài hạ xuống h2 (h1 của trang là tiêu đề bài). */
const H2 = 'mt-10 mb-3 text-[1.375rem] leading-tight font-semibold sm:text-2xl'
const Heading2 = styled('h2', H2)
const SMALL_HEADING = 'mt-6 mb-2 font-sans text-base font-semibold'

function MdLink(props: Props<'a'>) {
  const { href, children, ...rest } = domProps(props)
  // urlTransform đã bỏ href không an toàn ⇒ chỉ còn chữ.
  if (!href) return <span>{children}</span>
  const external = href.startsWith('http:') || href.startsWith('https:')
  return (
    <a
      {...rest}
      href={href}
      className="font-medium text-primary underline underline-offset-4 hover:decoration-2"
      rel="noopener noreferrer nofollow"
      {...(external ? { target: '_blank' } : {})}
    >
      {children}
    </a>
  )
}

function MdImage(props: Props<'img'>) {
  const { src, alt } = props
  if (typeof src !== 'string' || !src)
    return (
      <span className="my-4 block rounded-control border border-dashed border-border px-3 py-2 text-sm text-muted-foreground">
        {alt ? `${alt} — ` : ''}
        {strings.blog.post.imageBlocked}
      </span>
    )
  return (
    <img
      src={src}
      alt={alt ?? ''}
      loading="lazy"
      decoding="async"
      referrerPolicy="no-referrer"
      className="my-6 h-auto max-w-full rounded-card border border-border"
    />
  )
}

const components: Components = {
  h1: Heading2,
  h2: Heading2,
  h3: styled('h3', 'mt-8 mb-2 text-lg leading-snug font-semibold'),
  h4: styled('h4', SMALL_HEADING),
  h5: styled('h5', SMALL_HEADING),
  h6: styled('h6', SMALL_HEADING),
  p: styled('p', 'my-4'),
  ul: styled('ul', 'my-4 list-disc space-y-2 pl-6 marker:text-muted-foreground'),
  ol: styled('ol', 'my-4 list-decimal space-y-2 pl-6 marker:text-muted-foreground'),
  blockquote: styled(
    'blockquote',
    'my-6 border-l-2 border-primary pl-4 text-muted-foreground italic',
  ),
  hr: styled('hr', 'my-10 border-border'),
  strong: styled('strong', 'font-semibold text-foreground'),
  code: styled(
    'code',
    'rounded-sm bg-muted px-1.5 py-0.5 font-mono text-[0.875em] text-foreground',
  ),
  pre: styled(
    'pre',
    'my-6 overflow-x-auto rounded-control border border-border bg-muted p-4 text-sm [&_code]:bg-transparent [&_code]:p-0',
  ),
  a: MdLink,
  img: MdImage,
}

interface SafeMarkdownProps {
  children: string
  className?: string
}

/**
 * Render Markdown của blog an toàn: KHÔNG có HTML thô (`skipHtml` bỏ mọi nút HTML, không dùng
 * rehype-raw, không `dangerouslySetInnerHTML`), URL lọc qua {@link safeUrl}. Kiểu chữ đọc dài:
 * Be Vietnam Pro 16–17px, line-height 1.7; vùng chứa giới hạn `max-w-[65ch]`.
 */
export function SafeMarkdown({ children, className }: SafeMarkdownProps) {
  return (
    <div className={cn('text-base leading-[1.7] text-foreground sm:text-[1.0625rem]', className)}>
      <Markdown skipHtml urlTransform={urlTransform} components={components}>
        {children}
      </Markdown>
    </div>
  )
}
