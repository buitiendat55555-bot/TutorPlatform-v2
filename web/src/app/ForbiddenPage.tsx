import { Link } from 'react-router'

import { StatusPage } from '@/app/StatusPage'
import { Button } from '@/components/ui/button'
import { strings } from '@/lib/i18n/vi'

const t = strings.common.forbidden

export function ForbiddenPage() {
  return (
    <StatusPage
      eyebrow={t.eyebrow}
      title={t.title}
      body={t.body}
      actions={
        <Button asChild>
          <Link to="/">{strings.common.actions.goHome}</Link>
        </Button>
      }
    />
  )
}
