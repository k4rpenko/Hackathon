import { Hero } from './Hero/Hero'
import { Guide } from './Guide/Guide'
import { AssistantChat } from '../../components/AssistantChat/AssistantChat'
import styles from './Home.module.css'

export function Home() {
  return <>
    <Hero />

    <div className="container">
      <div className={styles.content}>
        <Guide />

        <div className={styles.aside}>
          <AssistantChat />
        </div>
      </div>
    </div>
  </>
}