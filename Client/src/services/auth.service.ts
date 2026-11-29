import { http, API_URL } from './api/http'
import { ENDPOINTS } from './api/endpoints'
import type { LoginRequestDto, RegisterRequestDto } from '../data/dto'

// The session lives in the httpOnly "_ASA" cookie, which JS cannot read.
// The backend has no "/me" endpoint yet, so we remember the signed-in email locally for the UI.
const STORAGE_KEY = 'auth.user'
const EVENT = 'auth-change'

function setUser(email: string | null) {
  if (email) localStorage.setItem(STORAGE_KEY, email)
  else localStorage.removeItem(STORAGE_KEY)
  window.dispatchEvent(new Event(EVENT))
}

export const authService = {
  // POST /api/auth/register
  async register(dto: RegisterRequestDto) {
    await http.post<void>(ENDPOINTS.auth.register, dto)
    setUser(dto.email)
  },

  // POST /api/auth/login
  async login(dto: LoginRequestDto) {
    await http.post<void>(ENDPOINTS.auth.login, { ...dto, fullName: null })
    setUser(dto.email)
  },

  // POST /api/auth/logout
  async logout() {
    try {
      await http.post<void>(ENDPOINTS.auth.logout)
    } finally {
      setUser(null)
    }
  },

  // Full page redirect: GET /api/auth/google -> Google -> /api/auth/google/callback -> "/"
  googleUrl: `${API_URL}${ENDPOINTS.auth.google}`,

  getUser(): string | null {
    return localStorage.getItem(STORAGE_KEY)
  },

  subscribe(callback: () => void) {
    window.addEventListener(EVENT, callback)
    window.addEventListener('storage', callback)
    return () => {
      window.removeEventListener(EVENT, callback)
      window.removeEventListener('storage', callback)
    }
  },
}