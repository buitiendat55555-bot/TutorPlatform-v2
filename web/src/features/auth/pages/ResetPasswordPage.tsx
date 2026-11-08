import { zodResolver } from '@hookform/resolvers/zod'
import { CheckCircleIcon, WarningCircleIcon } from '@phosphor-icons/react'
import { useMutation } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { Link, useSearchParams } from 'react-router'

import { api } from '@/api/client'
import { getErrorMessage, isApiError } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { Button } from '@/components/ui/button'
import { applyServerErrors } from '@/lib/forms'
import { strings } from '@/lib/i18n/vi'

import { AuthHeading, AuthLayout, FormAlert } from '../components/AuthLayout'
import { PasswordInput } from '../components/PasswordInput'
import { resetPasswordSchema, type ResetPasswordValues } from '../schemas'

const t = strings.auth.reset
const c = strings.auth.confirm
const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/** `/reset-password?userId=&token=` (đường dẫn cố định trong email của backend). */
export function ResetPasswordPage() {
  const [params] = useSearchParams()
  const userId = params.get('userId') ?? ''
  const token = params.get('token') ?? ''

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<ResetPasswordValues>({
    resolver: zodResolver(resetPasswordSchema),
    defaultValues: { newPassword: '', confirmPassword: '' },
  })

  const reset = useMutation({
    meta: { silent: true },
    mutationFn: async (values: ResetPasswordValues) => {
      await api.POST('/api/auth/reset-password', {
        body: { userId, token, newPassword: values.newPassword },
      })
    },
    onError: (error) => applyServerErrors(error, setError, ['newPassword']),
  })

  const invalid =
    !UUID.test(userId) ||
    !token ||
    (isApiError(reset.error) && reset.error.code === 'auth.invalid_token')

  if (invalid) {
    return (
      <AuthLayout>
        <WarningCircleIcon size={40} aria-hidden="true" className="text-danger" />
        <div className="mt-6">
          <AuthHeading title={c.invalidLinkTitle} description={c.invalidLinkBody} />
        </div>
        <Button asChild className="mt-8">
          <Link to="/quen-mat-khau">{c.forgot}</Link>
        </Button>
      </AuthLayout>
    )
  }

  if (reset.isSuccess) {
    return (
      <AuthLayout>
        <CheckCircleIcon size={40} aria-hidden="true" className="text-success" />
        <div className="mt-6" role="status" aria-live="polite">
          <AuthHeading title={t.successTitle} description={t.successBody} />
        </div>
        <Button asChild className="mt-8 w-full">
          <Link to="/dang-nhap">{t.goLogin}</Link>
        </Button>
      </AuthLayout>
    )
  }

  const f = strings.auth.fields
  return (
    <AuthLayout>
      <AuthHeading title={t.title} description={t.description} />
      <form
        noValidate
        onSubmit={handleSubmit((values) => reset.mutate(values))}
        className="mt-8 flex flex-col gap-5"
      >
        {reset.isError && !(isApiError(reset.error) && reset.error.errors) && (
          <FormAlert>{getErrorMessage(reset.error)}</FormAlert>
        )}
        <FormField label={f.newPassword} error={errors.newPassword?.message} hint={f.passwordHint}>
          <PasswordInput autoComplete="new-password" {...register('newPassword')} />
        </FormField>
        <FormField label={f.confirmPassword} error={errors.confirmPassword?.message}>
          <PasswordInput autoComplete="new-password" {...register('confirmPassword')} />
        </FormField>
        <Button type="submit" className="w-full" disabled={reset.isPending}>
          {reset.isPending ? t.submitting : t.submit}
        </Button>
      </form>
    </AuthLayout>
  )
}
