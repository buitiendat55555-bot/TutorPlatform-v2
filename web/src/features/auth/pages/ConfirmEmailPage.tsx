import { zodResolver } from '@hookform/resolvers/zod'
import { CheckCircleIcon, WarningCircleIcon } from '@phosphor-icons/react'
import { useMutation } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { Link, useSearchParams } from 'react-router'

import { api } from '@/api/client'
import { getErrorMessage, isApiError } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { Button } from '@/components/ui/button'
import { strings } from '@/lib/i18n/vi'

import { AuthHeading, AuthLayout, FormAlert } from '../components/AuthLayout'
import { PasswordInput } from '../components/PasswordInput'
import { confirmEmailSchema, type ConfirmEmailValues } from '../schemas'

const t = strings.auth.confirm
const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

function InvalidLink() {
  return (
    <AuthLayout>
      <WarningCircleIcon size={40} aria-hidden="true" className="text-danger" />
      <div className="mt-6">
        <AuthHeading title={t.invalidLinkTitle} description={t.invalidLinkBody} />
      </div>
      <div className="mt-8 flex flex-col gap-3 sm:flex-row">
        <Button asChild>
          <Link to="/dang-nhap">{t.goLogin}</Link>
        </Button>
        <Button asChild variant="secondary">
          <Link to="/quen-mat-khau">{t.forgot}</Link>
        </Button>
      </div>
    </AuthLayout>
  )
}

/**
 * `/confirm-email?userId=&token=` (đường dẫn cố định trong email của backend). Hỏi lại mật khẩu
 * khi xác nhận để chống chiếm tài khoản trước (ADR 0002 mục 4).
 */
export function ConfirmEmailPage() {
  const [params] = useSearchParams()
  const userId = params.get('userId') ?? ''
  const token = params.get('token') ?? ''

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<ConfirmEmailValues>({
    resolver: zodResolver(confirmEmailSchema),
    defaultValues: { password: '' },
  })

  const confirm = useMutation({
    meta: { silent: true },
    mutationFn: async (values: ConfirmEmailValues) => {
      await api.POST('/api/auth/confirm-email', {
        body: { userId, token, password: values.password },
      })
    },
  })

  if (!UUID.test(userId) || !token) return <InvalidLink />
  if (isApiError(confirm.error) && confirm.error.code === 'auth.invalid_token') {
    return <InvalidLink />
  }

  if (confirm.isSuccess) {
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

  return (
    <AuthLayout>
      <AuthHeading title={t.title} description={t.description} />
      <form
        noValidate
        onSubmit={handleSubmit((values) => confirm.mutate(values))}
        className="mt-8 flex flex-col gap-5"
      >
        {confirm.isError && <FormAlert>{getErrorMessage(confirm.error)}</FormAlert>}
        <FormField label={strings.auth.fields.password} error={errors.password?.message}>
          <PasswordInput autoComplete="current-password" {...register('password')} />
        </FormField>
        <Button type="submit" className="w-full" disabled={confirm.isPending}>
          {confirm.isPending ? t.submitting : t.submit}
        </Button>
      </form>
    </AuthLayout>
  )
}
