import { useCallback, useEffect, useRef, useState } from 'react'
import type { AssistantAnswerDto } from '../data/dto'
import { assistantService } from '../services/assistant.service'
import { ApiError } from '../services/api/http'
import { useAirport } from '../context/AirportContext'

export type ChatMessage =
  | { id: number; role: 'user'; text: string }
  | { id: number; role: 'assistant'; answer: AssistantAnswerDto; time: string }
  | { id: number; role: 'error'; text: string; retry: string }

let nextId = 1

export function useAssistantChat() {
  const { airport } = useAirport()
  const [messages, setMessages] = useState<ChatMessage[]>([])
  const [pending, setPending] = useState(false)
  const abortRef = useRef<AbortController | null>(null)
  const historyRef = useRef<string[]>([]) // previous user questions sent as context

  useEffect(() => () => abortRef.current?.abort(), [])

  const ask = useCallback(async (text: string, { showUser = true } = {}) => {
    const question = text.trim()
    if (!question || pending) return

    if (showUser) setMessages((prev) => [...prev, { id: nextId++, role: 'user', text: question }])
    setPending(true)

    abortRef.current?.abort()
    const controller = new AbortController()
    abortRef.current = controller

    try {
      // The selected airport is part of the server question, not just a UI label.
      // Keep what the user typed in their chat bubble unchanged.
      const airportContext = airport === 'BTS' ? 'Bratislava (BTS)' : 'Košice (KSC)'
      const contextualQuestion = new RegExp('\\b(BTS|KSC|Bratislava|Košice|Kosice)\\b', 'i').test(question)
        ? question
        : `At ${airportContext}: ${question}`
      const answer = await assistantService.ask(contextualQuestion, historyRef.current, controller.signal)
      historyRef.current = [...historyRef.current, contextualQuestion].slice(-6)
      const time = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })
      setMessages((prev) => [...prev, { id: nextId++, role: 'assistant', answer, time }])
    } catch (err) {
      if (err instanceof DOMException && err.name === 'AbortError') return
      const msg =
        err instanceof ApiError
          ? err.status === 429
            ? 'Too many requests. Try again in a minute.'
            : err.message
          : 'Could not retrieve an answer. Please try again.'
      setMessages((prev) => [...prev, { id: nextId++, role: 'error', text: msg, retry: question }])
    } finally {
      if (abortRef.current === controller) {
        abortRef.current = null
        setPending(false)
      }
    }
  }, [pending, airport])

  const reset = useCallback(() => {
    abortRef.current?.abort()
    historyRef.current = []
    setMessages([])
    setPending(false)
  }, [])

  return { messages, pending, ask, reset }
}