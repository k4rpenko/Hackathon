import { useEffect, useRef, useState, type FormEvent } from 'react'
import styles from './AssistantChat.module.css'
import { QUICK_PROMPTS, findAnswer, type AssistantAnswer } from '../../services/assistant.data'

type Message =
  | { id: number; role: 'user'; text: string }
  | { id: number; role: 'assistant'; answer: AssistantAnswer; time: string }

const VERIFICATION_TEXT = {
  verified: '✓ Verified',
  partial: '⚠ Partially Verified',
  unverified: '✕ Not Verified',
}

interface AssistantChatProps {
  full?: boolean // bigger version for the /assistant page
}

export function AssistantChat({ full = false }: AssistantChatProps) {
  const [messages, setMessages] = useState<Message[]>([])
  const [input, setInput] = useState('')
  const [typing, setTyping] = useState(false)
  const listRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    listRef.current?.scrollTo({ top: listRef.current.scrollHeight, behavior: 'smooth' })
  }, [messages, typing])

  function ask(text: string) {
    const question = text.trim()
    if (!question || typing) return

    setMessages((prev) => [...prev, { id: Date.now(), role: 'user', text: question }])
    setInput('')
    setTyping(true)

    // Fake "thinking" delay. Replace with a real API call later.
    setTimeout(() => {
      const time = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })
      setMessages((prev) => [...prev, { id: Date.now(), role: 'assistant', answer: findAnswer(question), time }])
      setTyping(false)
    }, 900)
  }

  function onSubmit(e: FormEvent) {
    e.preventDefault()
    ask(input)
  }

  return (
    <section className={`${styles.chat} ${full ? styles.full : ''}`}>
      <div className={styles.head}>
        <div className={styles.headIcon}>✦</div>
        <div>
          <h3 className={styles.headTitle}>Ask the Airport AI</h3>
          <p className={styles.headText}>Answers grounded strictly in official BTS & KSC sources</p>
        </div>
        <span className={styles.trust}>● Trust Mode</span>
      </div>

      <div className={styles.messages} ref={listRef}>
        {messages.length === 0 && (
          <div className={styles.empty}>
            <div className={styles.emptyIcon}>✦</div>
            <p>Ask anything about your flight, the terminal, or getting to Košice.</p>
          </div>
        )}

        {messages.map((m) =>
          m.role === 'user' ? (
            <div key={m.id} className={styles.user}>{m.text}</div>
          ) : (
            <div key={m.id} className={styles.answer}>
              <div className={styles.answerTop}>
                <span className={`${styles.badge} ${styles[m.answer.verification]}`}>
                  {VERIFICATION_TEXT[m.answer.verification]}
                </span>
                <span className={styles.checked}>Checked {m.time}</span>
              </div>

              {m.answer.sections.map((s, i) => (
                <div key={i} className={styles.section}>
                  <h4>{i + 1}. {s.title}:</h4>
                  <p>{s.text}</p>
                </div>
              ))}

              {m.answer.citations.length > 0 && (
                <>
                  <p className={styles.label}>Source citations</p>
                  {m.answer.citations.map((c, i) => (
                    <a
                      key={i}
                      href={c.href}
                      target="_blank"
                      rel="noopener noreferrer"
                      className={`${styles.citation} ${c.outdated ? styles.outdated : ''}`}
                    >
                      <span>{c.outdated ? '●' : '✓'}</span>
                      <b>{c.title}</b> • {c.note}
                      <span className={styles.arrow}>↗</span>
                    </a>
                  ))}
                </>
              )}

              {m.answer.fallback && (
                <>
                  <p className={styles.divider}>Missing data honesty fallback</p>
                  <div className={styles.fallback}>
                    <div className={styles.fallbackTop}>
                      <span className={styles.noLive}>✕ No Live Data</span>
                      <span className={styles.fallbackTag}>{m.answer.fallback.tag}</span>
                    </div>
                    <h4>{m.answer.fallback.title}</h4>
                    <p>{m.answer.fallback.text}</p>
                    <div className={styles.fallbackActions}>
                      {m.answer.fallback.actions.map((a) => (
                        <a key={a.text} href={a.href} target="_blank" rel="noopener noreferrer">{a.text}</a>
                      ))}
                    </div>
                  </div>
                </>
              )}
            </div>
          )
        )}

        {typing && (
          <div className={styles.typing}>
            <span /><span /><span />
          </div>
        )}
      </div>

      <div className={styles.bottom}>
        <p className={styles.label}>Quick context prompts</p>
        <div className={styles.prompts}>
          {QUICK_PROMPTS.map((p) => (
            <button key={p} type="button" className={styles.prompt} onClick={() => ask(p)}>
              {p}
            </button>
          ))}
        </div>

        <form className={styles.form} onSubmit={onSubmit}>
          <input
            className={styles.input}
            value={input}
            onChange={(e) => setInput(e.target.value)}
            placeholder="Ask in English, Slovak, Ukrainian..."
          />
          <button className={styles.send} type="submit" disabled={!input.trim() || typing} aria-label="Send">
            →
          </button>
        </form>
      </div>
    </section>
  )
}