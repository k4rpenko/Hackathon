import type { AssistantStateDto, FreshnessDto, SourceCardDto } from '../data/dto'

export type Tone = 'ok' | 'neutral' | 'warn' | 'bad'

const AIRPORT_TZ = 'Europe/Bratislava'

/** Freshness of a source: colour is always paired with text and an icon. */
export const FRESHNESS: Record<string, { label: string; icon: string; tone: Tone }> = {
  current: { label: 'Live', icon: '✓', tone: 'ok' },
  scheduled: { label: 'Schedule', icon: '✓', tone: 'ok' },
  reference: { label: 'Official reference', icon: 'ℹ', tone: 'neutral' },
  stale: { label: 'Outdated', icon: '⚠', tone: 'warn' },
  needs_verification: { label: 'Needs checking', icon: '⚠', tone: 'warn' },
  conflicting: { label: 'Sources disagree', icon: '✕', tone: 'bad' },
}

export function freshness(value: FreshnessDto | undefined | null) {
  return FRESHNESS[value ?? ''] ?? { label: value || 'Unknown', icon: '•', tone: 'neutral' as Tone }
}

/** Worst freshness among sources decides the card badge. */
export function worstFreshness(sources: SourceCardDto[]): FreshnessDto {
  const order: FreshnessDto[] = ['conflicting', 'needs_verification', 'stale', 'reference', 'scheduled', 'current']
  for (const f of order) if (sources.some((s) => s.freshness === f)) return f
  return sources[0]?.freshness ?? 'reference'
}

export const ANSWER_BADGE: Record<string, { label: string; tone: Tone } | undefined> = {
  answered: { label: '✓ Verified sources', tone: 'ok' },
  uncertainty: { label: '⚠ Needs checking', tone: 'warn' },
  clarification_required: { label: '? Need details', tone: 'neutral' },
  flight_not_found: { label: '✕ Flight not found', tone: 'bad' },
  unavailable: { label: '✕ No sourced data', tone: 'bad' },
  out_of_scope: { label: 'Out of scope', tone: 'neutral' },
  delay: { label: 'Delay guide', tone: 'neutral' },
  stay: { label: 'Stay guide', tone: 'neutral' },
  arrival: { label: 'Arrival guide', tone: 'neutral' },
  assistantUnavailable: { label: '⚠ Limited mode', tone: 'warn' },
}

export function answerBadge(state: AssistantStateDto) {
  return ANSWER_BADGE[state]
}

export const TOPIC_LABEL: Record<string, string> = {
  schedule: 'Schedule',
  status: 'Status',
  gate: 'Gate',
  disruption: 'Your rights & next steps',
  terminal: 'Terminal',
  checkin: 'Check-in',
  baggage: 'Baggage',
  aircraft: 'Aircraft',
  weather: 'Weather',
}

export function topicLabel(topic: string) {
  return TOPIC_LABEL[topic] ?? topic.charAt(0).toUpperCase() + topic.slice(1).replace(/_/g, ' ')
}

export const TRIGGER_LABEL: Record<string, string> = {
  delayed: 'Flight delayed',
  rescheduled: 'Flight rescheduled',
  next_day: 'Moved to the next day',
  cancelled: 'Flight cancelled',
  possible: 'Possible delay',
  requested: 'Where to wait',
}

export const WAITING_KIND: Record<string, { icon: string; label: string }> = {
  lounge: { icon: '🛋', label: 'Lounge' },
  waiting_area: { icon: '🪑', label: 'Waiting area' },
  refreshments: { icon: '☕', label: 'Food & drinks' },
  water: { icon: '💧', label: 'Water' },
}

/** Airport-local time, e.g. 14:30. */
export function airportTime(iso?: string | null): string | null {
  if (!iso) return null
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return null
  return d.toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit', timeZone: AIRPORT_TZ })
}

/** 29 Nov 2026 from yyyy-MM-dd or ISO. */
export function shortDate(value?: string | null): string | null {
  if (!value) return null
  const d = new Date(value.length === 10 ? `${value}T12:00:00Z` : value)
  if (Number.isNaN(d.getTime())) return null
  return d.toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', timeZone: AIRPORT_TZ })
}

export function checkedText(s: SourceCardDto): string | null {
  const checked = s.retrievedAtUtc
    ? `${shortDate(s.retrievedAtUtc)} ${airportTime(s.retrievedAtUtc)}`
    : shortDate(s.checkedOn)
  return checked ? `Checked ${checked}` : null
}