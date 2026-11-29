import { http } from './api/http'
import { ENDPOINTS } from './api/endpoints'
import type {
  AircraftDto,
  AirlineDto,
  AirportCode,
  AirportDto,
  AirportFact,
  AirportFactDto,
  FactValue,
} from '../data/dto'

function parseValue<T>(json: string): T | null {
  try {
    return JSON.parse(json) as T
  } catch {
    return null
  }
}

export function toFact<T = FactValue>(dto: AirportFactDto): AirportFact<T> | null {
  const value = parseValue<T>(dto.valueJson)
  return value ? { key: dto.key, airportCode: dto.airportCode, stage: dto.stage, value } : null
}

export const airportService = {
  // GET /api/airport/airports
  getAirports(signal?: AbortSignal) {
    return http.get<AirportDto[]>(ENDPOINTS.airport.airports, undefined, signal)
  },

  // GET /api/airport/airlines
  getAirlines(signal?: AbortSignal) {
    return http.get<AirlineDto[]>(ENDPOINTS.airport.airlines, undefined, signal)
  },

  // GET /api/airport/aircraft
  getAircraft(signal?: AbortSignal) {
    return http.get<AircraftDto[]>(ENDPOINTS.airport.aircraft, undefined, signal)
  },

  // GET /api/airport/facts?airport=BTS  (raw DTOs)
  getFactsRaw(airport: AirportCode, signal?: AbortSignal) {
    return http.get<AirportFactDto[]>(ENDPOINTS.airport.facts, { airport }, signal)
  },

  // Same, but with valueJson already parsed
  async getFacts(airport: AirportCode, signal?: AbortSignal): Promise<AirportFact[]> {
    const rows = await this.getFactsRaw(airport, signal)
    return rows.map((r) => toFact(r)).filter((f): f is AirportFact => f !== null)
  },
}