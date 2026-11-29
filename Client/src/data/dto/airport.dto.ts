// Mirrors Core/DTO/AirportDtos.cs

// Core/Enums/AirportCode.cs
export type AirportCode = 'BTS' | 'KSC'

export interface AirportDto {
  code: string
  name: string | null
  city: string | null
  timeZoneId: string | null
}

export interface AirlineDto {
  id: number
  name: string | null
  iataCode: string | null
  icaoCode: string | null
}

export interface AircraftDto {
  id: number
  registration: string | null
  manufacturer: string | null
  model: string | null
}