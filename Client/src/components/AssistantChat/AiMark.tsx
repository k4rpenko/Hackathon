import styles from './AssistantChat.module.css'

/** Small, static Telekom-inspired AI sign: no generic sparkles or animation. */
export function AiMark({ compact = false }: { compact?: boolean }) {
  return (
    <span className={`${styles.aiMark} ${compact ? styles.aiMarkCompact : ''}`} role="img" aria-label="GateGuide AI">
      <svg viewBox="0 0 80 80" aria-hidden="true" focusable="false">
        <path d="M16 23V14h9M55 14h9v9M64 57v9h-9M25 66h-9v-9" fill="none" stroke="currentColor" strokeWidth="3" strokeLinecap="square" />
        <path d="M20 28h40v24H20z" fill="none" stroke="currentColor" strokeOpacity=".24" strokeWidth="1.5" />
        <text x="40" y="48" textAnchor="middle" fontFamily="TeleNeo, sans-serif" fontSize="24" fontWeight="700" fill="currentColor">AI</text>
      </svg>
    </span>
  )
}
