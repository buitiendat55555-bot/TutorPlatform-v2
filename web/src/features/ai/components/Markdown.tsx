import { Fragment, type ReactNode } from 'react'

import { parseBlocks, parseInline, type Inline } from '../markdown'

/** Hiển thị markdown tối giản (xem `../markdown.ts`) bằng React element, không HTML thô. */
export interface MarkdownProps {
  text: string
  /** Trả nút trích dẫn cho chỉ số hợp lệ, `null` ⇒ hiện nguyên chữ `[n]` (không thành link). */
  renderCitation?: (index: number) => ReactNode | null
  /** Phần tử chèn cuối khối cuối (con trỏ đang viết). */
  tail?: ReactNode
}

function InlineNodes({
  nodes,
  renderCitation,
}: {
  nodes: Inline[]
  renderCitation?: MarkdownProps['renderCitation']
}) {
  return (
    <>
      {nodes.map((n, i) => {
        switch (n.kind) {
          case 'text':
            return <Fragment key={i}>{n.text}</Fragment>
          case 'strong':
            return (
              <strong key={i} className="font-semibold text-foreground">
                <InlineNodes nodes={n.children} renderCitation={renderCitation} />
              </strong>
            )
          case 'code':
            return (
              <code
                key={i}
                className="rounded-[4px] bg-muted px-1 py-0.5 font-mono text-[0.9em] text-foreground"
              >
                {n.text}
              </code>
            )
          case 'cite': {
            const node = renderCitation?.(n.index)
            return <Fragment key={i}>{node ?? `[${n.index}]`}</Fragment>
          }
          case 'link':
            return (
              <a
                key={i}
                href={n.href}
                target="_blank"
                rel="noopener noreferrer nofollow"
                className="break-all text-primary underline underline-offset-2"
              >
                {n.href}
              </a>
            )
        }
      })}
    </>
  )
}

export function Markdown({ text, renderCitation, tail }: MarkdownProps) {
  const blocks = parseBlocks(text)
  const lastIndex = blocks.length - 1
  if (blocks.length === 0) return tail ? <p>{tail}</p> : null
  return (
    <div className="flex flex-col gap-3 text-base leading-relaxed text-foreground">
      {blocks.map((b, bi) => {
        const end = bi === lastIndex ? tail : null
        switch (b.kind) {
          case 'p':
            return (
              <p key={bi}>
                {b.lines.map((line, li) => (
                  <Fragment key={li}>
                    {li > 0 && <br />}
                    <InlineNodes nodes={parseInline(line)} renderCitation={renderCitation} />
                  </Fragment>
                ))}
                {end}
              </p>
            )
          case 'ul':
            return (
              <ul
                key={bi}
                className="flex list-disc flex-col gap-1 pl-6 marker:text-muted-foreground"
              >
                {b.items.map((item, ii) => (
                  <li key={ii}>
                    <InlineNodes nodes={parseInline(item)} renderCitation={renderCitation} />
                    {ii === b.items.length - 1 && end}
                  </li>
                ))}
              </ul>
            )
          case 'ol':
            return (
              <ol
                key={bi}
                start={b.start}
                className="flex list-decimal flex-col gap-1 pl-6 marker:text-muted-foreground marker:tabular-nums"
              >
                {b.items.map((item, ii) => (
                  <li key={ii}>
                    <InlineNodes nodes={parseInline(item)} renderCitation={renderCitation} />
                    {ii === b.items.length - 1 && end}
                  </li>
                ))}
              </ol>
            )
          case 'code':
            return (
              <pre
                key={bi}
                className="overflow-x-auto rounded-control border border-border bg-muted p-3 font-mono text-sm leading-normal"
              >
                <code>{b.text}</code>
                {end}
              </pre>
            )
        }
      })}
    </div>
  )
}
