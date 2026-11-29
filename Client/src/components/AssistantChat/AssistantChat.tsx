import { useEffect, useRef, useState, type FormEvent } from 'react'
import styles from './AssistantChat.module.css'
import blocks from './blocks/Blocks.module.css'
import { useAssistantChat } from '../../hooks/useAssistantChat'
import type { AssistantAnswerDto } from '../../data/dto'
import { answerBadge } from '../../utils/assistant'
import { DelayPlanBlock } from './blocks/DelayPlanBlock'
import { StayPlanBlock } from './blocks/StayPlanBlock'
import { EvidenceCards } from './blocks/EvidenceCards'
import { ArrivalPlanBlock } from './blocks/ArrivalPlanBlock'
import { FlightMatches } from './blocks/FlightMatches'

// Phrases the backend recognises (see GateGuide.Assistant/*Guide.cs).
const QUICK_PROMPTS = [
  'Затримка рейсу в BTS, де почекати?',
  'Де переночувати біля KSC?',
  'Як дістатися з аеропорту KSC до міста?',
  'Flight delay in Košice',
]

interface AssistantChatProps {
  full?: boolean // bigger version for the /assistant page
}

function AnswerView({ answer, time, pending, onAsk }: {
  answer: AssistantAnswerDto
  time: string
  pending: boolean
  onAsk: (q: string) => void
}) {
  const badge = answerBadge(answer.state)
  const limited = answer.state === 'assistantUnavailable'
  const showStay = !!answer.stay
  return (
    <div className={styles.answer}>
      <div className={styles.answerTop}>
        {badge ? <span className={`${blocks.pill} ${blocks[badge.tone]}`}>{badge.label}</span> : <span />}
        <span className={styles.checked}>
          {answer.flightNumber ? `${answer.flightNumber} · ` : ''}{time}
        </span>
      </div>

      {limited && (
        <div className={blocks.limited} role="status">
          <span aria-hidden>⚠</span>
          <span>AI is temporarily unavailable. The data below comes straight from sources.</span>
        </div>
      )}

      {answer.message && <p className={styles.text}>{answer.message}</p>}

      {answer.matches && answer.matches.length > 0 && (
        <FlightMatches matches={answer.matches} disabled={pending} onPick={onAsk} />
      )}

      {/* Render order from the server: delay → stay → cards → arrival (arrival only without stay) */}
      {answer.delay && <DelayPlanBlock plan={answer.delay} />}
      {answer.stay && <StayPlanBlock plan={answer.stay} />}
      <EvidenceCards cards={answer.cards} />
      {answer.arrival && !showStay && <ArrivalPlanBlock plan={answer.arrival} />}

      {answer.delay && !answer.stay && (
        <div className={blocks.actions}>
          <button
            type="button"
            className={blocks.btn}
            disabled={pending}
            onClick={() => onAsk(`Інші варіанти: де переночувати ${answer.delay!.airport}`)}
          >
            🛏 Other options: stay overnight
          </button>
        </div>
      )}
    </div>
  )
}

export function AssistantChat({ full = false }: AssistantChatProps) {
  const { messages, pending, ask, reset } = useAssistantChat()
  const [input, setInput] = useState('')
  const listRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    listRef.current?.scrollTo({ top: listRef.current.scrollHeight, behavior: 'smooth' })
  }, [messages, pending])

  function send(text: string) {
    if (!text.trim() || pending) return
    setInput('')
    void ask(text)
  }

  function onSubmit(e: FormEvent) {
    e.preventDefault()
    send(input)
  }

  return (
    <section className={`${styles.chat} ${full ? styles.full : ''}`}>
      <div className={styles.head}>
        <div className={styles.headIcon}>✦</div>
        <div>
          <h3 className={styles.headTitle}>Ask the Airport AI</h3>
          <p className={styles.headText}>Answers grounded strictly in official BTS & KSC sources</p>
        </div>
        {messages.length > 0
          ? <button type="button" className={styles.trust} onClick={reset}>↺ New chat</button>
          : <span className={styles.trust}>● Trust Mode</span>}
      </div>

      <div className={styles.messages} ref={listRef} aria-live="polite">
        {messages.length === 0 && (
          <div className={styles.empty}>
            <div className={styles.emptyIcon}>✦</div>
            <p>Write your flight number and date (e.g. FR1234 2026-12-01), or ask where to wait, sleep or how to get to the city.</p>
          </div>
        )}

        {messages.map((m) => {
          if (m.role === 'user') return <div key={m.id} className={styles.user}>{m.text}</div>
          if (m.role === 'error') {
            return (
              <div key={m.id} className={styles.error} role="alert">
                <span>✕ {m.text}</span>
                <button type="button" className={blocks.linkBtn} disabled={pending} onClick={() => ask(m.retry, { showUser: false })}>
                  Try again
                </button>
              </div>
            )
          }
          return <AnswerView key={m.id} answer={m.answer} time={m.time} pending={pending} onAsk={send} />
        })}

        {pending && (
          <div className={styles.typing} aria-label="Assistant is typing">
            <span /><span /><span />
          </div>
        )}
      </div>

      <div className={styles.bottom}>
        <p className={styles.label}>Quick context prompts</p>
        <div className={styles.prompts}>
          {QUICK_PROMPTS.map((p) => (
            <button key={p} type="button" className={styles.prompt} disabled={pending} onClick={() => send(p)}>
              {p}
            </button>
          ))}
        </div>

        <form className={styles.form} onSubmit={onSubmit}>
          <input
            className={styles.input}
            value={input}
            maxLength={2000}
            onChange={(e) => setInput(e.target.value)}
            placeholder="Ask in English, Slovak, Ukrainian..."
            aria-label="Your question"
          />
          <button className={styles.send} type="submit" disabled={!input.trim() || pending} aria-label="Send">
            →
          </button>
        </form>
      </div>
    </section>
  )
}