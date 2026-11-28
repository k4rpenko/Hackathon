import { CARDS } from '../../services/cards.data'
import { Card } from './Card/Card'
import styles from './Cards.module.css'

export function Cards() {
    return <div className={styles.cards}>
        {
            CARDS.map(cards => (
                <Card
                name = {cards.name}
                status = {cards.status}
                info = {cards.info}
                />
            ))
        }
    </div>
}
