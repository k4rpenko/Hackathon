import { useAirport } from '../../context/AirportContext'
import type { AirportCode } from '../../data/dto'
import styles from './AirportSelector.module.css'

const OPTIONS: { code: AirportCode; name: string }[] = [
  { code: 'BTS', name: 'Bratislava' },
  { code: 'KSC', name: 'Košice' },
]

type Props = { compact?: boolean }

/** One selector controlling the home, flights, guide, weather and assistant. */
export function AirportSelector({ compact = false }: Props) {
  const { airport, setAirport } = useAirport()
  return (
    <div className={`${styles.wrapper} ${compact ? styles.compact : ''}`}>
      <span className={styles.label}>Airport</span>
      <div role="group" aria-label="Choose your airport" className={styles.options}>
        {OPTIONS.map(({ code, name }) => (
          <button key={code} type="button" aria-pressed={airport === code}
            className={`${styles.option} ${airport === code ? styles.selected : ''}`}
            onClick={() => setAirport(code)}>
            <span className={styles.name}>{name}</span>
            <span className={styles.code}>{code}</span>
          </button>
        ))}
      </div>
    </div>
  )
}
