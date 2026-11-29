import type { SourceCardDto } from '../../../data/dto'
import { checkedText, freshness } from '../../../utils/assistant'
import styles from './Blocks.module.css'

export function FreshnessPill({ value }: { value: string | null | undefined }) {
  const f = freshness(value)
  return <span className={`${styles.pill} ${styles[f.tone]}`}>{f.icon} {f.label}</span>
}

export function SourceList({ sources }: { sources: SourceCardDto[] }) {
  if (!sources.length) return null
  return (
    <div className={styles.sources}>
      {sources.map((s, i) => {
        const checked = checkedText(s)
        return (
          <a key={`${s.url}-${i}`} className={styles.source} href={s.url} target="_blank" rel="noopener noreferrer">
            <FreshnessPill value={s.freshness} />
            <span className={styles.sourceBody}>
              <b>{s.publisher} · {s.title}</b>
              <span className={styles.muted}>
                {[s.section, checked].filter(Boolean).join(' · ')}
              </span>
            </span>
            <span className={styles.sourceArrow} aria-hidden>↗</span>
          </a>
        )
      })}
    </div>
  )
}