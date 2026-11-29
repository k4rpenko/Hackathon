import { Link } from 'react-router-dom'
import styles from './Ticket.module.css'
import { TicketList } from './TicketList/TicketList'
import { flightsService } from '../../services/flights.service'
import { trackingService } from '../../services/tracking.service'
import { useRequest } from '../../hooks/useRequest'
import { useTrackedIds } from '../../hooks/useTrackedFlights'
import { useAuth } from '../../hooks/useAuth'
import { EmptyState, ErrorState, Skeleton } from '../../components/StateView/StateView'
import { ApiError } from '../../services/api/http'

export function Ticket() {
    const ids = useTrackedIds()
    const { user } = useAuth()

    // GET /api/airport/flights/{id} for every tracked flight
    const { data, error, loading, reload } = useRequest(
        async (signal) => {
            const results = await Promise.allSettled(ids.map((id) => flightsService.getById(id, signal)))
            // Flight removed from the DB (404) -> forget it
            results.forEach((r, i) => {
                if (r.status === 'rejected' && r.reason instanceof ApiError && r.reason.status === 404) {
                    trackingService.remove(ids[i])
                }
            })
            const failed = results.find((r) => r.status === 'rejected' && !(r.reason instanceof ApiError && r.reason.status === 404))
            if (failed && failed.status === 'rejected') throw failed.reason
            return results.flatMap((r) => (r.status === 'fulfilled' ? [r.value] : []))
        },
        [ids.join(',')],
        { enabled: ids.length > 0, refreshMs: 60_000 },
    )

    return <div className='container'>
        <div className={styles.tickets}>

            <h2 className={styles.ticketsTitle}>My tickets:</h2>

            <div className={styles.ticketsRow}>
                {ids.length === 0 && (
                    <EmptyState title="No tracked flights yet">
                        <p>Open <Link to="/flights" className={styles.link}>Flights</Link> and press “Track flight”.</p>
                    </EmptyState>
                )}

                {ids.length > 0 && loading && !data && <Skeleton count={ids.length} height={240} />}

                {ids.length > 0 && error && !data && <ErrorState message={error} onRetry={reload} />}

                {ids.length > 0 && data?.filter((f) => ids.includes(f.id)).map((flight) => (
                    <TicketList
                        key={flight.id}
                        flight={flight}
                        passenger={user}
                        onRemove={(id) => trackingService.remove(id)}
                    />
                ))}
            </div>

        </div>
    </div>
}