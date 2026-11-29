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
/** Airport-specific guide sections. They must follow the home BTS/KSC selector.
 * Static service listings are reference information, NEVER an assertion that a desk is open now.
 */
const KSC_SERVICES: Service[] = [
  { icon: 'i', title: 'Airport information', subtitle: 'Passenger terminal', info: 'Ask staff to confirm opening hours and location', badge: 'check', badgeText: 'Check on site' },
  { icon: '♿', title: 'Assistance services', subtitle: 'PRM / special assistance', info: 'Arrange requirements with the airport or airline before travel', badge: 'check', badgeText: 'Confirm access' },
  { icon: '☕', title: 'Food & refreshments', subtitle: 'Terminal facilities', info: 'Opening hours are not verified', badge: 'check', badgeText: 'Hours unknown' },
  { icon: '🚗', title: 'Car hire & transfers', subtitle: 'Airport terminal', info: 'Vehicle availability and desk hours are not confirmed', badge: 'check', badgeText: 'Check on site' },
]

export const KSC_GUIDE_TABS: GuideTabConfig[] = [
  {
    id: 'departure', label: '1. Departure', rulesTitle: 'Before You Fly · KSC',
    servicesTitle: 'Terminal services · Košice', servicesLocation: 'KSC passenger terminal',
    services: KSC_SERVICES, transportTitle: 'Getting to Košice Airport',
  },
  {
    id: 'disruption', label: '2. Disruption plan', rulesTitle: 'Delayed or cancelled · KSC',
    servicesTitle: 'Where to get help · Košice', servicesLocation: 'KSC passenger terminal',
    services: [
      { icon: 'i', title: 'Airport information', subtitle: 'Terminal', info: 'Confirm the latest instructions with airport staff', badge: 'check', badgeText: 'Confirm' },
      { icon: '✈', title: 'Your airline', subtitle: 'Check-in / airline contact', info: 'Request rebooking, assistance and written updates from your airline', badge: 'check', badgeText: 'Confirm' },
    ],
    transportTitle: 'Onward transport from Košice',
    staticTransport: [{
      label: 'Public transport', title: 'Bus 23 to Košice station',
      options: [
        { icon: '🚌', title: 'DPMK bus line 23', text: 'Connects the airport and Staničné námestie; check departures with DPMK.' },
        { icon: '🚆', title: 'Rail connections', text: 'Check onward departures at the main railway station.' },
      ],
      action: { text: 'Transport information', href: 'https://www.airportkosice.sk/en/for-passengers/transport-to-the-airport' },
    }],
  },
  {
    id: 'arrival', label: '3. Arrival', rulesTitle: 'After You Land · KSC',
    servicesTitle: 'Arrivals services · Košice', servicesLocation: 'KSC passenger terminal',
    services: KSC_SERVICES, transportTitle: 'Getting into Košice',
  },
]

export const BTS_GUIDE_TABS: GuideTabConfig[] = GUIDE_TABS.map(tab => {
  const base = { ...tab, label: tab.label.replace(/\s*\((?:BTS|KSC)\)/g, '') }
  if (tab.id === 'arrival') return {
    ...base, rulesTitle: 'After You Land · BTS', servicesLocation: 'BTS Terminal 1',
    servicesTitle: 'Arrivals services · Bratislava', transportTitle: 'Getting into Bratislava',
    services: [
      { icon: 'i', title: 'Information desk', subtitle: 'Airport terminal', info: 'Ask staff to verify desk hours and location', badge: 'check' as Badge, badgeText: 'Check on site' },
      { icon: '🚌', title: 'Bus 61 / N61', subtitle: 'To Hlavná stanica', info: 'See the official DPB timetable for departures', badge: 'check' as Badge, badgeText: 'Check timetable' },
      { icon: '🚕', title: 'Taxi / Bolt', subtitle: 'Airport pickup', info: 'Confirm price and pickup point in the provider app', badge: 'check' as Badge, badgeText: 'Check app' },
    ],
  }
  return {
    ...base,
    servicesTitle: tab.id === 'departure' ? 'Terminal services · Bratislava' : 'Where to get help · Bratislava',
    services: tab.services.map(service => ({
      ...service, badge: 'check' as Badge, badgeText: 'Check on site',
      info: `${service.info} · Live opening status not verified`,
    })),
  }
})
