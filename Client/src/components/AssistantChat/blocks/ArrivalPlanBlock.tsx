import type { ArrivalPlanDto } from '../../../data/dto'
import { SourceList } from './SourceList'
import { BrandLogo } from './BrandLogo'
import styles from './Blocks.module.css'

export function ArrivalPlanBlock({ plan }: { plan: ArrivalPlanDto }) {
  return (
    <section className={styles.block}>
      <div className={styles.blockHead}>
        <h4 className={styles.blockTitle}>From {plan.airport} to {plan.city}</h4>
        {plan.duration && <span className={`${styles.pill} ${styles.neutral}`}>⏱ {plan.duration}</span>}
      </div>

      <div className={styles.providerGrid}>
        <div className={styles.providerCard}>
          <BrandLogo brand={plan.airport === 'KSC' ? 'dpmk' : 'dpb'} />
          <strong>Public transport · Bus {plan.route}</strong>
          <span>From {plan.origin} to {plan.station}</span>
        </div>
        <div className={styles.providerCard}>
          <BrandLogo brand="bolt" />
          <strong>Taxi · Bolt</strong>
          <span>{plan.pickup || 'See pickup instructions in the Bolt app'}</span>
        </div>
      </div>

      <div className={styles.route} aria-label="Route schematic, not to scale">
        <span className={styles.routeDot} /> {plan.origin}
        <span className={styles.routeLine} />
        <span className={styles.routeDot} /> {plan.station}
      </div>

      <div className={styles.meta}>
        <span><b>Bus:</b> {plan.route}</span>
        <span><b>Ticket:</b> {plan.ticket}</span>
        {plan.pickup && <span><b>Taxi pickup:</b> {plan.pickup}</span>}
      </div>

      <div className={styles.actions}>
        <a className={`${styles.btn} ${styles.btnPrimary}`} href={plan.timetableUrl} target="_blank" rel="noopener noreferrer"><BrandLogo brand={plan.airport === 'KSC' ? 'dpmk' : 'dpb'} compact /> Timetable ↗</a>
        {plan.nightTimetableUrl && (
          <a className={styles.btn} href={plan.nightTimetableUrl} target="_blank" rel="noopener noreferrer">🌙 Night buses ↗</a>
        )}
        <a className={styles.btn} href={plan.boltUrl} target="_blank" rel="noopener noreferrer"><BrandLogo brand="bolt" compact /> Open Bolt ↗</a>
        {plan.airportTaxiUrl && (
          <a className={styles.btn} href={plan.airportTaxiUrl} target="_blank" rel="noopener noreferrer">Airport taxi ↗</a>
        )}
      </div>

      {plan.showHotels && plan.hotels.length > 0 && (
        <>
          <h4 className={styles.blockTitle} style={{ margin: '14px 0 8px' }}>Hotels nearby</h4>
          <div className={styles.chips}>
            {plan.hotels.map((h) => (
              <a key={h.url} className={styles.chip} href={h.url} target="_blank" rel="noopener noreferrer">{h.name} ↗</a>
            ))}
          </div>
        </>
      )}

      <SourceList sources={plan.sources} />
    </section>
  )
}