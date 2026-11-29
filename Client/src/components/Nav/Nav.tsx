import { NavLink, useNavigate } from 'react-router-dom'
import styles from './Nav.module.css'
import { useAuth } from '../../hooks/useAuth'
import { authService } from '../../services/auth.service'

export function Nav() {
    const { isAuthenticated } = useAuth()
    const navigate = useNavigate()
    const cls = ({ isActive }: { isActive: boolean }) => (isActive ? styles.active : undefined)

    async function logout() {
        await authService.logout()
        navigate('/')
    }

    return <nav className={styles.nav}>
        <NavLink to="/" end className={cls}>Home</NavLink>
        <NavLink to="/flights" className={cls}>Flights</NavLink>
        <NavLink to="/ticket" className={cls}>My Ticket</NavLink>
        <NavLink to="/assistant" className={cls}>AI Assistant</NavLink>
        {isAuthenticated
            ? <button className={styles.authBtn} onClick={logout}>Log out</button>
            : <NavLink to="/auth" className={styles.authBtn}>Sign in</NavLink>}
      </nav>
}