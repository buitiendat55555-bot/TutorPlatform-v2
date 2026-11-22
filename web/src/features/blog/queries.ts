import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type BlogPostSummary = components['schemas']['BlogPostSummaryDto']
export type BlogPostDetail = components['schemas']['BlogPostDetailDto']
export type AdminBlogPostSummary = components['schemas']['AdminBlogPostSummaryDto']
export type AdminBlogPost = components['schemas']['AdminBlogPostDto']
export type BlogPostRequest = components['schemas']['BlogPostRequest']
export type BlogPostStatus = components['schemas']['BlogPostStatus']

export const BLOG_PAGE_SIZE = 9
export const ADMIN_BLOG_PAGE_SIZE = 20

export interface BlogListParams {
  tag: string
  q: string
  page: number
}

export interface AdminBlogListParams {
  /** `undefined` ⇒ mọi trạng thái. */
  status: BlogPostStatus | undefined
  page: number
}

export const blogKeys = {
  all: ['blog'] as const,
  list: (p: BlogListParams) => ['blog', 'list', p] as const,
  post: (slug: string) => ['blog', 'post', slug] as const,
  adminAll: ['admin', 'blog'] as const,
  adminList: (p: AdminBlogListParams) => ['admin', 'blog', 'list', p] as const,
  adminPost: (id: string) => ['admin', 'blog', 'post', id] as const,
}

// ---------- Công khai ----------

export function useBlogPosts(params: BlogListParams) {
  const { tag, q, page } = params
  return useQuery({
    queryKey: blogKeys.list(params),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/blog', {
          params: {
            query: {
              page,
              pageSize: BLOG_PAGE_SIZE,
              ...(tag ? { tag } : {}),
              ...(q ? { q } : {}),
            },
          },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

export function useBlogPost(slug: string) {
  return useQuery({
    queryKey: blogKeys.post(slug),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/blog/{slug}', { params: { path: { slug } }, signal })).data!,
  })
}

// ---------- Quản trị ----------

export function useAdminBlogPosts(params: AdminBlogListParams) {
  const { status, page } = params
  return useQuery({
    queryKey: blogKeys.adminList(params),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/blog', {
          params: {
            query: { page, pageSize: ADMIN_BLOG_PAGE_SIZE, ...(status ? { status } : {}) },
          },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

export function useAdminBlogPost(id: string | null) {
  return useQuery({
    queryKey: blogKeys.adminPost(id ?? ''),
    enabled: id !== null,
    queryFn: async ({ signal }) =>
      (await api.GET('/api/admin/blog/{id}', { params: { path: { id: id! } }, signal })).data!,
    staleTime: 0,
  })
}

function useBlogChanged() {
  const queryClient = useQueryClient()
  return () => {
    void queryClient.invalidateQueries({ queryKey: blogKeys.adminAll })
    void queryClient.invalidateQueries({ queryKey: blogKeys.all })
  }
}

export function useCreateBlogPost() {
  const changed = useBlogChanged()
  return useMutation({
    mutationFn: async (body: BlogPostRequest) =>
      (await api.POST('/api/admin/blog', { body })).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useUpdateBlogPost() {
  const changed = useBlogChanged()
  return useMutation({
    mutationFn: async ({ id, body }: { id: string; body: BlogPostRequest }) =>
      (await api.PUT('/api/admin/blog/{id}', { params: { path: { id } }, body })).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useSetBlogPublished() {
  const changed = useBlogChanged()
  return useMutation({
    mutationFn: async ({ id, publish }: { id: string; publish: boolean }) => {
      const opts = { params: { path: { id } } }
      return publish
        ? (await api.POST('/api/admin/blog/{id}/publish', opts)).data!
        : (await api.POST('/api/admin/blog/{id}/unpublish', opts)).data!
    },
    onSuccess: () => changed(),
  })
}

export function useDeleteBlogPost() {
  const changed = useBlogChanged()
  return useMutation({
    mutationFn: async (id: string) => {
      await api.DELETE('/api/admin/blog/{id}', { params: { path: { id } } })
    },
    onSuccess: () => changed(),
  })
}
