// Mirrors Core/DTO/AirportDtos.cs -> FlightDto and Core/DTO/FlightSearchFilterDto.cs
// ASP.NET serializes C# PascalCase properties to camelCase JSON.

import type { AirportCode } from './airport.dto'

export type FlightStage = 'Departure' | 'Arrival'

// Core/Enums/FlightStatus.cs (sent as enum name string)
export type FlightStatus =
  | 'Unknown'
  | 'Scheduled'
  | 'Boarding'
  | 'Delayed'
  | 'Departed'
  | 'Landed'
  | 'Cancelled'
  | 'Diverted'

export interface FlightDto {
  id: number
  flightNumber: string
  airportCode: AirportCode
  stage: FlightStage
  airline: string | null
  otherAirportIataCode: string | null
  scheduledAtUtc: string | null // ISO 8601
  status: FlightStatus | null
  gate: string | null
}

// GET /api/airport/flights query params
export interface FlightSearchParams {
  airport: AirportCode
  search?: string
  stage?: FlightStage
  date?: string // yyyy-MM-dd (DateOnly)
  status?: FlightStatus
  airline?: string
  destination?: string
  page?: number // >= 1
  pageSize?: number // 1..100
}