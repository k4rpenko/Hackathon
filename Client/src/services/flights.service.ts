import { http } from './api/http'
import { ENDPOINTS } from './api/endpoints'
import type { FlightDto, FlightSearchParams } from '../data/dto'

export const DEFAULT_PAGE_SIZE = 20

export const flightsService = {
  // GET /api/airport/flights
  search(params: FlightSearchParams, signal?: AbortSignal) {
    return http.get<FlightDto[]>(
      ENDPOINTS.airport.flights,
      { page: 1, pageSize: DEFAULT_PAGE_SIZE, ...params },
      signal,
    )
  },

  // GET /api/airport/flights/{id}
  getById(id: number, signal?: AbortSignal) {
    return http.get<FlightDto>(ENDPOINTS.airport.flight(id), undefined, signal)
  },

  getByIds(ids: number[], signal?: AbortSignal) {
    return Promise.all(ids.map((id) => this.getById(id, signal)))
  },
}