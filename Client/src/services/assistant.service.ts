import type {
  AssistantAnswerDto,
  AssistantQuestionDto,
  DelayPlanDto,
  FindFlightsQueryDto,
  FlightMatchDto,
  StayPlanDto,
} from '../data/dto'
import { ApiError, http } from './api/http'
import { ENDPOINTS } from './api/endpoints'

const MAX_HISTORY = 6
const MAX_HISTORY_LENGTH = 1000
const MAX_QUESTION_LENGTH = 2000

/** Server rules: up to 6 entries, each 1..1000 characters. */
function cleanHistory(history: string[] = []): string[] {
  return history
    .map((h) => h.trim().slice(0, MAX_HISTORY_LENGTH))
    .filter(Boolean)
    .slice(-MAX_HISTORY)
}

export const assistantService = {
  /**
   * POST /api/assistant/ask
   * 503 still carries an AssistantAnswer (limited mode), so it is returned, not thrown.
   */
  async ask(question: string, history: string[] = [], signal?: AbortSignal): Promise<AssistantAnswerDto> {
    const body: AssistantQuestionDto = {
      question: question.trim().slice(0, MAX_QUESTION_LENGTH),
      history: cleanHistory(history),
    }
    try {
      return await http.post<AssistantAnswerDto>(ENDPOINTS.assistant.ask, body, signal)
    } catch (err) {
      if (err instanceof ApiError && err.status === 503 && isAnswer(err.data)) {
        return { ...err.data, state: 'assistantUnavailable' }
      }
      throw err
    }
  },

  /** GET /api/assistant/flights?number=&airport=&stage=&date= */
  findFlights(query: FindFlightsQueryDto, signal?: AbortSignal) {
    return http.get<FlightMatchDto[]>(ENDPOINTS.assistant.flights, query, signal)
  },

  /** GET /api/assistant/delay-plan?airport=&kind= */
  getDelayPlan(airport: 'BTS' | 'KSC', kind?: 'delayed' | 'rescheduled' | 'cancelled' | 'possible', signal?: AbortSignal) {
    return http.get<DelayPlanDto>(ENDPOINTS.assistant.delayPlan, { airport, kind }, signal)
  },

  /** GET /api/assistant/stay-plan?airport=&trigger= */
  getStayPlan(airport: 'BTS' | 'KSC', trigger: 'next_day' | 'arrival' = 'next_day', signal?: AbortSignal) {
    return http.get<StayPlanDto>(ENDPOINTS.assistant.stayPlan, { airport, trigger }, signal)
  },
}

function isAnswer(data: unknown): data is AssistantAnswerDto {
  return !!data && typeof data === 'object' && 'state' in data && Array.isArray((data as AssistantAnswerDto).cards)
}