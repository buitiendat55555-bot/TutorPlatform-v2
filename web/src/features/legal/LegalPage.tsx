import { useDocumentMeta } from '@/features/blog/useDocumentMeta'
import { strings } from '@/lib/i18n/vi'
import type { LegalDocument } from '@/lib/i18n/vi/legal'

function LegalDocumentView({ doc }: { doc: LegalDocument }) {
  useDocumentMeta(doc.metaTitle, doc.metaDescription)
  return (
    <article className="mx-auto max-w-3xl px-4 py-10 sm:px-6 md:py-14">
      <header className="border-b border-border pb-6">
        <h1 className="text-[1.75rem] leading-tight font-semibold text-foreground md:text-[2.25rem]">
          {doc.title}
        </h1>
        <p className="mt-2 text-sm text-muted-foreground">{doc.updated}</p>
        <p className="mt-4 max-w-[65ch] text-base text-muted-foreground">{doc.intro}</p>
      </header>
      {doc.sections.map((section) => (
        <section key={section.heading} className="mt-8">
          <h2 className="text-lg font-semibold text-foreground md:text-xl">{section.heading}</h2>
          {section.paragraphs?.map((p) => (
            <p key={p} className="mt-3 max-w-[65ch] text-base text-foreground/90">
              {p}
            </p>
          ))}
          {section.items ? (
            <ul className="mt-3 max-w-[65ch] list-disc space-y-2 pl-5 text-base text-foreground/90">
              {section.items.map((item) => (
                <li key={item}>{item}</li>
              ))}
            </ul>
          ) : null}
        </section>
      ))}
    </article>
  )
}

export function PrivacyPage() {
  return <LegalDocumentView doc={strings.legal.privacy} />
}

export function TermsPage() {
  return <LegalDocumentView doc={strings.legal.terms} />
}
