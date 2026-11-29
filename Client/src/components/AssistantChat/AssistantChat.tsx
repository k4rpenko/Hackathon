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
import { FlightLookup } from './blocks/FlightLookup'
import { AiMark } from './AiMark'
import { useAirport } from '../../context/AirportContext'

// Recommendations always follow the airport selected across the application.
function quickPrompts(airport: 'BTS' | 'KSC') {
  const city = airport === 'BTS' ? 'Bratislava' : 'Košice'
  return [
    `I landed at ${airport}. How do I get to ${city} city centre?`,
    `My flight is delayed at ${airport}. Where can I wait?`,
    `Where can I stay overnight near ${airport}?`,
    `How do I buy a bus ticket at ${airport}?`,
  ]
}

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
            onClick={() => onAsk(`Other options: where can I stay overnight near ${answer.delay!.airport}?`)}
          >
            🛏 Other options: stay overnight
          </button>
        </div>
      )}
    </div>
  )
}

export function AssistantChat({ full = false }: AssistantChatProps) {
  const { airport } = useAirport()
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
        <div className={styles.headBrand} aria-hidden="true"><img src="/T-icon.svg" alt="" /></div>
        <div className={styles.headCopy}>
          <h3 className={styles.headTitle}>GateGuide Assistant</h3>
          <p className={styles.headText}>{airport === 'BTS' ? 'Bratislava (BTS)' : 'Košice (KSC)'} · Airport support</p>
        </div>
        {messages.length > 0
          ? <button type="button" className={styles.newChat} onClick={reset}>New chat <span aria-hidden="true">↺</span></button>
          : <span className={styles.headStatus}><span className={styles.statusDot} /> Official sources</span>}
      </div>

      <div className={styles.messages} ref={listRef} aria-live="polite">
        {messages.length === 0 && (
          <div className={styles.empty}>
            <AiMark />
            <h2 className={styles.emptyTitle}>How can we help you travel?</h2>
            <p className={styles.emptyDescription}>
              Check your flight, find your way to the city or explore {airport === 'BTS' ? 'Bratislava' : 'Košice'} Airport.
            </p>
            <span className={styles.emptyCaption}>Airport information with sources</span>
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
        <FlightLookup onAsk={send} disabled={pending} />
        <p className={styles.label}>Suggested questions</p>
        <div className={styles.prompts}>
          {quickPrompts(airport).map((p) => (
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
            placeholder={`Ask about ${airport} in English, Slovak, Ukrainian...`}
            aria-label="Your question"
          />
          <button className={styles.send} type="submit" disabled={!input.trim() || pending} aria-label="Send">
            <svg width="19" height="19" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M4 12h16M13 5l7 7-7 7" /></svg>
          </button>
        </form>
      </div>
    </section>
  )
}