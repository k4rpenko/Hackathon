// Mirrors Server/GateGuide.Assistant/*.cs (ASP.NET serializes to camelCase).

/** current | scheduled | reference | stale | needs_verification | conflicting */
export type FreshnessDto =
  | 'current'
  | 'scheduled'
  | 'reference'
  | 'stale'
  | 'needs_verification'
  | 'conflicting'
  | (string & {})

export interface SourceCardDto {
  publisher: string
  title: string
  url: string
  section: string
  freshness: FreshnessDto
  retrievedAtUtc?: string | null
  refreshAfterUtc?: string | null
  checkedOn?: string | null // yyyy-MM-dd
  reviewAfter?: string | null // yyyy-MM-dd
}

export interface EvidenceCardDto {
  id: string
  topic: string // schedule | status | gate | disruption | ...
  text: string
  sources: SourceCardDto[]
}

export interface FlightMatchDto {
  id: number
  number: string
  airport: string // BTS | KSC
  stage: string // Departure | Arrival
  otherAirport: string
  date: string // yyyy-MM-dd
  scheduledAtUtc: string
}

/* ---------- delay plan ---------- */

export type WaitingKindDto = 'lounge' | 'waiting_area' | 'refreshments' | 'water' | (string & {})
export type PlaceStatusDto = 'reference' | 'needs_verification' | (string & {})

export interface WaitingOptionDto {
  name: string
  kind: WaitingKindDto
  location: string
  access: string
  hours?: string | null
  openNow?: boolean | null // null = hours unknown
  note?: string | null
  status: PlaceStatusDto
  sources: SourceCardDto[]
}

export interface PlanStepDto {
  text: string
  source: SourceCardDto
}

/** delayed | rescheduled | next_day | cancelled | possible | requested */
export type DelayTriggerDto =
  | 'delayed'
  | 'rescheduled'
  | 'next_day'
  | 'cancelled'
  | 'possible'
  | 'requested'
  | (string & {})

export interface DelayPlanDto {
  airport: string
  trigger: DelayTriggerDto
  confirmed: boolean
  delayMinutes?: number | null
  caveat?: string | null
  places: WaitingOptionDto[]
  steps: PlanStepDto[]
}

/* ---------- stay plan ---------- */

export interface StayOptionDto {
  id: string
  name: string
  type: 'hotel' | 'hostel' | (string & {})
  lat?: number | null
  lon?: number | null
  photoUrl?: string | null
  photoCredit?: string | null
  bookingUrl: string
  status: PlaceStatusDto
  sources: SourceCardDto[]
}

export interface TransportChoiceDto {
  mode: 'bus' | 'taxi' | (string & {})
  label: string
  route?: string | null
  stop?: string | null
  actionUrl: string // timetable or Bolt, opened in a new tab
  directionsUrl: string
  note?: string | null
  status: PlaceStatusDto
  sources: SourceCardDto[]
}

export interface StayPlanDto {
  airport: string
  airportName: string
  trigger: 'next_day' | 'arrival' | (string & {})
  stays: StayOptionDto[]
  transportByStay: Record<string, TransportChoiceDto[]>
  landingEtaUtc?: string | null
  etaSource?: string | null
  disclaimer: string
}

/* ---------- arrival plan ---------- */

export interface ArrivalHotelDto {
  name: string
  url: string
}

export interface ArrivalPlanDto {
  airport: string
  city: string
  route: string
  station: string
  origin: string
  duration?: string | null
  ticket: string
  timetableUrl: string
  nightTimetableUrl?: string | null
  boltUrl: string
  pickup?: string | null
  airportTaxiUrl?: string | null
  sources: SourceCardDto[]
  hotels: ArrivalHotelDto[]
  showHotels: boolean
}

/* ---------- ask ---------- */

/**
 * answered | uncertainty | chat | clarification_required | flight_not_found |
 * unavailable | out_of_scope | delay | arrival | stay | assistantUnavailable
 */
export type AssistantStateDto =
  | 'answered'
  | 'uncertainty'
  | 'chat'
  | 'clarification_required'
  | 'flight_not_found'
  | 'unavailable'
  | 'out_of_scope'
  | 'delay'
  | 'arrival'
  | 'stay'
  | 'assistantUnavailable'
  | (string & {})

export interface AssistantQuestionDto {
  question: string // 1..2000 chars
  history?: string[] // max 6 entries, each 1..1000 chars
}

/** Render order: delay → stay → cards → arrival. */
export interface AssistantAnswerDto {
  state: AssistantStateDto
  flightNumber?: string | null
  cards: EvidenceCardDto[]
  message?: string | null
  matches?: FlightMatchDto[] | null
  arrival?: ArrivalPlanDto | null
  delay?: DelayPlanDto | null
  stay?: StayPlanDto | null
}

export interface FindFlightsQueryDto {
  number: string
  airport: 'BTS' | 'KSC'
  stage: 'Departure' | 'Arrival'
  date: string // yyyy-MM-dd
}