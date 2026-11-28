export type Badge = 'open' | 'check' | 'available' | 'closed'

export interface Rule {
  icon: string
  title: string
  text: string
}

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

export interface TransportCard {
  label: string
  labelAccent?: boolean
  title: string
  options: TransportOption[]
  action: { text: string; href?: string; offline?: boolean }
}

export interface GuideTab {
  id: string
  label: string
  rules: { title: string; verified: string; items: Rule[] }
  services: { title: string; location: string; items: Service[] }
  transport: { title: string; cards: TransportCard[] }
}

export const GUIDE_TABS: GuideTab[] = [
  {
    id: 'departure',
    label: '1. Departure (BTS)',
    rules: {
      title: 'Security & Carry-On Rules (BTS)',
      verified: 'Verified • BTS Official',
      items: [
        { icon: '💧', title: 'Liquids, Aerosols & Gels (100ml Rule)', text: 'Containers max 100ml in one transparent 1L resealable bag.' },
        { icon: '🛡', title: 'Security Checkpoint Location', text: 'Terminal 1, Level 1 (Departures Hall) • Fast Track lane open.' },
        { icon: '🧳', title: 'Left Luggage & Bag Storage', text: 'Terminal 1 public arrivals hall (Ground Floor) • Open 24/7.' },
      ],
    },
    services: {
      title: 'Open Terminal Services Right Now',
      location: 'BTS Terminal 1',
      items: [
        { icon: '✚', title: 'Pharmacy / Medical', subtitle: '', warning: 'Hours unverified since Jan 2026', info: 'Terminal 1 • Public Area', badge: 'check', badgeText: 'Needs Check' },
        { icon: '☕', title: 'Cafes & Food', subtitle: 'Terminal 1, 05:00–22:00', info: 'Landside & Departure gates', badge: 'open', badgeText: 'Open' },
        { icon: '♿', title: 'Wheelchair / PRM', subtitle: 'Meeting Point A', info: 'Ground floor • 24/7 assistance', badge: 'available', badgeText: 'Available' },
        { icon: '♡', title: 'Family Room', subtitle: 'After Security', info: 'Baby care & quiet seating', badge: 'open', badgeText: 'Open' },
      ],
    },
    transport: {
      title: 'Disruption & Onward Transport Preview',
      cards: [
        {
          label: 'If flight is cancelled',
          labelAccent: true,
          title: 'Rights & Rail Fallback',
          options: [
            { icon: '✓', title: 'EU EC 261/2004 Rights', text: 'Care, meals, rebooking, or full ticket refund from carrier.' },
            { icon: '🚆', title: 'Train: Bratislava → Košice', text: 'ZSSK direct rail from Bratislava hl. st. main station.' },
          ],
          action: { text: 'Check ZSSK Direct Trains ↗', href: 'https://www.zssk.sk/' },
        },
        {
          label: 'On arrival in Košice (KSC)',
          title: 'City Transfer Options',
          options: [
            { icon: '🚌', title: 'Bus #23 to City Center', text: 'Stop outside Arrivals. Ticket via kiosk, SMS, or contactless tap.' },
            { icon: '🚕', title: 'Official Taxi Stand', text: 'Licensed rank directly outside Košice Terminal Arrivals.' },
          ],
          action: { text: 'Live bus feed offline • Static info', offline: true },
        },
      ],
    },
  },
  {
    id: 'disruption',
    label: '2. Disruption Plan',
    rules: {
      title: 'If Your Flight Is Delayed or Cancelled',
      verified: 'Verified • EU 261/2004',
      items: [
        { icon: '⏱', title: 'Delay over 2 hours', text: 'Carrier must offer meals and refreshments at the gate.' },
        { icon: '✕', title: 'Cancellation', text: 'Choose rebooking on the next flight or a full refund.' },
        { icon: '🏨', title: 'Overnight delay', text: 'Hotel and transfer must be provided by the airline.' },
      ],
    },
    services: {
      title: 'Where To Get Help',
      location: 'BTS Terminal 1',
      items: [
        { icon: 'ℹ', title: 'Info Desk', subtitle: 'Zone A, Departures', info: 'Terminal 1 • 05:00–23:00', badge: 'open', badgeText: 'Open' },
        { icon: '✈', title: 'Airline Desk', subtitle: 'Check-in row C', info: 'Rebooking & vouchers', badge: 'available', badgeText: 'Available' },
        { icon: '🔌', title: 'Charging Points', subtitle: 'Gates A1–A6', info: 'USB & 230V sockets', badge: 'open', badgeText: 'Open' },
        { icon: '🛏', title: 'Airport Hotel', subtitle: '', warning: 'Availability not confirmed', info: '5 min walk from Terminal', badge: 'check', badgeText: 'Needs Check' },
      ],
    },
    transport: {
      title: 'Alternative Routes To Košice',
      cards: [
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
  },
  {
    id: 'arrival',
    label: '3. Arrival (KSC)',
    rules: {
      title: 'Arrival At Košice Airport (KSC)',
      verified: 'Verified • KSC Official',
      items: [
        { icon: '🧳', title: 'Baggage Claim', text: 'Ground floor, belts 1–2 • Domestic flights arrive at belt 1.' },
        { icon: '📄', title: 'Lost Baggage', text: 'Report at the Lost & Found desk before leaving the hall.' },
        { icon: '📶', title: 'Free Wi-Fi', text: 'Network "KSC-Free" • no registration needed.' },
      ],
    },
    services: {
      title: 'Services At Arrivals',
      location: 'KSC Terminal',
      items: [
        { icon: '💶', title: 'ATM & Exchange', subtitle: 'Arrivals Hall', info: 'Next to exit', badge: 'available', badgeText: 'Available' },
        { icon: '🚗', title: 'Car Rental', subtitle: 'Arrivals Hall', info: 'Desks open with flight arrivals', badge: 'open', badgeText: 'Open' },
        { icon: '☕', title: 'Cafe', subtitle: '', warning: 'Evening hours unverified', info: 'Public area', badge: 'check', badgeText: 'Needs Check' },
        { icon: '♿', title: 'PRM Assistance', subtitle: 'Gate side', info: 'Book 48h in advance', badge: 'available', badgeText: 'Available' },
      ],
    },
    transport: {
      title: 'Getting Into Košice',
      cards: [
        {
          label: 'Cheapest',
          labelAccent: true,
          title: 'Public Transport (DPMK)',
          options: [
            { icon: '🚌', title: 'Bus #23 to City Center', text: 'About 20 minutes to the main railway station.' },
            { icon: '🎫', title: 'Tickets', text: 'Kiosk, SMS ticket, or contactless tap on board.' },
          ],
          action: { text: 'DPMK Timetables ↗', href: 'https://www.dpmk.sk/' },
        },
        {
          label: 'Door to door',
          title: 'Taxi & Ride-hailing',
          options: [
            { icon: '🚕', title: 'Official Taxi Stand', text: 'Directly outside Arrivals • ~15 min to center.' },
            { icon: '📱', title: 'Bolt / Uber', text: 'Pickup zone in front of the terminal.' },
          ],
          action: { text: 'Live bus feed offline • Static info', offline: true },
        },
      ],
    },
  },
]