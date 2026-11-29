import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import type { AirportCode } from '../data/dto'

const STORAGE_KEY = 'gateguide.airport'

type AirportContextValue = {
  airport: AirportCode
  setAirport: (airport: AirportCode) => void
}

const AirportContext = createContext<AirportContextValue | null>(null)

function initialAirport(): AirportCode {
  try {
    // Remember the chosen airport across navigation and page refresh.
    return window.localStorage.getItem(STORAGE_KEY) === 'KSC' ? 'KSC' : 'BTS'
  } catch {
    return 'BTS'
  }
}

export function AirportProvider({ children }: { children: ReactNode }) {
  const [airport, updateAirport] = useState<AirportCode>(initialAirport)
  const setAirport = useCallback((next: AirportCode) => {
    if (next === 'BTS' || next === 'KSC') updateAirport(next)
  }, [])

  useEffect(() => {
    try { window.localStorage.setItem(STORAGE_KEY, airport) } catch { /* private browsing */ }
  }, [airport])

  return <AirportContext.Provider value={{ airport, setAirport }}>{children}</AirportContext.Provider>
}

export function useAirport() {
  const context = useContext(AirportContext)
  if (!context) throw new Error('useAirport must be used inside AirportProvider')
  return context
}
