import type { FlightDto, FlightStatus } from '../data/dto'

const TZ = 'Europe/Bratislava' // both BTS and KSC

export function formatTime(iso: string | null | undefined): string {
  if (!iso) return '--:--'
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return '--:--'
  return new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit', timeZone: TZ }).format(d)
}

export function formatDay(iso: string | null | undefined): string {
  if (!iso) return ''
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return ''
  const fmt = (x: Date) => new Intl.DateTimeFormat('en-CA', { timeZone: TZ }).format(x) // yyyy-mm-dd
  const today = new Date()
  const tomorrow = new Date(today.getTime() + 86_400_000)
  if (fmt(d) === fmt(today)) return 'Today'
  if (fmt(d) === fmt(tomorrow)) return 'Tomorrow'
  return new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', timeZone: TZ }).format(d)
}

export function timeAgo(date: Date | string | null | undefined, now = new Date()): string {
  if (!date) return 'never'
  const d = typeof date === 'string' ? new Date(date) : date
  const sec = Math.max(0, Math.round((now.getTime() - d.getTime()) / 1000))
  if (sec < 60) return 'just now'
  const min = Math.round(sec / 60)
  if (min < 60) return `${min}m ago`
  const h = Math.round(min / 60)
  if (h < 24) return `${h}h ago`
  return `${Math.round(h / 24)}d ago`
}

export type Tone = 'ok' | 'warn' | 'danger' | 'accent' | 'muted'

const STATUS_META: Record<FlightStatus, { label: string; tone: Tone }> = {
  Unknown: { label: 'No status', tone: 'muted' },
  Scheduled: { label: 'On Time', tone: 'ok' },
  Boarding: { label: 'Boarding', tone: 'accent' },
  Delayed: { label: 'Delayed', tone: 'warn' },
  Departed: { label: 'Departed', tone: 'muted' },
  Landed: { label: 'Landed', tone: 'muted' },
  Cancelled: { label: 'Cancelled', tone: 'danger' },
  Diverted: { label: 'Diverted', tone: 'danger' },
}

export function statusMeta(status: FlightStatus | null | undefined) {
  return STATUS_META[status ?? 'Unknown'] ?? STATUS_META.Unknown
}

// Departure: BTS -> LTN, Arrival: LTN -> BTS
export function routeOf(f: FlightDto): { from: string; to: string } {
  const other = f.otherAirportIataCode ?? '???'
  return f.stage === 'Departure' ? { from: f.airportCode, to: other } : { from: other, to: f.airportCode }
}

export function isUpcoming(f: FlightDto, now = Date.now()): boolean {
  if (!f.scheduledAtUtc) return false
  return new Date(f.scheduledAtUtc).getTime() > now - 60 * 60 * 1000 // up to 1h ago
}