import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import styles from './Auth.module.css'
import { authService } from '../../services/auth.service'

type Mode = 'login' | 'register'

export function Auth() {
  const navigate = useNavigate()
  const [mode, setMode] = useState<Mode>('login')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [fullName, setFullName] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setLoading(true)
    try {
      if (mode === 'login') await authService.login({ email, password })
      else await authService.register({ email, password, fullName })
      navigate('/')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Something went wrong')
    } finally {
      setLoading(false)
    }
  }

  return <div className="container">
    <div className={styles.auth}>
      <form className={styles.card} onSubmit={onSubmit}>
        <h2 className={styles.title}>{mode === 'login' ? 'Welcome back' : 'Create account'}</h2>
        <p className={styles.subtitle}>Save your flights and get personal updates.</p>

        <div className={styles.tabs}>
          {(['login', 'register'] as Mode[]).map((m) => (
            <button
              key={m}
              type="button"
              className={m === mode ? styles.tabActive : ''}
              onClick={() => { setMode(m); setError(null) }}
            >
              {m === 'login' ? 'Sign in' : 'Register'}
            </button>
          ))}
        </div>

        {mode === 'register' && (
          <label className={styles.field}>
            <span>Full name</span>
            <input value={fullName} onChange={(e) => setFullName(e.target.value)} required autoComplete="name" />
          </label>
        )}

        <label className={styles.field}>
          <span>Email</span>
          <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoComplete="email" />
        </label>

        <label className={styles.field}>
          <span>Password</span>
          <input
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
            minLength={6}
            autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
          />
        </label>

        {error && <p className={styles.error}>{error}</p>}

        <button className={styles.submit} type="submit" disabled={loading}>
          {loading ? 'Please wait…' : mode === 'login' ? 'Sign in' : 'Create account'}
        </button>

        <div className={styles.divider}><span>or</span></div>

        <a className={styles.google} href={authService.googleUrl}>
          Continue with Google
        </a>
      </form>
    </div>
  </div>
}