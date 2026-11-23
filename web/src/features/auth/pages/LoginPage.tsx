import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router'

import { api } from '@/api/client'
import { getErrorMessage, isApiError } from '@/api/problem'
import { HOME_BY_ROLE } from '@/app/navigation'
import { FormField } from '@/components/FormField'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { strings } from '@/lib/i18n/vi'

import { authStore } from '../authStore'
import { AuthHeading, AuthLayout, FormAlert } from '../components/AuthLayout'
import { GoogleSignInButton } from '../components/GoogleSignInButton'
import { PasswordInput } from '../components/PasswordInput'
import { safeNext } from '../safeNext'
import { loginSchema, type LoginValues } from '../schemas'
import { useAuth } from '../useAuth'

const t = strings.auth.login
const f = strings.auth.fields

export function LoginPage() {
  const { status, activeRole, signIn } = useAuth()
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const next = safeNext(params.get('next'))

  const form = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '' },
  })
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = form

  const login = useMutation({
    meta: { silent: true },
    mutationFn: async (values: LoginValues) =>
      (await api.POST('/api/auth/login', { body: values })).data!,
    onSuccess: (auth) => {
      signIn(auth)
      const role = authStore.getState().activeRole
      navigate(next ?? (role ? HOME_BY_ROLE[role] : '/'), { replace: true })
    },
  })

  const resend = useMutation({
    meta: { silent: true },
    mutationFn: async (email: string) => {
      await api.POST('/api/auth/resend-confirmation', { body: { email } })
    },
  })

  if (status === 'authenticated' && !login.isPending && !login.isSuccess) {
    return <Navigate to={next ?? (activeRole ? HOME_BY_ROLE[activeRole] : '/')} replace />
  }

  const notConfirmed = isApiError(login.error) && login.error.code === 'auth.email_not_confirmed'

  return (
    <AuthLayout>
      <AuthHeading title={t.title} description={t.description} />

      <form
        noValidate
        onSubmit={handleSubmit((values) => {
          resend.reset()
          login.mutate(values)
        })}
        className="mt-8 flex flex-col gap-5"
      >
        {login.isError && (
          <FormAlert>
            <p>{getErrorMessage(login.error)}</p>
            {notConfirmed && (
              <div className="mt-3">
                {resend.isSuccess ? (
                  <p className="text-success">{t.resendSent}</p>
                ) : (
                  <Button
                    type="button"
                    variant="secondary"
                    size="sm"
                    disabled={resend.isPending}
                    onClick={() => resend.mutate(form.getValues('email').trim())}
                  >
                    {t.resendConfirmation}
                  </Button>
                )}
                {resend.isError && (
                  <p className="mt-2 text-danger">{getErrorMessage(resend.error)}</p>
                )}
              </div>
            )}
          </FormAlert>
        )}

        <FormField label={f.email} error={errors.email?.message}>
          <Input
            type="email"
            autoComplete="email"
            placeholder={f.emailPlaceholder}
            {...register('email')}
          />
        </FormField>

        <FormField
          label={f.password}
          error={errors.password?.message}
          labelAside={
            <Link
              to="/quen-mat-khau"
              className="inline-flex min-h-11 items-center text-sm font-medium text-primary underline-offset-4 hover:underline md:min-h-0"
            >
              {t.forgot}
            </Link>
          }
        >
          <PasswordInput autoComplete="current-password" {...register('password')} />
        </FormField>

        <Button type="submit" className="w-full" disabled={login.isPending}>
          {login.isPending ? t.submitting : t.submit}
        </Button>
      </form>

      <GoogleSignInButton next={next} />

      <p className="mt-8 text-sm text-muted-foreground">
        {t.noAccount}{' '}
        <Link
          to={next ? `/dang-ky?next=${encodeURIComponent(next)}` : '/dang-ky'}
          className="font-medium text-primary underline-offset-4 hover:underline"
        >
          {t.register}
        </Link>
      </p>
    </AuthLayout>
  )
}
