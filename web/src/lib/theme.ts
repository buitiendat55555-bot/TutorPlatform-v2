import { useSyncExternalStore } from 'react'

/**
 * Chế độ sáng/tối (W17). `system` = theo hệ điều hành (không đặt `data-theme`); `light`/`dark`
 * ép bằng `data-theme` trên `<html>`. Lưu ở `localStorage['tp.theme']`; `public/theme-init.js`
 * áp lại trước khi React render để không nháy màu.
 */
export type ThemeMode = 'system' | 'light' | 'dark'

export const THEME_STORAGE_KEY = 'tp.theme'
export const THEME_MODES: readonly ThemeMode[] = ['system', 'light', 'dark']

const listeners = new Set<() => void>()

function isMode(v: unknown): v is ThemeMode {
  return v === 'system' || v === 'light' || v === 'dark'
}

export function getThemeMode(): ThemeMode {
  try {
    const stored = localStorage.getItem(THEME_STORAGE_KEY)
    return isMode(stored) ? stored : 'system'
  } catch {
    return 'system'
  }
}

export function applyThemeMode(mode: ThemeMode) {
  const root = document.documentElement
  if (mode === 'system') root.removeAttribute('data-theme')
  else root.setAttribute('data-theme', mode)
}

export function setThemeMode(mode: ThemeMode) {
  try {
    if (mode === 'system') localStorage.removeItem(THEME_STORAGE_KEY)
    else localStorage.setItem(THEME_STORAGE_KEY, mode)
  } catch {
    // Trình duyệt chặn lưu trữ: vẫn đổi giao diện cho phiên hiện tại.
  }
  applyThemeMode(mode)
  listeners.forEach((l) => l())
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export function useThemeMode(): [ThemeMode, (mode: ThemeMode) => void] {
  const mode = useSyncExternalStore(subscribe, getThemeMode, () => 'system' as ThemeMode)
  return [mode, setThemeMode]
}

function subscribeSystem(listener: () => void) {
  const mq = window.matchMedia('(prefers-color-scheme: dark)')
  mq.addEventListener('change', listener)
  return () => mq.removeEventListener('change', listener)
}

/** Chế độ đang hiển thị thật sự (đã giải `system`). */
export function useResolvedTheme(): 'light' | 'dark' {
  const [mode] = useThemeMode()
  const systemDark = useSyncExternalStore(
    subscribeSystem,
    () => window.matchMedia('(prefers-color-scheme: dark)').matches,
    () => false,
  )
  if (mode === 'system') return systemDark ? 'dark' : 'light'
  return mode
}
