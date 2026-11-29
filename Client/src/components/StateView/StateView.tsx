import type { ReactNode } from 'react'
import styles from './StateView.module.css'

export function Loader({ text = 'Loading…' }: { text?: string }) {
  return (
    <div className={styles.state}>
      <span className={styles.spinner} />
      <p>{text}</p>
    </div>
  )
}

export function Skeleton({ count = 3, height = 160 }: { count?: number; height?: number }) {
  return (
    <>
      {Array.from({ length: count }, (_, i) => (
        <div key={i} className={styles.skeleton} style={{ height }} />
      ))}
    </>
  )
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div className={`${styles.state} ${styles.error}`}>
      <span className={styles.icon}>✕</span>
      <p>{message}</p>
      {onRetry && (
        <button className={styles.button} onClick={onRetry}>
          Try again
        </button>
      )}
    </div>
  )
}

export function EmptyState({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className={styles.state}>
      <span className={styles.icon}>✈</span>
      <p className={styles.title}>{title}</p>
      {children}
    </div>
  )
}