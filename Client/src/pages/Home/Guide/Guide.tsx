import { useState } from 'react'
import styles from './Guide.module.css'
import { GUIDE_TABS, type GuideTabId } from '../../../data/static/guide.data'
import type { AirportFact } from '../../../data/dto'
import { factText, factTrust, isDisruption, isGeneral, isTransit } from '../../../utils/facts'
import { ErrorState, Skeleton } from '../../../components/StateView/StateView'

interface GuideProps {
  btsFacts: AirportFact[] | null
  kscFacts: AirportFact[] | null
  loading: boolean
  error: string | null
  onRetry: () => void
}

function iconFor(key: string): string {
  if (key.includes('hours')) return '🕐'
  if (key.includes('arrive')) return '⏱'
  if (key.includes('security') || key.includes('medicines')) return '🛡'
  if (key.includes('parking')) return '🅿'
  if (key.includes('pets')) return '🐾'
  if (key.includes('terminal')) return '🏢'
  if (key.includes('disruption')) return '⚖'
  if (key.includes('tickets')) return '🎫'
  if (key.includes('transit')) return '🚌'
  return 'ℹ'
}

// Which facts go into which tab
function selectFacts(tab: GuideTabId, bts: AirportFact[], ksc: AirportFact[]) {
  switch (tab) {
    case 'departure':
      return {
        rules: bts.filter((f) => isGeneral(f) && f.stage === 'Departure'),
        transport: bts.filter((f) => isTransit(f) && f.stage === 'Departure'),
      }
    case 'disruption':
      return { rules: [...bts, ...ksc].filter(isDisruption), transport: [] }
    case 'arrival':
      return {
        rules: ksc.filter(isGeneral),
        transport: ksc.filter((f) => isTransit(f) && f.stage === 'Arrival'),
      }
  }
}

export function Guide({ btsFacts, kscFacts, loading, error, onRetry }: GuideProps) {
  const [activeId, setActiveId] = useState<GuideTabId>('departure')
  const tab = GUIDE_TABS.find((t) => t.id === activeId) ?? GUIDE_TABS[0]
  const { rules, transport } = selectFacts(activeId, btsFacts ?? [], kscFacts ?? [])

  const unsure = rules.filter((r) => factTrust(r.value).tone !== 'ok').length

  return (
    <div className={styles.guide}>
      {/* tabs */}
      <div className={styles.tabs}>
        {GUIDE_TABS.map((t) => (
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
                  <span className={styles.ruleIcon}>{iconFor(r.key)}</span>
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
                <span className={styles.serviceIcon}>{s.icon}</span>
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
                <span className={`${styles.transportLabel} ${f.value.route ? styles.transportLabelAccent : ''}`}>
                  {f.value.route ? `Line ${f.value.route}` : 'Info'}
                </span>
                <h4 className={styles.transportTitle}>{f.value.title ?? f.key}</h4>

                {f.value.claims ? (
                  f.value.claims.map((c, i) => (
                    <div key={i} className={styles.option}>
                      <span className={styles.optionIcon}>{i + 1}</span>
                      <div>
                        <p className={styles.optionTitle}>Source {i + 1}</p>
                        <p className={styles.optionText}>{c.text}</p>
                      </div>
                    </div>
                  ))
                ) : (
                  <div className={styles.option}>
                    <span className={styles.optionIcon}>{iconFor(f.key)}</span>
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
              <span className={`${styles.transportLabel} ${c.labelAccent ? styles.transportLabelAccent : ''}`}>
                {c.label}
              </span>
              <h4 className={styles.transportTitle}>{c.title}</h4>

              {c.options.map((o) => (
                <div key={o.title} className={styles.option}>
                  <span className={styles.optionIcon}>{o.icon}</span>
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