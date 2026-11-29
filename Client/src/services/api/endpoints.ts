// All backend routes in one place (Server/Controlles/*.cs)
export const ENDPOINTS = {
  airport: {
    flights: '/api/airport/flights',
    flight: (id: number) => `/api/airport/flights/${id}`,
    airports: '/api/airport/airports',
    airlines: '/api/airport/airlines',
    aircraft: '/api/airport/aircraft',
    facts: '/api/airport/facts',
  },
  auth: {
    register: '/api/auth/register',
    login: '/api/auth/login',
    logout: '/api/auth/logout',
    google: '/api/auth/google',
  },
  assistant: {
    ask: '/api/assistant/ask',
    flights: '/api/assistant/flights',
    delayPlan: '/api/assistant/delay-plan',
    stayPlan: '/api/assistant/stay-plan',
  },
} as const