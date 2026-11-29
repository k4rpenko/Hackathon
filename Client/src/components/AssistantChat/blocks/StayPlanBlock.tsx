import { useState } from 'react'
import type { StayPlanDto, TransportChoiceDto } from '../../../data/dto'
import { airportTime } from '../../../utils/assistant'
import { FreshnessPill, SourceList } from './SourceList'
import { BrandLogo } from './BrandLogo'
import styles from './Blocks.module.css'

const MODE_ICON: Record<string, string> = { bus: '🚌', taxi: '🚕' }

export function StayPlanBlock({ plan }: { plan: StayPlanDto }) {
  const [stayId, setStayId] = useState(plan.stays[0]?.id)
  const [mode, setMode] = useState<string>('bus')

  if (!plan.stays.length) return null

  const stay = plan.stays.find((s) => s.id === stayId) ?? plan.stays[0]
  const options: TransportChoiceDto[] = plan.transportByStay[stay.id] ?? []
  const transport = options.find((o) => o.mode === mode) ?? options[0]
  const eta = airportTime(plan.landingEtaUtc)

  return (
    <section className={styles.block}>
      <div className={styles.blockHead}>
        <h4 className={styles.blockTitle}>
          {plan.trigger === 'arrival' ? 'Places to stay after landing' : 'Where to spend the night'} · {plan.airportName}
        </h4>
        <span className={styles.counter}>{plan.stays.indexOf(stay) + 1}/{plan.stays.length}</span>
      </div>

      {eta && (
        <p className={styles.muted} style={{ marginBottom: 8 }}>
          Expected landing {eta}{plan.etaSource ? ` · ${plan.etaSource}` : ''}
        </p>
      )}

      <div className={styles.stays} role="radiogroup" aria-label="Stays">
        {plan.stays.map((s) => (
          <button
            key={s.id}
            type="button"
            role="radio"
            aria-checked={s.id === stay.id}
            className={`${styles.stay} ${s.id === stay.id ? styles.stayActive : ''}`}
            onClick={() => setStayId(s.id)}
          >
            <HotelPhoto src={s.photoUrl} alt={s.name} />
            <span className={styles.stayBody}>
              <span className={styles.stayName}>{s.name}</span>
              {s.photoUrl && s.photoCredit && <span className={styles.photoCredit}>{s.photoCredit}</span>}
              <span className={styles.chips}>
                <span className={`${styles.pill} ${styles.neutral}`}>{s.type}</span>
                <FreshnessPill value={s.status} />
              </span>
            </span>
          </button>
        ))}
      </div>

      {options.length > 0 && (
        <>
          <div className={styles.chips} style={{ marginTop: 12 }} role="radiogroup" aria-label="Transport">
            {options.map((o) => (
              <button
                key={o.mode}
                type="button"
                role="radio"
                aria-checked={transport?.mode === o.mode}
                className={`${styles.chip} ${transport?.mode === o.mode ? styles.chipActive : ''}`}
                onClick={() => setMode(o.mode)}
              >
                {MODE_ICON[o.mode] ?? '➜'} {o.mode === 'bus' ? 'Bus' : o.mode === 'taxi' ? 'Taxi' : o.mode}
              </button>
            ))}
          </div>

          {transport && (
            <div className={styles.item} style={{ marginTop: 10 }}>
              <div className={styles.providerRow}>
                {transport.mode === 'taxi'
                  ? <BrandLogo brand="bolt" />
                  : <BrandLogo brand={plan.airport === 'KSC' ? 'dpmk' : 'dpb'} />}
                <span>{transport.mode === 'taxi' ? 'Ride-hailing' : 'Official public transport operator'}</span>
              </div>
              <div className={styles.route} aria-label="Route schematic, not to scale">
                <span className={styles.routeDot} /> {plan.airport}
                <span className={`${styles.routeLine} ${transport.mode === 'taxi' ? styles.routeLineDashed : ''}`} />
                {transport.stop && <><span className={styles.routeDot} /> {transport.stop}
                  <span className={`${styles.routeLine} ${transport.mode === 'taxi' ? styles.routeLineDashed : ''}`} /></>}
                <span className={styles.routeDot} /> {stay.name}
              </div>
              <p className={styles.muted}>Schematic, not to scale</p>

              <div className={styles.itemHead} style={{ marginTop: 8 }}>
                <h5 className={styles.itemTitle}>{transport.label}</h5>
                <FreshnessPill value={transport.status} />
              </div>
              <div className={styles.meta}>
                {transport.route && <span><b>Route:</b> {transport.route}</span>}
                {transport.stop && <span><b>{transport.mode === 'taxi' ? 'Pickup' : 'Stop'}:</b> {transport.stop}</span>}
                {transport.note && <span>{transport.note}</span>}
              </div>
              <div className={styles.actions}>
                <a className={`${styles.btn} ${styles.btnPrimary}`} href={transport.actionUrl} target="_blank" rel="noopener noreferrer">
                  {transport.mode === 'taxi'
                    ? <><BrandLogo brand="bolt" compact /> Open Bolt ↗</>
                    : <><BrandLogo brand={plan.airport === 'KSC' ? 'dpmk' : 'dpb'} compact /> Timetable ↗</>}
                </a>
                <a className={styles.btn} href={transport.directionsUrl} target="_blank" rel="noopener noreferrer">Route in maps ↗</a>
                <a className={styles.btn} href={stay.bookingUrl} target="_blank" rel="noopener noreferrer"><BrandLogo brand="booking" compact /> View on Booking ↗</a>
              </div>
              <SourceList sources={transport.sources} />
            </div>
          )}
        </>
      )}

      <div className={styles.bookingPartner}>
        <BrandLogo brand="booking" />
        <span>Compare rooms, prices and availability on Booking.com. No booking is made in GateGuide.</span>
      </div>
      <SourceList sources={stay.sources} />
      <p className={styles.muted} style={{ marginTop: 10 }}>{plan.disclaimer}</p>
    </section>
  )
}

function HotelPhoto({ src, alt }: { src?: string | null; alt: string }) {
  const [error, setError] = useState(false)
  if (!src || error || !src.startsWith('https://')) {
    return <span className={styles.stayPhoto} aria-label={`Photo unavailable for ${alt}`}>🏨</span>
  }
  return <img className={styles.stayPhoto} src={src} alt={`Photo of ${alt}`} loading="lazy" decoding="async" referrerPolicy="no-referrer" onError={() => setError(true)} />
}
