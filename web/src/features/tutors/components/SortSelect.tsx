import { useId } from 'react'

import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { SORTS, type TutorSort } from '../searchParams'

const t = strings.public.search

export function SortSelect({
  value,
  onChange,
  className,
}: {
  value: TutorSort
  onChange: (sort: TutorSort) => void
  className?: string
}) {
  const id = useId()
  return (
    <div className={cn('flex items-center gap-2', className)}>
      <Label
        htmlFor={id}
        className="shrink-0 text-sm font-normal text-muted-foreground max-sm:sr-only"
      >
        {t.sort}
      </Label>
      <NativeSelect
        id={id}
        value={value}
        onChange={(e) => onChange(e.target.value as TutorSort)}
        className="min-w-0 flex-1 sm:w-52"
      >
        {SORTS.map((s) => (
          <option key={s} value={s}>
            {t.sorts[s]}
          </option>
        ))}
      </NativeSelect>
    </div>
  )
}
