import { useState } from 'react'
import type { DelayPlanDto, WaitingOptionDto } from '../../../data/dto'
import { TRIGGER_LABEL, WAITING_KIND } from '../../../utils/assistant'
import { FreshnessPill, SourceList } from './SourceList'
import { BrandLogo } from './BrandLogo'
import styles from './Blocks.module.css'

const VISIBLE_STEPS = 3

// Open first, unknown hours next, closed last.
function rank(p: WaitingOptionDto) {
  return p.openNow === true ? 0 : p.openNow == null ? 1 : 2
}

function OpenPill({ open }: { open: boolean | null | undefined }) {
  if (open == null) return null
  return open
    ? <span className={`${styles.pill} ${styles.ok}`}>● Open now</span>
    : <span className={`${styles.pill} ${styles.neutral}`}>○ Closed now</span>
}

export function DelayPlanBlock({ plan }: { plan: DelayPlanDto }) {
  const [allSteps, setAllSteps] = useState(false)
  const places = [...plan.places].sort((a, b) => rank(a) - rank(b))
  const steps = allSteps ? plan.steps : plan.steps.slice(0, VISIBLE_STEPS)
  const tone = plan.trigger === 'cancelled' ? styles.bad : plan.trigger === 'requested' ? styles.accent : styles.warn

  return (
    <section className={styles.block}>
      <div className={styles.blockHead}>
        <h4 className={styles.blockTitle}>Where to wait · {plan.airport}</h4>
        <span className={`${styles.pill} ${tone}`}>
          {TRIGGER_LABEL[plan.trigger] ?? plan.trigger}
          {plan.delayMinutes ? ` · +${plan.delayMinutes} min` : ''}
        </span>
      </div>

      <div className={styles.operatorStrip}>
        <BrandLogo brand={plan.airport === 'KSC' ? 'dpmk' : 'dpb'} />
        <span>City transport options near the airport</span>
      </div>

      {!plan.confirmed && plan.caveat && <p className={styles.caveat}>⚠ {plan.caveat}</p>}

      {places.map((p) => {
        const kind = WAITING_KIND[p.kind] ?? { icon: '📍', label: p.kind }
        return (
          <article key={p.name} className={`${styles.item} ${p.openNow === false ? styles.itemDim : ''}`}>
            <div className={styles.itemHead}>
              <h5 className={styles.itemTitle}>{kind.icon} {p.name}</h5>
              <OpenPill open={p.openNow} />
            </div>
            <div className={styles.chips}>
              <span className={`${styles.pill} ${styles.neutral}`}>{kind.label}</span>
              <FreshnessPill value={p.status} />
            </div>
            <div className={styles.meta}>
              <span><b>Where:</b> {p.location}</span>
              <span><b>Access:</b> {p.access}</span>
              {p.hours && <span><b>Hours:</b> {p.hours}</span>}
              {p.note && <span>{p.note}</span>}
            </div>
            <SourceList sources={p.sources} />
          </article>
        )
      })}

      {plan.steps.length > 0 && (
        <>
          <h4 className={styles.blockTitle} style={{ margin: '14px 0 8px' }}>What to do</h4>
          <ol className={styles.steps}>
            {steps.map((s, i) => (
              <li key={i} className={styles.step}>
                <span className={styles.stepNum}>{i + 1}</span>
                <span>
                  {s.text}
                  <br />
                  <a className={styles.stepSource} href={s.source.url} target="_blank" rel="noopener noreferrer">
                    {s.source.publisher} · {s.source.title} ↗
                  </a>
                </span>
              </li>
            ))}
          </ol>
          {plan.steps.length > VISIBLE_STEPS && (
            <button type="button" className={styles.linkBtn} onClick={() => setAllSteps((v) => !v)}>
              {allSteps ? 'Show less' : `All steps (${plan.steps.length})`}
            </button>
          )}
        </>
      )}
    </section>
  )
}