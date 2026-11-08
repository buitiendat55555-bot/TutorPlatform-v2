import { zodResolver } from '@hookform/resolvers/zod'
import { EnvelopeSimpleIcon } from '@phosphor-icons/react'
import { useMutation } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router'

import { api } from '@/api/client'
import { getErrorMessage } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { format, strings } from '@/lib/i18n/vi'

import { AuthHeading, AuthLayout, FormAlert } from '../components/AuthLayout'
import { forgotPasswordSchema, type ForgotPasswordValues } from '../schemas'

const t = strings.auth.forgot

/** `/quen-mat-khau`: API luôn trả 202 (không lộ email đã đăng ký hay chưa). */
export function ForgotPasswordPage() {
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<ForgotPasswordValues>({
    resolver: zodResolver(forgotPasswordSchema),
    defaultValues: { email: '' },
  })

  const send = useMutation({
    meta: { silent: true },
    mutationFn: async (values: ForgotPasswordValues) => {
      await api.POST('/api/auth/forgot-password', { body: values })
      return values.email
    },
  })

  if (send.isSuccess) {
    return (
      <AuthLayout>
        <EnvelopeSimpleIcon size={40} aria-hidden="true" className="text-primary" />
        <div className="mt-6" role="status" aria-live="polite">
          <AuthHeading title={t.sentTitle} description={format(t.sentBody, { email: send.data })} />
        </div>
        <Button asChild variant="secondary" className="mt-8 w-full">
          <Link to="/dang-nhap">{t.backToLogin}</Link>
        </Button>
      </AuthLayout>
    )
  }

  return (
    <AuthLayout>
      <AuthHeading title={t.title} description={t.description} />
      <form
        noValidate
        onSubmit={handleSubmit((values) => send.mutate(values))}
        className="mt-8 flex flex-col gap-5"
      >
        {send.isError && <FormAlert>{getErrorMessage(send.error)}</FormAlert>}
        <FormField label={strings.auth.fields.email} error={errors.email?.message}>
          <Input
            type="email"
            autoComplete="email"
            placeholder={strings.auth.fields.emailPlaceholder}
            {...register('email')}
          />
        </FormField>
        <Button type="submit" className="w-full" disabled={send.isPending}>
          {send.isPending ? t.submitting : t.submit}
        </Button>
      </form>
      <Button asChild variant="link" className="mt-6">
        <Link to="/dang-nhap">{t.backToLogin}</Link>
      </Button>
    </AuthLayout>
  )
}
