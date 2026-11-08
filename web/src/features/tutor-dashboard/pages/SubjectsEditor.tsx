import { PlusIcon, XIcon } from '@phosphor-icons/react'
import { useId, useState } from 'react'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { ErrorState } from '@/components/ErrorState'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { Skeleton } from '@/components/ui/skeleton'
import { useGradeLevels, useSubjects } from '@/features/catalog/queries'
import { format, strings } from '@/lib/i18n/vi'

import { useSetSubjects, type MyTutorProfile } from '../queries'

const t = strings.tutor.subjects
const MAX = 20

interface Pair {
  subjectId: string
  gradeLevelId: string
}

const same = (a: Pair, b: Pair) => a.subjectId === b.subjectId && a.gradeLevelId === b.gradeLevelId

/** Môn – cấp học dạy (`PUT /api/tutors/me/subjects` thay toàn bộ, 1–20 cặp). */
export function SubjectsEditor({ profile }: { profile: MyTutorProfile }) {
  const id = useId()
  const subjects = useSubjects()
  const grades = useGradeLevels()
  const save = useSetSubjects()
  const initial = profile.subjects.map((s) => ({
    subjectId: s.subjectId,
    gradeLevelId: s.gradeLevelId,
  }))
  const [items, setItems] = useState<Pair[]>(initial)
  const [subjectId, setSubjectId] = useState('')
  const [gradeLevelId, setGradeLevelId] = useState('')
  const [message, setMessage] = useState<string | null>(null)

  if (subjects.isPending || grades.isPending) {
    return (
      <div role="status" className="flex flex-col gap-3">
        <span className="sr-only">{strings.common.states.loading}</span>
        <Skeleton className="h-10 w-full max-w-xl" />
        <Skeleton className="h-24 w-full max-w-xl" />
      </div>
    )
  }
  if (subjects.isError || grades.isError) {
    return (
      <ErrorState
        error={subjects.error ?? grades.error}
        title={t.loadError}
        onRetry={() => {
          void subjects.refetch()
          void grades.refetch()
        }}
      />
    )
  }

  const subjectName = (sid: string) => subjects.data.find((s) => s.id === sid)?.name ?? '—'
  const gradeName = (gid: string) => grades.data.find((g) => g.id === gid)?.name ?? '—'
  const dirty =
    items.length !== initial.length || items.some((p) => !initial.some((q) => same(p, q)))

  const add = () => {
    if (!subjectId || !gradeLevelId) return setMessage(t.pickBoth)
    const pair = { subjectId, gradeLevelId }
    if (items.some((p) => same(p, pair))) return setMessage(t.duplicate)
    if (items.length >= MAX) return setMessage(t.max)
    setItems([...items, pair])
    setGradeLevelId('')
    setMessage(null)
  }

  const submit = () => {
    if (items.length === 0) return setMessage(t.atLeastOne)
    setMessage(null)
    save.mutate(items, { onSuccess: () => toast.success(t.saved) })
  }

  return (
    <section aria-labelledby={`${id}-title`} className="flex max-w-2xl flex-col gap-5">
      <div>
        <h2
          id={`${id}-title`}
          className="font-sans text-base font-semibold tracking-normal text-foreground"
        >
          {t.title}
        </h2>
        <p className="mt-1 text-sm text-muted-foreground">{t.description}</p>
      </div>

      {save.isError && <InlineAlert>{getErrorMessage(save.error)}</InlineAlert>}

      <div className="grid gap-3 sm:grid-cols-[1fr_1fr_auto] sm:items-end">
        <div className="flex flex-col gap-2">
          <Label htmlFor={`${id}-subject`}>{t.subject}</Label>
          <NativeSelect
            id={`${id}-subject`}
            value={subjectId}
            onChange={(e) => setSubjectId(e.target.value)}
          >
            <option value="">{t.choose}</option>
            {subjects.data.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name}
              </option>
            ))}
          </NativeSelect>
        </div>
        <div className="flex flex-col gap-2">
          <Label htmlFor={`${id}-grade`}>{t.grade}</Label>
          <NativeSelect
            id={`${id}-grade`}
            value={gradeLevelId}
            onChange={(e) => setGradeLevelId(e.target.value)}
          >
            <option value="">{t.choose}</option>
            {grades.data.map((g) => (
              <option key={g.id} value={g.id}>
                {g.name}
              </option>
            ))}
          </NativeSelect>
        </div>
        <Button type="button" variant="secondary" onClick={add}>
          <PlusIcon aria-hidden="true" />
          {t.add}
        </Button>
      </div>
      {message && (
        <p role="alert" className="text-sm text-danger">
          {message}
        </p>
      )}

      {items.length === 0 ? (
        <p className="rounded-card border border-dashed border-border p-4 text-sm text-muted-foreground">
          {t.empty}
        </p>
      ) : (
        <ul className="flex flex-wrap gap-2">
          {items.map((p) => {
            const name = `${subjectName(p.subjectId)} · ${gradeName(p.gradeLevelId)}`
            return (
              <li
                key={`${p.subjectId}:${p.gradeLevelId}`}
                className="inline-flex items-center gap-1 rounded-control border border-border bg-surface py-1 pr-1 pl-3 text-sm text-foreground"
              >
                {name}
                <button
                  type="button"
                  aria-label={format(t.remove, { name })}
                  onClick={() => setItems(items.filter((q) => !same(p, q)))}
                  className="inline-flex size-9 items-center justify-center rounded-control text-muted-foreground transition-colors hover:bg-accent hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:size-7"
                >
                  <XIcon size={14} aria-hidden="true" />
                </button>
              </li>
            )
          })}
        </ul>
      )}

      <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
        <Button
          type="button"
          onClick={submit}
          disabled={!dirty || save.isPending}
          className="w-full sm:w-auto"
        >
          {save.isPending ? t.saving : t.save}
        </Button>
        {dirty && <span className="text-sm text-muted-foreground">{t.unsaved}</span>}
      </div>
    </section>
  )
}
