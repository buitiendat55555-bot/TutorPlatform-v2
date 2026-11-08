import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'
import { isApiError } from '@/api/problem'

export type MyTutorProfile = components['schemas']['MyTutorProfileDto']
export type UpsertProfile = components['schemas']['UpsertMyTutorProfileCommand']
export type TutorSubjectInput = components['schemas']['TutorSubjectInput']
export type TutorCertificate = components['schemas']['TutorCertificateDto']
export type AvailabilitySlot = components['schemas']['AvailabilitySlotDto']

export const tutorMeKeys = {
  all: ['tutor-me'] as const,
  profile: ['tutor-me', 'profile'] as const,
  availability: ['tutor-me', 'availability'] as const,
}

/** Hồ sơ của tôi; chưa tạo (404) ⇒ `null` thay vì lỗi. */
export function useMyTutorProfile() {
  return useQuery({
    queryKey: tutorMeKeys.profile,
    queryFn: async ({ signal }) => {
      try {
        return (await api.GET('/api/tutors/me/profile', { signal })).data!
      } catch (error) {
        if (isApiError(error) && error.status === 404) return null
        throw error
      }
    },
  })
}

function useProfileChanged() {
  const queryClient = useQueryClient()
  return () => {
    void queryClient.invalidateQueries({ queryKey: tutorMeKeys.profile })
    void queryClient.invalidateQueries({ queryKey: ['tutors'] })
  }
}

export function useUpsertProfile() {
  const queryClient = useQueryClient()
  const changed = useProfileChanged()
  return useMutation({
    mutationFn: async (body: UpsertProfile) =>
      (await api.PUT('/api/tutors/me/profile', { body })).data!,
    meta: { silent: true },
    onSuccess: (profile) => {
      queryClient.setQueryData(tutorMeKeys.profile, profile)
      changed()
    },
  })
}

export function useSetSubjects() {
  const queryClient = useQueryClient()
  const changed = useProfileChanged()
  return useMutation({
    mutationFn: async (items: TutorSubjectInput[]) =>
      (await api.PUT('/api/tutors/me/subjects', { body: { items } })).data!,
    meta: { silent: true },
    onSuccess: (subjects) => {
      queryClient.setQueryData<MyTutorProfile | null>(tutorMeKeys.profile, (old) =>
        old ? { ...old, subjects } : old,
      )
      changed()
    },
  })
}

export function useUploadCertificate() {
  const changed = useProfileChanged()
  return useMutation({
    mutationFn: async ({ title, file }: { title: string; file: File }) => {
      const form = new FormData()
      form.append('title', title)
      form.append('file', file)
      // openapi-fetch gửi nguyên FormData (trình duyệt tự đặt boundary multipart).
      return (
        await api.POST('/api/tutors/me/certificates', {
          body: form as unknown as { title?: string; file?: string },
        })
      ).data!
    },
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useDeleteCertificate() {
  const changed = useProfileChanged()
  return useMutation({
    mutationFn: async (id: string) => {
      await api.DELETE('/api/tutors/me/certificates/{id}', { params: { path: { id } } })
    },
    onSuccess: () => changed(),
  })
}

/** Tải tệp bằng cấp có token (W13: không đặt token lên URL) rồi trả blob. */
export async function fetchCertificateBlob(id: string): Promise<Blob> {
  const { data } = await api.GET('/api/tutors/me/certificates/{id}/file', {
    params: { path: { id } },
    parseAs: 'blob',
  })
  return data as Blob
}

export function useMyAvailability(enabled = true) {
  return useQuery({
    queryKey: tutorMeKeys.availability,
    queryFn: async ({ signal }) => (await api.GET('/api/tutors/me/availability', { signal })).data!,
    enabled,
  })
}

export function useReplaceAvailability() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (slots: AvailabilitySlot[]) =>
      (await api.PUT('/api/tutors/me/availability', { body: { slots } })).data!,
    meta: { silent: true },
    onSuccess: (slots) => {
      queryClient.setQueryData(tutorMeKeys.availability, slots)
      void queryClient.invalidateQueries({ queryKey: ['tutors'] })
    },
  })
}
