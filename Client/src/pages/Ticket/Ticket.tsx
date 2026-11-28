import { TICKETS } from '../../services/myTickets.data'
import styles from './Ticket.module.css'
import { TicketList, type Ticket as TicketType } from './TicketList/TicketList'

export function Ticket() {
    return <div className='container'>
        <div className={styles.tickets}>

            <h2 className={styles.ticketsTitle}>My tickets:</h2>

            <div className={styles.ticketsRow}>
                {TICKETS.map((ticket: TicketType) => (
                <TicketList key={ticket.id} {...ticket} />
                ))}
            </div>

        </div>
    </div>
}
