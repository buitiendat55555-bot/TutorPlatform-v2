import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { useNavigate } from 'react-router'

import { getErrorMessage } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { NativeSelect } from '@/components/ui/native-select'
import { Skeleton } from '@/components/ui/skeleton'
import { format, strings } from '@/lib/i18n/vi'

import type { Difficulty } from '../api'
import { useDocuments, useGenerateFlashcards, useGenerateQuiz } from '../queries'
import { generateSchema, type GenerateValues } from '../schemas'

const g = strings.ai.study.generate

/**
 * Tạo quiz/flashcard (thiết kế §2.4): nguồn là tài liệu đã sẵn sàng (hoặc tài liệu của buổi học
 * khi mở từ tab buổi), chủ đề tuỳ chọn, số câu, độ khó. Đang sinh: skeleton đúng hình + "Huỷ"
 * (ngắt kết nối ⇒ server dừng sinh).
 */
export function GenerateDialog({
  kind,
  open,
  onOpenChange,
  bookingId,
  initialTopic = '',
}: {
  kind: 'Quiz' | 'Flashcards'
  open: boolean
  onOpenChange: (open: boolean) => void
  bookingId?: string
  initialTopic?: string
}) {
  const navigate = useNavigate()
  const documents = useDocuments(bookingId)
  const quiz = useGenerateQuiz()
  const flash = useGenerateFlashcards()
  const mutation = kind === 'Quiz' ? quiz : flash
  // Huỷ = ngắt kết nối (server dừng sinh). Giữ trong state, chỉ đọc trong trình xử lý sự kiện.
  const [controller, setController] = useState<AbortController | null>(null)
  const ready = (documents.data?.items ?? []).filter((d) => d.status === 'Ready')
  const counts = kind === 'Quiz' ? [5, 6, 7, 8, 9, 10] : [5, 10, 15, 20]

  const form = useForm<GenerateValues>({
    resolver: zodResolver(generateSchema),
    defaultValues: {
      documentIds: [],
      topic: initialTopic.slice(0, 200),
      count: kind === 'Quiz' ? 5 : 10,
      difficulty: 'Medium',
    },
  })
  const count = useWatch({ control: form.control, name: 'count' })

  const submit = form.handleSubmit((values) => {
    if (!bookingId && values.documentIds.length === 0 && !values.topic) {
      form.setError('topic', { message: g.needSource })
      return
    }
    const next = new AbortController()
    setController(next)
    mutation.mutate(
      {
        input: {
          documentIds: values.documentIds,
          bookingId,
          topic: values.topic,
          count: values.count,
          difficulty: values.difficulty as Difficulty,
        },
        signal: next.signal,
      },
      {
        onSuccess: (item) => {
          onOpenChange(false)
          void navigate(`/tro-giang/on-tap/${item.id}`)
        },
      },
    )
  })

  function cancel() {
    controller?.abort()
    mutation.reset()
  }

  const working = mutation.isPending

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (!next) cancel()
        onOpenChange(next)
      }}
    >
      <DialogContent size="lg">
        <form className="flex flex-col gap-5" onSubmit={submit} noValidate>
          <DialogHeader>
            <DialogTitle>{kind === 'Quiz' ? g.quizTitle : g.flashTitle}</DialogTitle>
            <DialogDescription>{bookingId ? g.fromBooking : g.sourcesHint}</DialogDescription>
          </DialogHeader>

          {working ? (
            <div role="status" className="flex flex-col gap-3">
              <Skeleton className="h-6 w-4/5" />
              {[0, 1, 2, 3].map((i) => (
                <Skeleton key={i} className="h-12 w-full" />
              ))}
              <p className="text-sm text-muted-foreground">
                {format(kind === 'Quiz' ? g.working : g.workingCards, { count })}
              </p>
            </div>
          ) : (
            <>
              {!bookingId && (
                <fieldset className="flex flex-col gap-2">
                  <legend className="mb-1 text-sm font-medium text-foreground">{g.sources}</legend>
                  {ready.length === 0 ? (
                    <p className="text-sm text-muted-foreground">{strings.ai.composer.docsEmpty}</p>
                  ) : (
                    <Controller
                      control={form.control}
                      name="documentIds"
                      render={({ field }) => (
                        <ul className="flex max-h-48 flex-col gap-2 overflow-y-auto">
                          {ready.map((d) => (
                            <li key={d.id} className="flex items-start gap-2">
                              <Checkbox
                                id={`gen-${d.id}`}
                                checked={field.value.includes(d.id)}
                                onCheckedChange={(on) =>
                                  field.onChange(
                                    on
                                      ? [...field.value, d.id]
                                      : field.value.filter((x) => x !== d.id),
                                  )
                                }
                              />
                              <label
                                htmlFor={`gen-${d.id}`}
                                className="text-sm break-words text-foreground"
                              >
                                {d.title}
                              </label>
                            </li>
                          ))}
                        </ul>
                      )}
                    />
                  )}
                </fieldset>
              )}
              <FormField label={g.topic} error={form.formState.errors.topic?.message}>
                <Input
                  maxLength={200}
                  placeholder={g.topicPlaceholder}
                  {...form.register('topic')}
                />
              </FormField>
              <div className="grid gap-4 sm:grid-cols-2">
                <FormField label={kind === 'Quiz' ? g.count : g.cards}>
                  <NativeSelect {...form.register('count', { valueAsNumber: true })}>
                    {counts.map((c) => (
                      <option key={c} value={c}>
                        {c}
                      </option>
                    ))}
                  </NativeSelect>
                </FormField>
                {kind === 'Quiz' && (
                  <FormField label={g.difficulty}>
                    <NativeSelect {...form.register('difficulty')}>
                      {(['Easy', 'Medium', 'Hard'] as const).map((d) => (
                        <option key={d} value={d}>
                          {g.difficulties[d]}
                        </option>
                      ))}
                    </NativeSelect>
                  </FormField>
                )}
              </div>
            </>
          )}

          {mutation.isError && <InlineAlert>{getErrorMessage(mutation.error)}</InlineAlert>}

          <DialogFooter>
            {working ? (
              <Button type="button" variant="secondary" onClick={cancel}>
                {g.cancel}
              </Button>
            ) : (
              <>
                <Button type="button" variant="secondary" onClick={() => onOpenChange(false)}>
                  {strings.common.actions.cancel}
                </Button>
                <Button type="submit">{g.submit}</Button>
              </>
            )}
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
