import type { EvidenceCardDto } from '../../../data/dto'
import { topicLabel, worstFreshness } from '../../../utils/assistant'
import { FreshnessPill, SourceList } from './SourceList'
import styles from './Blocks.module.css'

export function EvidenceCards({ cards }: { cards: EvidenceCardDto[] }) {
  if (!cards.length) return null
  return (
    <div className={styles.block}>
      {cards.map((card) => (
        <article key={card.id} className={styles.item}>
          <div className={styles.itemHead}>
            <h4 className={styles.itemTitle}>{topicLabel(card.topic)}</h4>
            <FreshnessPill value={worstFreshness(card.sources)} />
          </div>
          <p className={styles.itemText}>{card.text}</p>
          <SourceList sources={card.sources} />
        </article>
      ))}
    </div>
  )
}