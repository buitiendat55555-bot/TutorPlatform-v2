import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect, useState } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { ErrorState } from '@/components/ErrorState'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { Textarea } from '@/components/ui/textarea'
import { formatNumber } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import {
  useAdminBlogPost,
  useCreateBlogPost,
  useUpdateBlogPost,
  type AdminBlogPost,
} from '../queries'
import {
  LIMITS,
  SERVER_ERROR_FIELD,
  blogFormSchema,
  defaultFormValues,
  fieldErrorsFrom,
  toBlogRequest,
  type BlogFormValues,
} from '../schemas'
import { SafeMarkdown } from './SafeMarkdown'

const t = strings.blog.admin.form

interface BlogPostFormDialogProps {
  /** `null` ⇒ viết bài mới; có id ⇒ tải bài đầy đủ rồi sửa. */
  postId: string | null
  open: boolean
  onOpenChange: (open: boolean) => void
}

function Counter({ value, max }: { value: string; max: number }) {
  return (
    <span className="text-xs text-muted-foreground tabular-nums">
      {format(t.counter, { count: formatNumber(value.length), max: formatNumber(max) })}
    </span>
  )
}

/**
 * Viết/sửa bài blog (quản trị). Nội dung Markdown có tab "Xem trước" render bằng
 * {@link SafeMarkdown} (không HTML thô). Lỗi server gắn đúng trường (mã `blog.*` hoặc
 * `validation_failed` theo trường `body.*`).
 */
export function BlogPostFormDialog({ postId, open, onOpenChange }: BlogPostFormDialogProps) {
  const editing = postId !== null
  const loaded = useAdminBlogPost(open ? postId : null)
  const create = useCreateBlogPost()
  const update = useUpdateBlogPost()
  const mutation = editing ? update : create
  const [tab, setTab] = useState('write')
  const form = useForm<BlogFormValues>({
    resolver: zodResolver(blogFormSchema),
    defaultValues: defaultFormValues(),
  })
  const {
    register,
    handleSubmit,
    reset,
    setError,
    control,
    formState: { errors },
  } = form
  const [title, summary, body] = useWatch({ control, name: ['title', 'summary', 'bodyMarkdown'] })

  useEffect(() => {
    if (!open) return
    if (!editing) reset(defaultFormValues())
    else if (loaded.data) reset(defaultFormValues(loaded.data))
  }, [open, editing, loaded.data, reset])

  const change = (next: boolean) => {
    if (!next) {
      setTab('write')
      create.reset()
      update.reset()
    }
    onOpenChange(next)
  }

  const submit = handleSubmit((values) => {
    const request = toBlogRequest(values)
    const onError = (error: unknown) => {
      if (isApiError(error) && error.code && SERVER_ERROR_FIELD[error.code]) {
        const field = SERVER_ERROR_FIELD[error.code]!
        if (field === 'bodyMarkdown') setTab('write')
        setError(field, { type: 'server', message: getErrorMessage(error) }, { shouldFocus: true })
        return
      }
      fieldErrorsFrom(error).forEach(([field, message], i) => {
        if (field === 'bodyMarkdown') setTab('write')
        setError(field, { type: 'server', message }, { shouldFocus: i === 0 })
      })
    }
    const onSuccess = (p: AdminBlogPost) => {
      toast.success(format(editing ? t.saved : t.created, { title: p.title }))
      change(false)
    }
    if (editing) update.mutate({ id: postId, body: request }, { onSuccess, onError })
    else create.mutate(request, { onSuccess, onError })
  })

  const err = mutation.error
  const fieldHandled =
    isApiError(err) &&
    ((err.code !== undefined && SERVER_ERROR_FIELD[err.code] !== undefined) ||
      fieldErrorsFrom(err).length > 0)

  let content
  if (editing && loaded.isPending)
    content = (
      <div role="status" aria-label={t.loading} className="grid gap-4">
        <Skeleton className="h-10 w-full" />
        <Skeleton className="h-10 w-2/3" />
        <Skeleton className="h-24 w-full" />
        <Skeleton className="h-64 w-full" />
      </div>
    )
  else if (editing && loaded.isError)
    content = (
      <ErrorState error={loaded.error} title={t.loadError} onRetry={() => loaded.refetch()} />
    )
  else
    content = (
      <>
        {mutation.isError && !fieldHandled && <InlineAlert>{getErrorMessage(err)}</InlineAlert>}
        <FormField
          label={t.titleField}
          error={errors.title?.message}
          labelAside={<Counter value={title ?? ''} max={LIMITS.title} />}
        >
          <Input autoComplete="off" maxLength={LIMITS.title} {...register('title')} />
        </FormField>
        <div className="grid gap-4 sm:grid-cols-2">
          <FormField label={t.slug} error={errors.slug?.message} hint={t.slugHint}>
            <Input
              autoComplete="off"
              spellCheck={false}
              maxLength={LIMITS.slugMax}
              className="font-mono text-sm"
              {...register('slug')}
            />
          </FormField>
          <FormField label={t.cover} error={errors.coverImageUrl?.message} hint={t.coverHint}>
            <Input
              type="url"
              inputMode="url"
              autoComplete="off"
              spellCheck={false}
              maxLength={LIMITS.cover}
              {...register('coverImageUrl')}
            />
          </FormField>
        </div>
        <FormField
          label={t.summary}
          error={errors.summary?.message}
          hint={t.summaryHint}
          labelAside={<Counter value={summary ?? ''} max={LIMITS.summary} />}
        >
          <Textarea rows={3} maxLength={LIMITS.summary} {...register('summary')} />
        </FormField>

        <div className="grid gap-2">
          <div className="flex items-center justify-between gap-3">
            <Label htmlFor="blog-body">{t.body}</Label>
            <Counter value={body ?? ''} max={LIMITS.body} />
          </div>
          <Tabs value={tab} onValueChange={setTab} className="gap-3">
            <TabsList>
              <TabsTrigger value="write">{t.write}</TabsTrigger>
              <TabsTrigger value="preview">{t.preview}</TabsTrigger>
            </TabsList>
            <TabsContent value="write" forceMount className="data-[state=inactive]:hidden">
              <Textarea
                id="blog-body"
                rows={14}
                maxLength={LIMITS.body}
                spellCheck={false}
                aria-invalid={errors.bodyMarkdown ? true : undefined}
                aria-describedby={errors.bodyMarkdown ? 'blog-body-error' : 'blog-body-hint'}
                className="min-h-72 font-mono text-sm leading-relaxed"
                {...register('bodyMarkdown')}
              />
            </TabsContent>
            <TabsContent value="preview">
              <div className="max-h-[28rem] min-h-72 overflow-y-auto rounded-control border border-border bg-background px-4 py-2 sm:px-6">
                {body?.trim() ? (
                  <SafeMarkdown className="max-w-[65ch]">{body}</SafeMarkdown>
                ) : (
                  <p className="py-6 text-sm text-muted-foreground">{t.previewEmpty}</p>
                )}
              </div>
            </TabsContent>
          </Tabs>
          {errors.bodyMarkdown ? (
            <p id="blog-body-error" className="text-sm text-danger">
              {errors.bodyMarkdown.message}
            </p>
          ) : (
            <p id="blog-body-hint" className="text-sm text-muted-foreground">
              {t.bodyHint}
            </p>
          )}
        </div>

        <FormField label={t.tags} error={errors.tags?.message} hint={t.tagsHint}>
          <Input autoComplete="off" {...register('tags')} />
        </FormField>

        {!editing && (
          <Controller
            control={control}
            name="publish"
            render={({ field }) => (
              <Label className="flex min-h-11 cursor-pointer items-center gap-3 font-normal">
                <Checkbox
                  checked={field.value}
                  onCheckedChange={(c) => field.onChange(c === true)}
                />
                {t.publishNow}
              </Label>
            )}
          />
        )}
      </>
    )

  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogContent className="max-h-[92dvh] overflow-y-auto sm:max-w-3xl">
        <form noValidate onSubmit={submit} className="grid gap-5">
          <DialogHeader>
            <DialogTitle>{editing ? t.editTitle : t.createTitle}</DialogTitle>
            <DialogDescription>{t.description}</DialogDescription>
          </DialogHeader>
          {content}
          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="secondary">
                {strings.common.actions.cancel}
              </Button>
            </DialogClose>
            <Button type="submit" disabled={mutation.isPending || (editing && !loaded.data)}>
              {mutation.isPending ? t.submitting : editing ? t.submitEdit : t.submitCreate}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
