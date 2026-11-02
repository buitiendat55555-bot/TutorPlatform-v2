import { createBrowserRouter, type RouteObject } from 'react-router'

import { HomePage } from '@/features/home/HomePage'

export const routes: RouteObject[] = [
  {
    path: '/',
    Component: HomePage,
  },
]

export function createAppRouter() {
  return createBrowserRouter(routes)
}
