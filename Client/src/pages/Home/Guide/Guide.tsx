import { useState } from 'react'
import styles from './Guide.module.css'
import { GUIDE_TABS } from '../../../services/guide.data'

export function Guide() {
  const [activeId, setActiveId] = useState(GUIDE_TABS[0].id)
  const tab = GUIDE_TABS.find((t) => t.id === activeId) ?? GUIDE_TABS[0]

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

      {/* rules */}
      <section className={styles.block}>
        <div className={styles.blockHead}>
          <h3 className={styles.blockTitle}>{tab.rules.title}</h3>
          <span className={styles.verified}>✓ {tab.rules.verified}</span>
        </div>

        <ul className={styles.rules}>
          {tab.rules.items.map((r) => (
            <li key={r.title} className={styles.rule}>
              <span className={styles.ruleIcon}>{r.icon}</span>
              <div>
                <h4 className={styles.ruleTitle}>{r.title}</h4>
                <p className={styles.ruleText}>{r.text}</p>
              </div>
            </li>
          ))}
        </ul>
      </section>

      {/* services */}
      <section className={styles.block}>
        <div className={styles.blockHead}>
          <h3 className={styles.blockTitle}>{tab.services.title}</h3>
          <span className={styles.location}>{tab.services.location}</span>
        </div>

        <div className={styles.services}>
          {tab.services.items.map((s) => (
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

      {/* transport */}
      <section className={styles.block}>
        <div className={styles.blockHead}>
          <h3 className={styles.blockTitle}>{tab.transport.title}</h3>
        </div>

        <div className={styles.transport}>
          {tab.transport.cards.map((c) => (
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