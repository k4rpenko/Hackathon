import type { ApiErrorDto } from '../../data/dto'

// Empty by default: Vite proxies /api to the backend (see vite.config.ts).
// Set VITE_API_URL in .env only if the frontend is served from another origin.
export const API_URL: string = import.meta.env.VITE_API_URL ?? ''

type QueryValue = string | number | boolean | null | undefined

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'
  query?: object
  body?: unknown
  signal?: AbortSignal
}

export class ApiError extends Error {
  readonly status: number
  readonly data: unknown

  constructor(status: number, message: string, data?: unknown) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.data = data
  }
}

function buildQuery(query?: object): string {
  if (!query) return ''
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query) as [string, QueryValue][]) {
    if (value === undefined || value === null || value === '') continue
    params.append(key, String(value))
  }
  const qs = params.toString()
  return qs ? `?${qs}` : ''
}

async function parseBody(res: Response): Promise<unknown> {
  if (res.status === 204) return undefined
  const text = await res.text()
  if (!text) return undefined
  const type = res.headers.get('content-type') ?? ''
  if (type.includes('json')) {
    try { return JSON.parse(text) } catch { return text }
  }
  return text
}

function errorMessage(status: number, data: unknown): string {
  if (data && typeof data === 'object') {
    const d = data as ApiErrorDto
    if (d.error) return d.error
    if (d.title) return d.title
  }
  if (typeof data === 'string' && data.length < 200) return data
  if (status === 429) return 'Too many attempts. Try again in a minute.'
  if (status === 401) return 'You need to sign in.'
  if (status >= 500) return 'Server error. Try again later.'
  return `Request failed (${status})`
}

export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { method = 'GET', query, body, signal } = options

  let res: Response
  try {
    res = await fetch(`${API_URL}${path}${buildQuery(query)}`, {
      method,
      signal,
      credentials: 'include', // send the "_ASA" session cookie
      cache: 'no-store', // Update must re-fetch from API instead of a cached response
      headers: {
        Accept: 'application/json',
        ...(body !== undefined ? { 'Content-Type': 'application/json' } : {}),
      },
      body: body !== undefined ? JSON.stringify(body) : undefined,
    })
  } catch (err) {
    if (err instanceof DOMException && err.name === 'AbortError') throw err
    throw new ApiError(0, 'Cannot reach the server. Is the backend running?')
  }

  const data = await parseBody(res)
  if (!res.ok) throw new ApiError(res.status, errorMessage(res.status, data), data)
  return data as T
}

export const http = {
  get: <T>(path: string, query?: object, signal?: AbortSignal) =>
    request<T>(path, { query, signal }),
  post: <T>(path: string, body?: unknown, signal?: AbortSignal) =>
    request<T>(path, { method: 'POST', body, signal }),
}