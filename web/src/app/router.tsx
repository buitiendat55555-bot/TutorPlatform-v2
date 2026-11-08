import { createBrowserRouter, type RouteObject } from 'react-router'

import { ComingSoonPage } from '@/app/ComingSoonPage'
import { AppShellRoute } from '@/app/layouts/AppShellRoute'
import { PublicLayout } from '@/app/layouts/PublicLayout'
import { NotFoundPage } from '@/app/NotFoundPage'
import { RouteError } from '@/app/RouteError'
import { RequireAuth } from '@/features/auth'
import { ConfirmEmailPage } from '@/features/auth/pages/ConfirmEmailPage'
import { ForgotPasswordPage } from '@/features/auth/pages/ForgotPasswordPage'
import { LoginPage } from '@/features/auth/pages/LoginPage'
import { RegisterPage } from '@/features/auth/pages/RegisterPage'
import { ResetPasswordPage } from '@/features/auth/pages/ResetPasswordPage'
import { HomePage } from '@/features/home/HomePage'
import { strings } from '@/lib/i18n/vi'

const nav = strings.shell.app.nav

/** Trang chỉ có ở môi trường phát triển (W15). */
const devRoutes: RouteObject[] = import.meta.env.DEV
  ? [
      {
        path: '/_design',
        lazy: async () => ({
          Component: (await import('@/features/design/DesignPage')).DesignPage,
        }),
      },
    ]
  : []

/**
 * Bảng route (thiết kế §2). Mỗi khung có một route con không đường dẫn mang `ErrorBoundary`
 * để lỗi trang vẫn giữ header/sidebar; route gốc có `ErrorBoundary` dự phòng.
 */
export const routes: RouteObject[] = [
  {
    id: 'root',
    ErrorBoundary: RouteError,
    // Route lười (lazy) ở lần tải đầu cần phần tử chờ; nền trang đã đủ, không vẽ gì thêm.
    HydrateFallback: () => null,
    children: [
      {
        Component: PublicLayout,
        children: [
          {
            ErrorBoundary: RouteError,
            children: [
              { index: true, Component: HomePage },
              { path: '/dang-nhap', Component: LoginPage },
              { path: '/dang-ky', Component: RegisterPage },
              { path: '/quen-mat-khau', Component: ForgotPasswordPage },
              { path: '/confirm-email', Component: ConfirmEmailPage },
              { path: '/reset-password', Component: ResetPasswordPage },
              ...devRoutes,
              { path: '*', Component: NotFoundPage },
            ],
          },
        ],
      },
      {
        // Sau đăng nhập: AppShell theo vai trò; từng nhóm trang chặn vai trò (W8).
        Component: AppShellRoute,
        children: [
          {
            ErrorBoundary: RouteError,
            children: [
              {
                element: <RequireAuth roles={['Student']} />,
                children: [
                  {
                    path: '/hoc-vien/lich-hoc',
                    element: <ComingSoonPage title={nav.bookings} />,
                  },
                ],
              },
              {
                element: <RequireAuth roles={['Tutor']} />,
                children: [
                  { path: '/gia-su-cua-toi', element: <ComingSoonPage title={nav.tutorHome} /> },
                ],
              },
              {
                element: <RequireAuth roles={['Admin']} />,
                children: [
                  { path: '/quan-tri', element: <ComingSoonPage title={nav.adminHome} /> },
                ],
              },
            ],
          },
        ],
      },
    ],
  },
]

export function createAppRouter() {
  return createBrowserRouter(routes)
}
