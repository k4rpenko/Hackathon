import { useCallback, useEffect, useRef, useState, type DependencyList } from 'react'
import { ApiError } from '../services/api/http'

export interface RequestState<T> {
  data: T | null
  error: string | null
  loading: boolean
  updatedAt: Date | null
  reload: () => void
}

// Runs an async service call, cancels it on unmount or when deps change.
export function useRequest<T>(
  fn: (signal: AbortSignal) => Promise<T>,
  deps: DependencyList,
  options: { enabled?: boolean; refreshMs?: number } = {},
): RequestState<T> {
  const { enabled = true, refreshMs } = options
  const [data, setData] = useState<T | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(enabled)
  const [updatedAt, setUpdatedAt] = useState<Date | null>(null)
  const [tick, setTick] = useState(0)
  const fnRef = useRef(fn)
  fnRef.current = fn

  const reload = useCallback(() => setTick((t) => t + 1), [])

  useEffect(() => {
    if (!enabled) {
      setLoading(false)
      return
    }
    const controller = new AbortController()
    setLoading(true)
    setError(null)

    fnRef.current(controller.signal)
      .then((res) => {
        setData(res)
        setUpdatedAt(new Date())
      })
      .catch((err: unknown) => {
        if (controller.signal.aborted) return
        setError(err instanceof ApiError || err instanceof Error ? err.message : 'Something went wrong')
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [...deps, tick, enabled])

  // Optional auto-refresh (backend parsers update flights every minute)
  useEffect(() => {
    if (!refreshMs || !enabled) return
    const id = setInterval(reload, refreshMs)
    return () => clearInterval(id)
  }, [refreshMs, enabled, reload])

  return { data, error, loading, updatedAt, reload }
}