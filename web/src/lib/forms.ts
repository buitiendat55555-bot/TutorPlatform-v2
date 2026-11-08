import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'

import { isApiError, toFieldName } from '@/api/problem'

/**
 * Đổ lỗi theo trường của `ValidationProblemDetails` vào react-hook-form (W5). Khoá PascalCase
 * của ASP.NET đổi sang camelCase; chỉ gán cho trường có trong `fields`.
 * Trả `true` nếu đã gán được ít nhất một lỗi trường.
 */
export function applyServerErrors<T extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<T>,
  fields: readonly Path<T>[],
): boolean {
  if (!isApiError(error) || !error.errors) return false
  let applied = false
  for (const [key, messages] of Object.entries(error.errors)) {
    const name = toFieldName(key) as Path<T>
    if (!fields.includes(name) || !messages[0]) continue
    setError(name, { type: 'server', message: messages[0] }, { shouldFocus: !applied })
    applied = true
  }
  return applied
}
