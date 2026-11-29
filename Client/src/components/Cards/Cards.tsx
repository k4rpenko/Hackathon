import { Card, type CardProps } from './Card/Card'
import styles from './Cards.module.css'

export function Cards({ items }: { items: CardProps[] }) {
    return <div className={styles.cards}>
        {items.map((card) => (
            <Card key={card.name} {...card} />
        ))}
    </div>
}