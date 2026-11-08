import { Outlet } from 'react-router'

import { MAIN_ID } from '@/app/layouts/SkipLink'

/** Khung toàn màn hình không shell (phòng học). */
export function FullscreenLayout() {
  return (
    <main id={MAIN_ID} className="min-h-dvh bg-background">
      <Outlet />
    </main>
  )
}
