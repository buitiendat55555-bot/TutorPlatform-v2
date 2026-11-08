/**
 * Thao tác điều hướng ra ngoài SPA, tách riêng để test thay được (`vi.mock('@/lib/browser')`).
 */
export function redirectTo(url: string): void {
  window.location.assign(url)
}

export async function copyText(text: string): Promise<boolean> {
  try {
    await navigator.clipboard.writeText(text)
    return true
  } catch {
    return false
  }
}
