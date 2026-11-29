import { useEffect, useRef, useState, type FormEvent } from 'react'
import type { FlightMatchDto } from '../../../data/dto'
import { assistantService } from '../../../services/assistant.service'
import { ApiError } from '../../../services/api/http'
import { airportTime } from '../../../utils/assistant'
import { useAirport } from '../../../context/AirportContext'
import styles from './Blocks.module.css'

const TODAY = () => new Intl.DateTimeFormat('sv-SE', { timeZone: 'Europe/Bratislava', year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date())
type Lookup = { number: string; airport: 'BTS' | 'KSC'; stage: 'Departure' | 'Arrival'; date: string }

/** Direct flight-number lookup. Unlike general chat, it queries the verified flight index. */
export function FlightLookup({ onAsk, disabled }: { onAsk: (text: string) => void; disabled?: boolean }) {
  const [number, setNumber] = useState('')
  const { airport, setAirport } = useAirport()
  const [stage, setStage] = useState<'Departure' | 'Arrival'>('Arrival')
  const [date, setDate] = useState(TODAY)
  const [matches, setMatches] = useState<FlightMatchDto[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [lastQuery, setLastQuery] = useState<Lookup | null>(null)
  const [checkedAt, setCheckedAt] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)
  const [open, setOpen] = useState(false)
  const controllerRef = useRef<AbortController | null>(null)
  const sequenceRef = useRef(0)

  useEffect(() => () => controllerRef.current?.abort(), [])
  useEffect(() => {
    // Do not display results from another airport after the global switch.
    controllerRef.current?.abort()
    ++sequenceRef.current
    setMatches(null)
    setLastQuery(null)
    setCheckedAt(null)
    setError(null)
    setOpen(false)
    setLoading(false)
  }, [airport])

  async function search(query: Lookup) {
    controllerRef.current?.abort()
    const controller = new AbortController()
    const sequence = ++sequenceRef.current
    controllerRef.current = controller
    setLoading(true)
    setOpen(true)
    setError(null)
    setMatches(null)
    setLastQuery(query)
    try {
      const result = await assistantService.findFlights(query, controller.signal)
      if (sequence !== sequenceRef.current || controller.signal.aborted) return
      setMatches(result)
      setCheckedAt(new Date().toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' }))
    } catch (err) {
      if (controller.signal.aborted || sequence !== sequenceRef.current) return
      setError(err instanceof ApiError && err.status === 429
        ? 'Too many requests. Try again in a minute.'
        : err instanceof Error ? err.message : 'Flight search failed.')
    } finally {
      if (sequence === sequenceRef.current && !controller.signal.aborted) setLoading(false)
    }
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    const normalized = number.trim().toUpperCase().replace(/\s+/g, '')
    if (!/^[A-Z0-9]{2,3}[0-9][A-Z0-9]{1,9}$/.test(normalized)) {
      setError('Enter a valid flight number (for example, FR9305).')
      setOpen(true)
      return
    }
    if (!date) { setError('Choose a flight date.'); setOpen(true); return }
    void search({ number: normalized, airport, stage, date })
  }

  return (
    <div className={styles.flightLookup}>
      <div className={styles.lookupTop}>
        <strong>✈ Find your flight</strong>
        <span>Search the airport's flight records</span>
      </div>
      <form className={styles.lookupForm} onSubmit={submit}>
        <input aria-label="Flight number" placeholder="Flight no. · FR9305" value={number}
          onChange={event => setNumber(event.target.value)} maxLength={14} autoComplete="off" className={styles.lookupInput} />
        <select aria-label="Airport" value={airport} onChange={event => setAirport(event.target.value as 'BTS' | 'KSC')} className={styles.lookupSelect}>
          <option value="BTS">BTS</option><option value="KSC">KSC</option>
        </select>
        <select aria-label="Flight direction" value={stage} onChange={event => setStage(event.target.value as 'Departure' | 'Arrival')} className={styles.lookupSelect}>
          <option value="Arrival">Arrival</option><option value="Departure">Departure</option>
        </select>
        <input aria-label="Flight date" type="date" value={date} onChange={event => setDate(event.target.value)} className={styles.lookupDate} />
        <button type="submit" className={`${styles.btn} ${styles.btnPrimary}`} disabled={loading || disabled}>Search</button>
        <button type="button" className={styles.btn} onClick={() => lastQuery && void search(lastQuery)} disabled={loading || disabled || !lastQuery} title="Reload the last flight search from the server">↻ Update</button>
      </form>
      {open && <div className={styles.lookupResult} aria-live="polite">
        {loading && <span>Checking the flight database…</span>}
        {error && <span className={styles.lookupError} role="alert">{error}</span>}
        {matches !== null && matches.length === 0 && <span>No matching flights in {lastQuery?.airport} on {lastQuery?.date}. Try the other direction, airport or date.</span>}
        {matches !== null && matches.length > 0 && <>
          <span>{matches.length} matching flight{matches.length === 1 ? '' : 's'}{checkedAt ? ` · checked ${checkedAt}` : ''}. Select a flight to ask AI:</span>
          <div className={styles.lookupMatches}>
            {matches.map(flight => <button type="button" key={flight.id} className={styles.chip} disabled={disabled} onClick={() => onAsk(`${flight.number} ${flight.date} ${flight.airport} ${flight.stage.toLowerCase()}`)}>
              <strong>{flight.number}</strong> · {flight.stage} · {flight.otherAirport} · {airportTime(flight.scheduledAtUtc)}
            </button>)}
          </div>
        </>}
      </div>}
    </div>
  )
}
