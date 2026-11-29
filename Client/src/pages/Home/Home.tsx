import { useMemo, useState } from 'react'
import { useAirport } from '../../context/AirportContext'
import { Hero } from './Hero/Hero'
import { Guide } from './Guide/Guide'
import { AssistantChat } from '../../components/AssistantChat/AssistantChat'
import type { CardProps } from '../../components/Cards/Card/Card'
import { flightsService } from '../../services/flights.service'
import { airportService } from '../../services/airport.service'
import { useRequest } from '../../hooks/useRequest'
import { useNow } from '../../hooks/useNow'
import { useTrackedIds } from '../../hooks/useTrackedFlights'
import { findWeather } from '../../utils/facts'
import { formatTime, isUpcoming, statusMeta, timeAgo } from '../../utils/format'
import styles from './Home.module.css'

const REFRESH_MS = 60_000 // ParsData refreshes flights every minute

export function Home() {
  const now = useNow()
  const trackedIds = useTrackedIds()
  const [selectedId, setSelectedId] = useState<number | null>(null)
  const { airport } = useAirport()

  // Upcoming departures for the selected airport. Changing BTS/KSC refetches from the API.
  const flightsReq = useRequest(
    (signal) => flightsService.search({ airport, stage: 'Departure', pageSize: 100 }, signal),
    [airport],
    { refreshMs: REFRESH_MS },
  )

  // Fetch ONLY the selected airport's facts; never mix BTS and KSC content.
  const factsReq = useRequest(
    (signal) => airportService.getFacts(airport, signal),
    [airport],
    { refreshMs: REFRESH_MS * 5 },
  )

  // City names for the title (optional, falls back to the code)
  const airportsReq = useRequest((signal) => airportService.getAirports(signal), [])

  const upcoming = useMemo(
    () => (flightsReq.data ?? []).filter((f) => f.airportCode === airport && isUpcoming(f)),
    [flightsReq.data, airport],
  )

  // Selected flight: user choice -> first tracked -> first upcoming
  const selected =
    upcoming.find((f) => f.id === selectedId) ??
    upcoming.find((f) => trackedIds.includes(f.id)) ??
    upcoming[0] ??
    null

  const destinationName = selected?.otherAirportIataCode
    ? airportsReq.data?.find((a) => a.code === selected.otherAirportIataCode)?.city ?? null
    : null

  const airportFacts = (factsReq.data ?? []).filter((f) => f.airportCode === airport)
  const weather = findWeather(airportFacts, 'Departure')
  const status = statusMeta(selected?.status)
  const flightsLoading = flightsReq.loading && !(flightsReq.data ?? []).some(f => f.airportCode === airport)

  const cards: CardProps[] = [
    {
      name: 'FLIGHT STATUS',
      status: selected ? status.label : 'No flight',
      info: selected ? `Departs ${formatTime(selected.scheduledAtUtc)}` : 'Pick a flight above',
      tone: selected ? status.tone : 'muted',
      loading: flightsLoading,
    },
    {
      name: 'BOARDING & GATE',
      status: selected?.gate ? `Gate ${selected.gate}` : 'Gate TBA',
      info: selected?.gate ? `Scheduled ${formatTime(selected.scheduledAtUtc)}` : 'Not published yet',
      tone: selected?.gate ? 'accent' : 'warn',
      loading: flightsLoading,
    },
    {
      name: `WEATHER (${airport})`,
      status: weather?.temperatureC != null ? `${Math.round(weather.temperatureC)}°C` : 'No live data',
      info: weather
        ? `Wind ${weather.windSpeedKt ?? 0} kt • ${weather.flightCategory ?? 'n/a'} • ${timeAgo(weather.observedAtUtc, now)}`
        : 'METAR feed unavailable',
      tone: weather ? (weather.flightCategory === 'VFR' ? 'ok' : 'warn') : 'danger',
      loading: factsReq.loading && !factsReq.data,
    },
    {
      name: 'DATA TRUST',
      status: flightsReq.error ? 'Feed Offline' : upcoming.length ? 'Flight feed loaded' : 'No indexed flights',
      info: flightsReq.error ? flightsReq.error : upcoming.length ? `Updated ${timeAgo(flightsReq.updatedAt, now)}` : `No upcoming ${airport} departures in the database`,
      tone: flightsReq.error ? 'danger' : upcoming.length ? 'ok' : 'warn',
      loading: flightsLoading,
    },
  ]

  return <>
    <Hero
      airport={airport}
      flights={upcoming}
      selected={selected}
      destinationName={destinationName}
      loading={flightsReq.loading}
      cards={cards}
      onSelect={setSelectedId}
      onRefresh={() => { flightsReq.reload(); factsReq.reload() }}
    />

    <div className="container">
      <div className={styles.content}>
        <Guide
          key={airport}
          airport={airport}
          facts={airportFacts}
          loading={factsReq.loading && !factsReq.data}
          error={factsReq.error}
          onRetry={factsReq.reload}
        />

        <div className={styles.aside}>
          <AssistantChat key={airport} />
        </div>
      </div>
    </div>
  </>
}