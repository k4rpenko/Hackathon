export type Verification = 'verified' | 'partial' | 'unverified'

export interface Citation {
  title: string
  note: string
  outdated?: boolean
  href?: string
}

export interface AnswerSection {
  title: string
  text: string
}

export interface AssistantAnswer {
  verification: Verification
  sections: AnswerSection[]
  citations: Citation[]
  fallback?: { title: string; text: string; tag: string; actions: { text: string; href: string }[] }
}

export interface KnowledgeEntry {
  keywords: string[]
  answer: AssistantAnswer
}

export const QUICK_PROMPTS = [
  'Pharmacy opening hours?',
  'Carry-on liquids rules',
  'Bus from KSC to center',
  'Flight cancelled — my rights?',
]

// Template "knowledge base". Replace with a real AI / API call later.
export const KNOWLEDGE: KnowledgeEntry[] = [
  {
    keywords: ['pharmacy', 'medical', 'lekáreň', 'аптек'],
    answer: {
      verification: 'partial',
      sections: [
        { title: 'Pharmacy at BTS', text: 'There is a pharmacy in Terminal 1 (public area), but live opening hours cannot be confirmed right now. Please verify at the Info Desk (Zone A).' },
      ],
      citations: [
        { title: 'BTS Official Services', note: 'Updated Jan 2026 (Outdated)', outdated: true, href: 'https://www.bts.aero/' },
      ],
    },
  },
  {
    keywords: ['cancel', 'rights', 'refund', 'delay', 'скас', 'затрим'],
    answer: {
      verification: 'verified',
      sections: [
        { title: 'If cancelled', text: 'You are protected under EU EC 261/2004 (care, rebooking, or refund). Alternative: ZSSK direct train from Bratislava hl. st. to Košice.' },
      ],
      citations: [
        { title: 'EU Passenger Rights EC 261/2004', note: 'Verified', href: 'https://europa.eu/youreurope/citizens/travel/passenger-rights/air/index_en.htm' },
      ],
    },
  },
  {
    keywords: ['liquid', 'carry', '100ml', 'baggage', 'рідин', 'багаж'],
    answer: {
      verification: 'verified',
      sections: [
        { title: 'Liquids rule', text: 'Containers up to 100ml each, all in one transparent resealable 1L bag. Medicines and baby food are allowed in larger amounts with proof.' },
      ],
      citations: [
        { title: 'BTS Security Rules', note: 'Verified', href: 'https://www.bts.aero/' },
      ],
    },
  },
  {
    keywords: ['bus', 'ksc', 'center', 'centre', 'taxi', 'автобус'],
    answer: {
      verification: 'partial',
      sections: [
        { title: 'Bus from KSC', text: 'Bus #23 runs from the stop outside Arrivals to the city center in about 20 minutes. Tickets via kiosk, SMS, or contactless tap.' },
      ],
      citations: [
        { title: 'DPMK Static Timetable', note: 'Static schedule', href: 'https://www.dpmk.sk/' },
      ],
      fallback: {
        tag: 'KSC Transit Feed',
        title: 'Live bus delay feed for KSC is currently unavailable.',
        text: 'View static schedule or call DPMK Info.',
        actions: [
          { text: 'View Static Schedule ↗', href: 'https://www.dpmk.sk/' },
          { text: 'Call DPMK Info', href: 'tel:+421556407100' },
        ],
      },
    },
  },
]

export const NOT_FOUND_ANSWER: AssistantAnswer = {
  verification: 'unverified',
  sections: [
    { title: 'No verified source', text: "I couldn't find this in official BTS & KSC sources, so I won't guess. Please ask at the Info Desk (Zone A) or try rephrasing." },
  ],
  citations: [],
}

// Collects every matching entry, so one question can get several answers
export function findAnswer(question: string): AssistantAnswer {
  const q = question.toLowerCase()
  const matches = KNOWLEDGE.filter((e) => e.keywords.some((k) => q.includes(k)))
  if (matches.length === 0) return NOT_FOUND_ANSWER

  return {
    verification: matches.some((m) => m.answer.verification !== 'verified') ? 'partial' : 'verified',
    sections: matches.flatMap((m) => m.answer.sections),
    citations: matches.flatMap((m) => m.answer.citations),
    fallback: matches.find((m) => m.answer.fallback)?.answer.fallback,
  }
}