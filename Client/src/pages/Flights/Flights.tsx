import { FLIGHTS } from '../../services/flights.data'
import styles from './Flights.module.css'
import { FlightCard, type Flight } from './FlightsCard/FlightsCard'

export function Flights() {
    return <div className='container'>
        <div className={styles.flights}>

            <h2 className={styles.flightsTitle}>Flights:</h2>

            <div className={styles.flightsRow}>
                {FLIGHTS.map((flight: Flight) => (
                <FlightCard key={flight.id} {...flight} />
                ))}
            </div>

        </div>
    </div>
}
