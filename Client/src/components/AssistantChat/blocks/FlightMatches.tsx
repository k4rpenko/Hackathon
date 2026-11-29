import type { FlightMatchDto } from '../../../data/dto'
import { airportTime } from '../../../utils/assistant'
import styles from './Blocks.module.css'

interface Props {
  matches: FlightMatchDto[]
  disabled?: boolean
  onPick: (query: string) => void
}

/** Several flights matched: let the passenger pick one, then re-ask with number + date + airport. */
export function FlightMatches({ matches, disabled, onPick }: Props) {
  if (!matches.length) return null
  return (
    <div className={styles.chips} style={{ marginTop: 10 }}>
      {matches.map((m) => (
        <button
          key={m.id}
          type="button"
          className={styles.chip}
          disabled={disabled}
          onClick={() => onPick(`${m.number} ${m.date} ${m.airport} ${m.stage.toLowerCase()}`)}
        >
          {m.number} · {m.stage === 'Departure' ? `${m.airport} → ${m.otherAirport}` : `${m.otherAirport} → ${m.airport}`}
          <br />
          <span className={styles.muted}>{m.date} · {airportTime(m.scheduledAtUtc)}</span>
        </button>
      ))}
    </div>
  )
}