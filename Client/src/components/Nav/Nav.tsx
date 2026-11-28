import { Link } from 'react-router-dom'
import styles from './Nav.module.css'

export function Nav() {
    return <nav className={styles.nav}>
        <Link to="/">Home</Link>
        <Link to="/flights">Flights</Link>
        <Link to="/ticket">My Ticket</Link>
        <Link to="/assistant">AI Assistant</Link>
      </nav>
}
