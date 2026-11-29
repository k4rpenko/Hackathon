import { useState } from 'react'
import styles from './Guide.module.css'
import { BTS_GUIDE_TABS, KSC_GUIDE_TABS, type GuideTabId } from '../../../data/static/guide.data'
import type { AirportCode, AirportFact } from '../../../data/dto'
import { factText, factTrust, isDisruption, isGeneral, isTransit } from '../../../utils/facts'
import { ErrorState, Skeleton } from '../../../components/StateView/StateView'
import { BrandGroup, BrandLogo, airportBrand, cityTransportBrand, type BrandId } from '../../../components/BrandLogo'

interface GuideProps {
  airport: AirportCode
  facts: AirportFact[]
  loading: boolean
  error: string | null
  onRetry: () => void
}

function transportBrands(name: string, airport: string): BrandId[] {
  const label = name.toLowerCase()
  if (label.includes('zssk') || label.includes('regiojet') || label.includes('train')) return ['zssk', 'regiojet']
  if (label.includes('flixbus') || label.includes('slovak lines') || label.includes('intercity')) return ['flixbus', 'slovaklines']
  if (label.includes('bolt') || label.includes('taxi')) return ['bolt']
  return [cityTransportBrand(airport)]
}

// Always use the airport selected in Home, not a tab-hardcoded BTS/KSC choice.
function selectFacts(tab: GuideTabId, facts: AirportFact[]) {
  switch (tab) {
    case 'departure':
      return { rules: facts.filter(f => isGeneral(f) && f.stage === 'Departure'), transport: facts.filter(f => isTransit(f) && f.stage === 'Departure') }
    case 'disruption':
      return { rules: facts.filter(isDisruption), transport: [] }
    case 'arrival':
      return { rules: facts.filter(f => isGeneral(f) && f.stage === 'Arrival'), transport: facts.filter(f => isTransit(f) && f.stage === 'Arrival') }
  }
}

export function Guide({ airport, facts, loading, error, onRetry }: GuideProps) {
  const [activeId, setActiveId] = useState<GuideTabId>('departure')
  const tabs = airport === 'KSC' ? KSC_GUIDE_TABS : BTS_GUIDE_TABS
  const tab = tabs.find(t => t.id === activeId) ?? tabs[0]
  const { rules, transport } = selectFacts(activeId, facts.filter(f => f.airportCode === airport))

  const unsure = rules.filter((r) => factTrust(r.value).tone !== 'ok').length

  return (
    <div className={styles.guide}>
      {/* tabs */}
      <div className={styles.tabs}>
        {tabs.map((t) => (
          <button
            key={t.id}
            className={`${styles.tab} ${t.id === activeId ? styles.tabActive : ''}`}
            onClick={() => setActiveId(t.id)}
          >
            {t.label}
          </button>
        ))}
      </div>

      {/* rules: GET /api/airport/facts */}
      <section className={styles.block}>
        <div className={styles.blockHead}>
          <h3 className={styles.blockTitle}>{tab.rulesTitle}</h3>
          {!loading && !error && rules.length > 0 && (
            unsure > 0
              ? <span className={`${styles.verified} ${styles.warn}`}>⚠ {unsure} need checking</span>
              : <span className={styles.verified}>✓ Verified • Official sources</span>
          )}
        </div>

        {loading && <div className={styles.rules}><Skeleton count={3} height={44} /></div>}
        {error && <ErrorState message={error} onRetry={onRetry} />}
        {!loading && !error && rules.length === 0 && (
          <p className={styles.empty}>No verified facts yet. The data parser may still be collecting them.</p>
        )}

        {!loading && !error && rules.length > 0 && (
          <ul className={styles.rules}>
            {rules.map((r) => {
              const trust = factTrust(r.value)
              return (
                <li key={r.key} className={styles.rule}>
                  <span className={styles.ruleBrand}><BrandLogo brand={airportBrand(airport)} size="mini" /></span>
                  <div>
                    <h4 className={styles.ruleTitle}>
                      {r.value.title ?? r.key}
                      {trust.tone !== 'ok' && (
                        <span className={`${styles.badge} ${styles[trust.tone]}`}>{trust.label}</span>
                      )}
                    </h4>
                    <p className={styles.ruleText}>{factText(r.value)}</p>
                  </div>
                </li>
              )
            })}
          </ul>
        )}
      </section>

      {/* services: static for now */}
      <section className={styles.block}>
        <div className={styles.blockHead}>
          <h3 className={styles.blockTitle}>{tab.servicesTitle}</h3>
          <span className={styles.location}>{tab.servicesLocation}</span>
        </div>

        <div className={styles.services}>
          {tab.services.map((s) => (
            <div key={s.title} className={`${styles.service} ${s.badge === 'check' ? styles.serviceWarn : ''}`}>
              <div className={styles.serviceTop}>
                <span className={styles.serviceBrand}><BrandLogo brand={airportBrand(airport)} size="mini" /></span>
                <span className={`${styles.badge} ${styles[s.badge]}`}>{s.badgeText}</span>
              </div>
              <h4 className={styles.serviceTitle}>{s.title}</h4>
              {s.warning
                ? <p className={styles.serviceWarning}>{s.warning}</p>
                : <p className={styles.serviceSubtitle}>{s.subtitle}</p>}
              <p className={styles.serviceInfo}>{s.info}</p>
            </div>
          ))}
        </div>
      </section>

      {/* transport: transit facts from the API, or static alternatives */}
      <section className={styles.block}>
        <div className={styles.blockHead}>
          <h3 className={styles.blockTitle}>{tab.transportTitle}</h3>
        </div>

        <div className={styles.transport}>
          {loading && !tab.staticTransport && <Skeleton count={2} height={180} />}

          {!loading && !tab.staticTransport && transport.length === 0 && (
            <p className={styles.empty}>No transport data yet.</p>
          )}

          {!loading && transport.map((f) => {
            const trust = factTrust(f.value)
            return (
              <div key={f.key} className={styles.transportCard}>
                <div className={styles.transportCardTop}>
                  <span className={`${styles.transportLabel} ${f.value.route ? styles.transportLabelAccent : ''}`}>
                    {f.value.route ? `Line ${f.value.route}` : 'Info'}
                  </span>
                  <BrandLogo brand={cityTransportBrand(airport)} size="mini" />
                </div>
                <h4 className={styles.transportTitle}>{f.value.title ?? f.key}</h4>

                {f.value.claims ? (
                  f.value.claims.map((c, i) => (
                    <div key={i} className={styles.option}>
                      <span className={styles.sourceNumber}>{i + 1}</span>
                      <div>
                        <p className={styles.optionTitle}>Source {i + 1}</p>
                        <p className={styles.optionText}>{c.text}</p>
                      </div>
                    </div>
                  ))
                ) : (
                  <div className={styles.option}>
                    <span className={styles.optionBrand}><BrandLogo brand={cityTransportBrand(airport)} size="mini" /></span>
                    <div>
                      {f.value.durationMinutes && (
                        <p className={styles.optionTitle}>~{f.value.durationMinutes} min</p>
                      )}
                      <p className={styles.optionText}>{f.value.text}</p>
                    </div>
                  </div>
                )}

                {f.value.advice && <p className={styles.advice}>{f.value.advice}</p>}

                <span className={`${styles.trust} ${styles[trust.tone]}`}>
                  {trust.tone === 'ok' ? '✓' : '⚠'} {trust.label}
                </span>
              </div>
            )
          })}

          {tab.staticTransport?.map((c) => (
            <div key={c.title} className={styles.transportCard}>
              <div className={styles.transportCardTop}>
                <span className={`${styles.transportLabel} ${c.labelAccent ? styles.transportLabelAccent : ''}`}>
                  {c.label}
                </span>
                <BrandGroup brands={transportBrands(c.title, airport)} size="mini" />
              </div>
              <h4 className={styles.transportTitle}>{c.title}</h4>

              {c.options.map((o) => (
                <div key={o.title} className={styles.option}>
                  <span className={styles.optionBrand}><BrandGroup brands={transportBrands(o.title, airport)} size="mini" /></span>
                  <div>
                    <p className={styles.optionTitle}>{o.title}</p>
                    <p className={styles.optionText}>{o.text}</p>
                  </div>
                </div>
              ))}

              {c.action.offline ? (
                <span className={styles.offline}>● {c.action.text}</span>
              ) : (
                <a className={styles.action} href={c.action.href} target="_blank" rel="noopener noreferrer">
                  {c.action.text}
                </a>
              )}
            </div>
          ))}
        </div>
      </section>
    </div>
  )
}