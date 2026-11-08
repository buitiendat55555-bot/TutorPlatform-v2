import { createBrowserRouter, type RouteObject } from 'react-router'

import { PublicLayout } from '@/app/layouts/PublicLayout'
import { NotFoundPage } from '@/app/NotFoundPage'
import { RouteError } from '@/app/RouteError'
import { HomePage } from '@/features/home/HomePage'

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
              ...devRoutes,
              { path: '*', Component: NotFoundPage },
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
