import { AssistantChat } from '../../components/AssistantChat/AssistantChat'
import styles from './Assistant.module.css'
import { useAirport } from '../../context/AirportContext'

const TOPICS = [
  { number: '01', title: 'Security & baggage', text: 'Carry-on rules, checkpoints and practical guidance' },
  { number: '02', title: 'Flight changes', text: 'Delays, cancellations and passenger rights' },
  { number: '03', title: 'Getting around', text: 'Airport buses, taxi services and city transfers' },
  { number: '04', title: 'Airport facilities', text: 'Food, waiting areas and passenger assistance' },
]

export function Assistant() {
  const { airport } = useAirport()
  return <div className="container">
    <div className={styles.assistant}>
      <aside className={styles.side} aria-label="Assistant topics">
        <div className={styles.intro}>
          <p className={styles.eyebrow}>GateGuide / Travel support</p>
          <h1 className={styles.title}>Your journey.<br /><span>Made simpler.</span></h1>
          <p className={styles.text}>
            Ask about {airport === 'BTS' ? 'Bratislava (BTS)' : 'Košice (KSC)'}. Get clear guidance, with supporting sources whenever available.
          </p>
        </div>

        <p className={styles.label}>How we can help</p>
        <ul className={styles.topics}>
          {TOPICS.map((t) => (
            <li key={t.number} className={styles.topic}>
              <span className={styles.topicNumber}>{t.number}</span>
              <div>
                <h3>{t.title}</h3>
                <p>{t.text}</p>
              </div>
            </li>
          ))}
        </ul>
        <div className={styles.note}>
          <span className={styles.noteDot} aria-hidden="true" />
          <span>Airport facts are attributed to sources. Flights, transport and stays are not booked here.</span>
        </div>
      </aside>
      <AssistantChat full key={airport} />
    </div>
  </div>
}
