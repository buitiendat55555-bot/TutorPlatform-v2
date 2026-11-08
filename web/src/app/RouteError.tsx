import { isRouteErrorResponse, useRouteError } from 'react-router'

import { ForbiddenPage } from '@/app/ForbiddenPage'
import { NotFoundPage } from '@/app/NotFoundPage'
import { StatusPage } from '@/app/StatusPage'
import { isApiError } from '@/api/problem'
import { Button } from '@/components/ui/button'
import { strings } from '@/lib/i18n/vi'

const t = strings.common.routeError

/**
 * `ErrorBoundary` của router: bắt lỗi render/loader. 404/403 (từ router hoặc `ApiError`) hiện
 * trang tương ứng; còn lại hiện thông điệp chung — không bao giờ in stack/detail thô.
 */
export function RouteError() {
  const error = useRouteError()
  const status = isRouteErrorResponse(error)
    ? error.status
    : isApiError(error)
      ? error.status
      : undefined

  if (status === 404) return <NotFoundPage />
  if (status === 403) return <ForbiddenPage />

  if (import.meta.env.DEV) console.error(error)

  return (
    <StatusPage
      eyebrow={t.eyebrow}
      title={t.title}
      body={t.body}
      actions={
        <>
          <Button onClick={() => window.location.reload()}>{strings.common.actions.reload}</Button>
          <Button asChild variant="secondary">
            <a href="/">{strings.common.actions.goHome}</a>
          </Button>
        </>
      }
    />
  )
}
