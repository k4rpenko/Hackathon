import { useMemo, useState } from 'react'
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

  // Upcoming departures from BTS
  const flightsReq = useRequest(
    (signal) => flightsService.search({ airport: 'BTS', stage: 'Departure', pageSize: 100 }, signal),
    [],
    { refreshMs: REFRESH_MS },
  )

  // Guide facts + weather for both airports
  const factsReq = useRequest(
    async (signal) => {
      const [bts, ksc] = await Promise.all([
        airportService.getFacts('BTS', signal),
        airportService.getFacts('KSC', signal),
      ])
      return { bts, ksc }
    },
    [],
    { refreshMs: REFRESH_MS * 5 },
  )

  // City names for the title (optional, falls back to the code)
  const airportsReq = useRequest((signal) => airportService.getAirports(signal), [])

  const upcoming = useMemo(
    () => (flightsReq.data ?? []).filter((f) => isUpcoming(f)),
    [flightsReq.data],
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

  const weather = findWeather(factsReq.data?.bts ?? null, 'Departure')
  const status = statusMeta(selected?.status)
  const flightsLoading = flightsReq.loading && !flightsReq.data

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
      name: 'WEATHER (BTS)',
      status: weather?.temperatureC != null ? `${Math.round(weather.temperatureC)}°C` : 'No live data',
      info: weather
        ? `Wind ${weather.windSpeedKt ?? 0} kt • ${weather.flightCategory ?? 'n/a'} • ${timeAgo(weather.observedAtUtc, now)}`
        : 'METAR feed unavailable',
      tone: weather ? (weather.flightCategory === 'VFR' ? 'ok' : 'warn') : 'danger',
      loading: factsReq.loading && !factsReq.data,
    },
    {
      name: 'DATA TRUST',
      status: flightsReq.error ? 'Feed Offline' : 'Live Feed Active',
      info: flightsReq.error ? flightsReq.error : `Updated ${timeAgo(flightsReq.updatedAt, now)}`,
      tone: flightsReq.error ? 'danger' : 'ok',
      loading: flightsLoading,
    },
  ]

  return <>
    <Hero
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
          btsFacts={factsReq.data?.bts ?? null}
          kscFacts={factsReq.data?.ksc ?? null}
          loading={factsReq.loading && !factsReq.data}
          error={factsReq.error}
          onRetry={factsReq.reload}
        />

        <div className={styles.aside}>
          <AssistantChat />
        </div>
      </div>
    </div>
  </>
}