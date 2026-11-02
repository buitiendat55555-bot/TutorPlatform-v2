import { ArrowRightIcon, CpuIcon } from '@phosphor-icons/react'

import { strings } from '@/lib/i18n/vi'

const t = strings.home

export function HomePage() {
  return (
    <div className="flex min-h-dvh flex-col">
      <a
        href="#noi-dung"
        className="sr-only rounded-control bg-surface px-4 py-2 text-sm font-medium text-foreground focus:not-sr-only focus:absolute focus:top-4 focus:left-4"
      >
        {strings.app.skipToContent}
      </a>

      <header className="border-b border-border">
        <div className="mx-auto flex max-w-6xl items-center justify-between gap-4 px-4 py-4 sm:px-6 lg:px-8">
          <span className="font-serif text-lg font-semibold tracking-tight text-foreground">
            {strings.app.name}
          </span>
          <span className="rounded-control border border-border px-2 py-1 text-xs font-medium text-muted-foreground">
            {strings.app.previewBadge}
          </span>
        </div>
      </header>

      <main id="noi-dung" className="flex-1">
        <div className="mx-auto grid max-w-6xl gap-12 px-4 pt-12 pb-16 sm:px-6 md:pt-16 lg:grid-cols-12 lg:gap-16 lg:px-8 lg:pt-24 lg:pb-24">
          <section aria-labelledby="home-title" className="lg:col-span-7">
            <p className="flex items-center gap-3 text-sm font-medium text-muted-foreground">
              <span aria-hidden="true" className="h-px w-8 bg-highlight" />
              {t.eyebrow}
            </p>

            <h1 id="home-title" className="mt-6 text-3xl font-semibold text-foreground sm:text-4xl">
              {t.title}
              <span className="mt-3 block text-2xl font-normal text-foreground sm:text-3xl">
                {t.tagline}
              </span>
            </h1>

            <p className="mt-6 max-w-[62ch] text-lg text-muted-foreground">{t.description}</p>

            <div className="mt-10 flex flex-col items-start gap-3 sm:flex-row sm:items-center sm:gap-5">
              <a
                href="#sap-ra-mat"
                data-testid="primary-cta"
                aria-describedby="primary-cta-note"
                className="inline-flex min-h-11 items-center gap-2 rounded-control bg-primary px-5 py-3 text-base font-semibold text-primary-foreground transition-[opacity,transform] duration-200 ease-standard hover:opacity-90 active:translate-y-px"
              >
                {t.primaryCta}
                <ArrowRightIcon size={20} aria-hidden="true" />
              </a>
              <p id="primary-cta-note" className="max-w-[40ch] text-sm text-muted-foreground">
                {t.primaryCtaNote}
              </p>
            </div>
          </section>

          <aside
            id="sap-ra-mat"
            aria-labelledby="roadmap-title"
            className="scroll-mt-8 self-start rounded-card border border-border bg-surface p-6 sm:p-8 lg:col-span-5 lg:mt-16"
          >
            <h2 id="roadmap-title" className="text-xl font-semibold text-foreground">
              {t.roadmap.title}
            </h2>
            <p className="mt-2 text-sm text-muted-foreground">{t.roadmap.intro}</p>

            <ol className="mt-6 divide-y divide-border border-t border-border">
              {t.roadmap.items.map((item, index) => (
                <li key={item.title} className="grid grid-cols-[2.5rem_1fr] gap-x-2 py-5">
                  <span aria-hidden="true" className="font-serif text-lg text-primary tabular-nums">
                    {String(index + 1).padStart(2, '0')}
                  </span>
                  <div>
                    <h3 className="font-sans text-base font-semibold tracking-normal text-foreground">
                      {item.title}
                    </h3>
                    <p className="mt-1 text-sm text-muted-foreground">{item.body}</p>
                  </div>
                </li>
              ))}
            </ol>

            <p className="mt-2 inline-flex items-center gap-2 rounded-control bg-primary-soft px-3 py-2 text-xs font-medium text-foreground">
              <CpuIcon size={20} aria-hidden="true" className="text-primary" />
              {t.roadmap.localNote}
            </p>
          </aside>
        </div>
      </main>

      <footer className="border-t border-border">
        <div className="mx-auto max-w-6xl px-4 py-6 text-sm text-muted-foreground sm:px-6 lg:px-8">
          {strings.app.footer}
        </div>
      </footer>
    </div>
  )
}
