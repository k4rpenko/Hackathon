import { AssistantChat } from '../../components/AssistantChat/AssistantChat'
import styles from './Assistant.module.css'

const TOPICS = [
  { icon: '🛡', title: 'Security & baggage', text: 'Liquids, carry-on, checkpoint location' },
  { icon: '✈', title: 'Flight disruptions', text: 'Delays, cancellations, EU 261 rights' },
  { icon: '🚌', title: 'Transport', text: 'Bus, train and taxi from BTS and KSC' },
  { icon: '✚', title: 'Terminal services', text: 'Pharmacy, food, PRM, family room' },
]

export function Assistant() {
  return <div className="container">
    <div className={styles.assistant}>

      <aside className={styles.side}>
        <h2 className={styles.title}>AI Assistant</h2>
        <p className={styles.text}>
          Ask about your trip from Bratislava to Košice. Every answer shows its sources
          and says clearly when live data is missing.
        </p>

        <p className={styles.label}>What I can help with</p>
        <ul className={styles.topics}>
          {TOPICS.map((t) => (
            <li key={t.title} className={styles.topic}>
              <span className={styles.topicIcon}>{t.icon}</span>
              <div>
                <h4>{t.title}</h4>
                <p>{t.text}</p>
              </div>
            </li>
          ))}
        </ul>

        <div className={styles.note}>
          <span>●</span> Live: answers come from the GateGuide backend with sources. Nothing is booked in chat.
        </div>
      </aside>

      <AssistantChat full />

    </div>
  </div>
}