import { useSyncExternalStore } from 'react'
import { authService } from '../services/auth.service'

export function useAuth() {
  const user = useSyncExternalStore(authService.subscribe, authService.getUser)
  return { user, isAuthenticated: user !== null }
}