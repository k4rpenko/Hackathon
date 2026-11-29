import type { AirportFact, FactValue, WeatherValue } from '../data/dto'
import type { Tone } from './format'

export const isWeather = (f: AirportFact) => f.key.includes('.weather.')
export const isTransit = (f: AirportFact) => f.key.includes('.transit.') || f.key.includes('.tickets.')
export const isDisruption = (f: AirportFact) => f.key.includes('.disruption.')
export const isGeneral = (f: AirportFact) => !isWeather(f) && !isTransit(f) && !isDisruption(f)

export function factTrust(value: FactValue): { label: string; tone: Tone } {
  if (value.status === 'conflicting') return { label: 'Conflicting sources', tone: 'danger' }
  if (value.status === 'needs_verification') return { label: 'Needs Check', tone: 'warn' }
  return { label: 'Verified', tone: 'ok' }
}

// Main text: plain text, or the advice for conflicting facts
export function factText(value: FactValue): string {
  return value.text ?? value.advice ?? ''
}

export function findWeather(facts: AirportFact[] | null, stage: 'Departure' | 'Arrival' = 'Departure') {
  const f = facts?.find((x) => isWeather(x) && x.stage === stage)
  return f ? (f.value as unknown as WeatherValue) : null
}