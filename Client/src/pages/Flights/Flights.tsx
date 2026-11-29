import { useEffect, useState } from 'react'
import { useAirport } from '../../context/AirportContext'
import styles from './Flights.module.css'
import { FlightCard } from './FlightsCard/FlightsCard'
import { flightsService, DEFAULT_PAGE_SIZE } from '../../services/flights.service'
import { trackingService } from '../../services/tracking.service'
import { useRequest } from '../../hooks/useRequest'
import { useDebounce } from '../../hooks/useDebounce'
import { useNow } from '../../hooks/useNow'
import { useTrackedIds } from '../../hooks/useTrackedFlights'
import { timeAgo } from '../../utils/format'
import { EmptyState, ErrorState, Skeleton } from '../../components/StateView/StateView'
import type { AirportCode, FlightStage, FlightStatus } from '../../data/dto'

const STATUSES: FlightStatus[] = ['Scheduled', 'Boarding', 'Delayed', 'Departed', 'Landed', 'Cancelled', 'Diverted']

export function Flights() {
    const { airport, setAirport } = useAirport()
    const [stage, setStage] = useState<FlightStage>('Departure')
    const [status, setStatus] = useState<FlightStatus | ''>('')
    const [search, setSearch] = useState('')
    const [page, setPage] = useState(1)
    const debouncedSearch = useDebounce(search.trim())
    const trackedIds = useTrackedIds()
    const now = useNow()

    // A new airport starts with an unfiltered flight board.
    useEffect(() => { setPage(1); setStatus(''); setSearch('') }, [airport])

    const { data, error, loading, updatedAt, reload } = useRequest(
        (signal) => flightsService.search({
            airport,
            stage,
            status: status || undefined,
            search: debouncedSearch || undefined,
            page,
            pageSize: DEFAULT_PAGE_SIZE,
        }, signal),
        [airport, stage, status, debouncedSearch, page],
        { refreshMs: 60_000 },
    )

    // Any filter change -> back to page 1
    function withReset<T>(setter: (v: T) => void) {
        return (v: T) => { setter(v); setPage(1) }
    }

    // Never display stale BTS rows while KSC is being fetched (or vice versa).
    const flights = (data ?? []).filter((f) => f.airportCode === airport && f.stage === stage)
    // Backend returns a plain array without total, so a full page means "maybe more"
    const hasNext = flights.length === DEFAULT_PAGE_SIZE

    return <div className='container'>
        <div className={styles.flights}>

            <div className={styles.head}>
                <h2 className={styles.flightsTitle}>Flights:</h2>
                <div className={styles.updateTools}>
                    <span className={styles.updated}>
                        {error ? '● Offline' : `● API data • checked ${timeAgo(updatedAt, now)}`}
                    </span>
                    <button type="button" onClick={reload} disabled={loading} className={styles.updateButton}>
                        {loading ? '↻ Updating…' : '↻ Update'}
                    </button>
                </div>
            </div>

            <div className={styles.filters}>
                <div className={styles.segment}>
                    {(['BTS', 'KSC'] as AirportCode[]).map((a) => (
                        <button key={a}
                            className={a === airport ? styles.segmentActive : ''}
                            onClick={() => withReset(setAirport)(a)}>
                            {a === 'BTS' ? 'Bratislava (BTS)' : 'Košice (KSC)'}
                        </button>
                    ))}
                </div>

                <div className={styles.segment}>
                    {(['Departure', 'Arrival'] as FlightStage[]).map((s) => (
                        <button key={s}
                            className={s === stage ? styles.segmentActive : ''}
                            onClick={() => withReset(setStage)(s)}>
                            {s === 'Departure' ? 'Departures' : 'Arrivals'}
                        </button>
                    ))}
                </div>

                <input
                    className={styles.search}
                    value={search}
                    onChange={(e) => withReset(setSearch)(e.target.value)}
                    placeholder="Flight number (FR9305), airline or airport…"
                    aria-label="Search by flight number, airline or airport"
                />

                <select
                    className={styles.select}
                    value={status}
                    onChange={(e) => withReset(setStatus)(e.target.value as FlightStatus | '')}
                >
                    <option value="">All statuses</option>
                    {STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
                </select>
            </div>

            <div className={styles.flightsRow}>
                {loading && !data && <Skeleton count={6} height={230} />}

                {error && <ErrorState message={error} onRetry={reload} />}

                {data && !loading && !error && flights.length === 0 && (
                    <EmptyState title="No flights found">
                        <p>No {airport} {stage.toLowerCase()} flights match. Try Update, another date or check the parser.</p>
                    </EmptyState>
                )}

                {!error && flights.map((flight) => (
                    <FlightCard
                        key={flight.id}
                        flight={flight}
                        tracked={trackedIds.includes(flight.id)}
                        onToggleTrack={(id) => trackingService.toggle(id)}
                    />
                ))}
            </div>

            {(page > 1 || hasNext) && (
                <div className={styles.pagination}>
                    <button disabled={page === 1 || loading} onClick={() => setPage((p) => p - 1)}>← Prev</button>
                    <span>Page {page}</span>
                    <button disabled={!hasNext || loading} onClick={() => setPage((p) => p + 1)}>Next →</button>
                </div>
            )}

        </div>
    </div>
}