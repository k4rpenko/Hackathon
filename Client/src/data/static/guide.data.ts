// Static content the backend doesn't provide yet (terminal services, train alternatives).
// Rules and transport for each tab come from GET /api/airport/facts.

export type Badge = 'open' | 'check' | 'available' | 'closed'

export interface Service {
  icon: string
  title: string
  subtitle: string
  info: string
  badge: Badge
  badgeText: string
  warning?: string
}

export interface TransportOption {
  icon: string
  title: string
  text: string
}

export interface StaticTransportCard {
  label: string
  labelAccent?: boolean
  title: string
  options: TransportOption[]
  action: { text: string; href?: string; offline?: boolean }
}

export type GuideTabId = 'departure' | 'disruption' | 'arrival'

export interface GuideTabConfig {
  id: GuideTabId
  label: string
  rulesTitle: string
  servicesTitle: string
  servicesLocation: string
  services: Service[]
  transportTitle: string
  staticTransport?: StaticTransportCard[]
}

export const GUIDE_TABS: GuideTabConfig[] = [
  {
    id: 'departure',
    label: '1. Departure (BTS)',
    rulesTitle: 'Before You Fly (BTS)',
    servicesTitle: 'Open Terminal Services Right Now',
    servicesLocation: 'BTS Terminal 1',
    services: [
      { icon: '✚', title: 'Pharmacy / Medical', subtitle: '', warning: 'Hours unverified since Jan 2026', info: 'Terminal 1 • Public Area', badge: 'check', badgeText: 'Needs Check' },
      { icon: '☕', title: 'Cafes & Food', subtitle: 'Terminal 1, 05:00–22:00', info: 'Landside & Departure gates', badge: 'open', badgeText: 'Open' },
      { icon: '♿', title: 'Wheelchair / PRM', subtitle: 'Meeting Point A', info: 'Ground floor • 24/7 assistance', badge: 'available', badgeText: 'Available' },
      { icon: '♡', title: 'Family Room', subtitle: 'After Security', info: 'Baby care & quiet seating', badge: 'open', badgeText: 'Open' },
    ],
    transportTitle: 'Getting To BTS Airport',
  },
  {
    id: 'disruption',
    label: '2. Disruption Plan',
    rulesTitle: 'If Your Flight Is Delayed or Cancelled',
    servicesTitle: 'Where To Get Help',
    servicesLocation: 'BTS Terminal 1',
    services: [
      { icon: 'ℹ', title: 'Info Desk', subtitle: 'Zone A, Departures', info: 'Terminal 1 • 05:00–23:00', badge: 'open', badgeText: 'Open' },
      { icon: '✈', title: 'Airline Desk', subtitle: 'Check-in row C', info: 'Rebooking & vouchers', badge: 'available', badgeText: 'Available' },
      { icon: '🔌', title: 'Charging Points', subtitle: 'Gates A1–A6', info: 'USB & 230V sockets', badge: 'open', badgeText: 'Open' },
      { icon: '🛏', title: 'Airport Hotel', subtitle: '', warning: 'Availability not confirmed', info: '5 min walk from Terminal', badge: 'check', badgeText: 'Needs Check' },
    ],
    transportTitle: 'Alternative Routes To Košice',
    staticTransport: [
      {
        label: 'Fastest by land',
        labelAccent: true,
        title: 'Train (ZSSK / RegioJet)',
        options: [
          { icon: '🚆', title: '~4h 40min direct', text: 'Departures roughly every 1–2 hours from Bratislava hl. st.' },
          { icon: '🚌', title: 'Bus 61 to main station', text: 'From the airport stop, about 25 minutes.' },
        ],
        action: { text: 'Check ZSSK Direct Trains ↗', href: 'https://www.zssk.sk/' },
      },
      {
        label: 'Flexible option',
        title: 'Intercity Bus',
        options: [
          { icon: '🚌', title: 'FlixBus / Slovak Lines', text: 'Several departures daily from Bratislava Nivy station.' },
          { icon: '🎫', title: 'Ticket online', text: 'Usually cheaper than buying at the station.' },
        ],
        action: { text: 'Live bus feed offline • Static info', offline: true },
      },
    ],
  },
  {
    id: 'arrival',
    label: '3. Arrival (KSC)',
    rulesTitle: 'Košice Airport (KSC)',
    servicesTitle: 'Services At Arrivals',
    servicesLocation: 'KSC Terminal',
    services: [
      { icon: '💶', title: 'ATM & Exchange', subtitle: 'Arrivals Hall', info: 'Next to exit', badge: 'available', badgeText: 'Available' },
      { icon: '🚗', title: 'Car Rental', subtitle: 'Arrivals Hall', info: 'Desks open with flight arrivals', badge: 'open', badgeText: 'Open' },
      { icon: '☕', title: 'Cafe', subtitle: '', warning: 'Evening hours unverified', info: 'Public area', badge: 'check', badgeText: 'Needs Check' },
      { icon: '♿', title: 'PRM Assistance', subtitle: 'Gate side', info: 'Book 48h in advance', badge: 'available', badgeText: 'Available' },
    ],
    transportTitle: 'Getting Into Košice',
  },
]