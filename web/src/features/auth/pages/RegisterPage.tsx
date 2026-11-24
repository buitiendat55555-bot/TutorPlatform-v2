import { zodResolver } from '@hookform/resolvers/zod'
import { EnvelopeSimpleIcon } from '@phosphor-icons/react'
import { useMutation } from '@tanstack/react-query'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { Link, Navigate, useSearchParams } from 'react-router'

import { api } from '@/api/client'
import { getErrorMessage, isApiError } from '@/api/problem'
import { HOME_BY_ROLE } from '@/app/navigation'
import { FormField } from '@/components/FormField'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group'
import { cn } from '@/lib/cn'
import { applyServerErrors } from '@/lib/forms'
import { format, strings } from '@/lib/i18n/vi'

import { AuthHeading, AuthLayout, FormAlert } from '../components/AuthLayout'
import { PasswordInput } from '../components/PasswordInput'
import { GoogleSignInButton } from '../components/GoogleSignInButton'
import { safeNext } from '../safeNext'
import { registerSchema, type RegisterValues } from '../schemas'
import { useAuthState } from '../useAuth'

const t = strings.auth.register
const f = strings.auth.fields

const ROLE_OPTIONS = [
  { value: 'Student', title: t.roleStudent, body: t.roleStudentBody },
  { value: 'Tutor', title: t.roleTutor, body: t.roleTutorBody },
] as const

/** Tài khoản đã được kích hoạt ngay (máy chủ chưa gửi email xác nhận): chỉ cần đăng nhập. */
function AccountReady({ email, next }: { email: string; next?: string }) {
  return (
    <AuthLayout>
      <div role="status" aria-live="polite">
        <AuthHeading title={t.readyTitle} description={format(t.readyBody, { email })} />
      </div>
      <div className="mt-8">
        <Button asChild>
          <Link to={next ? `/dang-nhap?next=${encodeURIComponent(next)}` : '/dang-nhap'}>
            {t.login}
          </Link>
        </Button>
      </div>
    </AuthLayout>
  )
}

/** Màn "Kiểm tra email" sau khi đăng ký (tài khoản chưa xác nhận thì chưa đăng nhập được). */
function CheckEmail({ email }: { email: string }) {
  const resend = useMutation({
    meta: { silent: true },
    mutationFn: async () => {
      await api.POST('/api/auth/resend-confirmation', { body: { email } })
    },
  })
  return (
    <AuthLayout>
      <EnvelopeSimpleIcon size={40} aria-hidden="true" className="text-primary" />
      <div className="mt-6" role="status" aria-live="polite">
        <AuthHeading title={t.checkEmailTitle} description={format(t.checkEmailBody, { email })} />
      </div>
      <p className="mt-4 text-sm text-muted-foreground">{t.checkEmailNote}</p>
      <div className="mt-8 flex flex-col gap-3">
        {resend.isSuccess ? (
          <p className="text-sm text-success">{strings.auth.login.resendSent}</p>
        ) : (
          <Button variant="secondary" disabled={resend.isPending} onClick={() => resend.mutate()}>
            {t.resend}
          </Button>
        )}
        {resend.isError && <p className="text-sm text-danger">{getErrorMessage(resend.error)}</p>}
        <Button asChild variant="link" className="self-start">
          <Link to="/dang-nhap">{t.backToLogin}</Link>
        </Button>
      </div>
    </AuthLayout>
  )
}

export function RegisterPage() {
  const { status, activeRole } = useAuthState()
  const [params] = useSearchParams()
  const next = safeNext(params.get('next'))

  const {
    register,
    control,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<RegisterValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: {
      role: params.get('vai-tro') === 'gia-su' ? 'Tutor' : 'Student',
      fullName: '',
      email: '',
      password: '',
    },
  })

  const role = useWatch({ control, name: 'role' })

  const signUp = useMutation({
    meta: { silent: true },
    mutationFn: async (values: RegisterValues) =>
      (await api.POST('/api/auth/register', { body: values })).data!,
    onError: (error) => {
      if (isApiError(error) && error.code === 'auth.email_taken') {
        setError('email', { message: getErrorMessage(error) }, { shouldFocus: true })
        return
      }
      applyServerErrors(error, setError, ['fullName', 'email', 'password', 'role'])
    },
  })

  if (signUp.isSuccess) {
    return signUp.data.emailConfirmed ? (
      <AccountReady email={signUp.data.email} next={next ?? undefined} />
    ) : (
      <CheckEmail email={signUp.data.email} />
    )
  }
  if (status === 'authenticated') {
    return <Navigate to={next ?? (activeRole ? HOME_BY_ROLE[activeRole] : '/')} replace />
  }

  const fieldError =
    isApiError(signUp.error) && (signUp.error.code === 'auth.email_taken' || signUp.error.errors)
  const showAlert = signUp.isError && !fieldError

  return (
    <AuthLayout>
      <AuthHeading title={t.title} description={t.description} />

      <form
        noValidate
        onSubmit={handleSubmit((values) => signUp.mutate(values))}
        className="mt-8 flex flex-col gap-5"
      >
        {showAlert && <FormAlert>{getErrorMessage(signUp.error)}</FormAlert>}

        <fieldset>
          <legend className="mb-3 text-sm font-medium text-foreground">{t.roleLegend}</legend>
          <Controller
            control={control}
            name="role"
            render={({ field }) => (
              <RadioGroup
                value={field.value}
                onValueChange={field.onChange}
                className="grid gap-3 sm:grid-cols-2"
              >
                {ROLE_OPTIONS.map((opt) => {
                  const checked = field.value === opt.value
                  const id = `role-${opt.value}`
                  return (
                    <label
                      key={opt.value}
                      htmlFor={id}
                      className={cn(
                        'flex cursor-pointer gap-3 rounded-card border bg-surface p-4 transition-colors',
                        checked
                          ? 'border-2 border-primary bg-primary-soft p-[15px]'
                          : 'border-border hover:border-primary',
                      )}
                    >
                      <RadioGroupItem id={id} value={opt.value} className="mt-0.5" />
                      <span>
                        <span className="block text-sm font-semibold text-foreground">
                          {opt.title}
                        </span>
                        <span className="mt-1 block text-sm text-foreground/75">{opt.body}</span>
                      </span>
                    </label>
                  )
                })}
              </RadioGroup>
            )}
          />
        </fieldset>

        <FormField label={f.fullName} error={errors.fullName?.message}>
          <Input
            autoComplete="name"
            placeholder={f.fullNamePlaceholder}
            {...register('fullName')}
          />
        </FormField>

        <FormField label={f.email} error={errors.email?.message}>
          <Input
            type="email"
            autoComplete="email"
            placeholder={f.emailPlaceholder}
            {...register('email')}
          />
        </FormField>

        <FormField label={f.password} error={errors.password?.message} hint={f.passwordHint}>
          <PasswordInput autoComplete="new-password" {...register('password')} />
        </FormField>

        <Button type="submit" className="w-full" disabled={signUp.isPending}>
          {signUp.isPending ? t.submitting : t.submit}
        </Button>
        <p className="text-xs text-muted-foreground">
          {t.consent}{' '}
          <Link to="/terms" className="underline underline-offset-2 hover:text-foreground">
            {strings.legal.termsLink}
          </Link>{' '}
          {t.consentAnd}{' '}
          <Link to="/privacy" className="underline underline-offset-2 hover:text-foreground">
            {strings.legal.privacyLink}
          </Link>
          .
        </p>
      </form>

      <GoogleSignInButton role={role} next={next} />

      <p className="mt-8 text-sm text-muted-foreground">
        {t.hasAccount}{' '}
        <Link
          to={next ? `/dang-nhap?next=${encodeURIComponent(next)}` : '/dang-nhap'}
          className="font-medium text-primary underline-offset-4 hover:underline"
        >
          {t.login}
        </Link>
      </p>
    </AuthLayout>
  )
}
