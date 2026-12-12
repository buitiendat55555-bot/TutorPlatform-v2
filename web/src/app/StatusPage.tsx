import type { ReactNode } from 'react'

interface StatusPageProps {
  eyebrow: string
  title: string
  body: string
  actions: ReactNode
}

/** Bố cục chung cho trang 404/403/lỗi: căn trái, cột hẹp, gạch eyebrow `highlight`. */
export function StatusPage({ eyebrow, title, body, actions }: StatusPageProps) {
  return (
    <section className="mx-auto w-full max-w-6xl px-4 py-16 sm:px-6 md:py-24 lg:px-8">
      <div className="max-w-xl">
        <p className="flex items-center gap-3 text-sm font-medium text-muted-foreground">
          <span aria-hidden="true" className="h-px w-8 bg-highlight" />
          {eyebrow}
        </p>
        <h1 className="mt-5 text-3xl font-extrabold text-foreground">{title}</h1>
        <p className="mt-4 text-lg text-muted-foreground">{body}</p>
        <div className="mt-8 flex flex-col gap-3 sm:flex-row">{actions}</div>
      </div>
    </section>
  )
}
