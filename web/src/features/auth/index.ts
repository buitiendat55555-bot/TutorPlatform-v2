/** API công khai của feature auth cho phần còn lại của app (W3: không import chéo `pages/`). */
export { AccountMenu, SidebarAccount } from './components/AccountMenu'
export { useAccountActions } from './useAccountActions'
export { authStore, type AuthResponse, type AuthUser } from './authStore'
export { initAuth } from './refresh'
export { RequireAuth, SessionPending } from './RequireAuth'
export { loginPath, safeNext } from './safeNext'
export { useAuth, useAuthState } from './useAuth'
export { useMeSync } from './useMeSync'
