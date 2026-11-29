// Mirrors Core/DTO/AirportDtos.cs -> AirportFactDto
// valueJson is a raw JSON string written by ParsData (FactCatalog.cs / WeatherParser.cs).

import type { FlightStage } from './flight.dto'

export interface AirportFactDto {
  key: string // e.g. "bts.transit.bus61.dep", "ksc.weather.metar.arr"
  airportCode: string
  stage: FlightStage
  valueJson: string
}

// "conflicting" and "needs_verification" are set on purpose by the parser
export type FactStatus = 'conflicting' | 'needs_verification'

export interface FactClaim {
  sourceKey: string
  text: string
}

// Shape of parsed valueJson for guide facts
export interface FactValue {
  title?: string
  text?: string
  status?: FactStatus
  advice?: string
  claims?: FactClaim[]
  route?: string
  terminalStop?: string
  durationMinutes?: number
  minutesBefore?: number
  [extra: string]: unknown
}

// Shape of parsed valueJson for "*.weather.metar.*" facts
export interface WeatherValue {
  title: string
  icao: string
  rawMetar: string | null
  observedAtUtc: string | null
  temperatureC: number | null
  dewpointC: number | null
  windDirDeg: number | string | null
  windSpeedKt: number | null
  gustKt: number | null
  visibility: number | string | null
  altimeterHpa: number | null
  flightCategory: string | null // VFR / MVFR / IFR / LIFR
}

// Fact after parsing, ready for the UI
export interface AirportFact<T = FactValue> {
  key: string
  airportCode: string
  stage: FlightStage
  value: T
}