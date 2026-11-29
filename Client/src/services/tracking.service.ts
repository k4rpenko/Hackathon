// "My Ticket": flights the user tracks. The backend has no tickets table,
// so we keep flight IDs in localStorage and load each flight by ID from the API.
const STORAGE_KEY = 'tracked.flights'
const EVENT = 'tracking-change'

function read(): number[] {
  try {
    const ids = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]')
    return Array.isArray(ids) ? ids.filter((x) => typeof x === 'number') : []
  } catch {
    return []
  }
}

function write(ids: number[]) {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(ids))
  window.dispatchEvent(new Event(EVENT))
}

let cache = read()
let cacheRaw = localStorage.getItem(STORAGE_KEY)

export const trackingService = {
  getIds(): number[] {
    const raw = localStorage.getItem(STORAGE_KEY)
    if (raw !== cacheRaw) {
      cacheRaw = raw
      cache = read()
    }
    return cache // stable reference for useSyncExternalStore
  },
  isTracked: (id: number) => read().includes(id),
  add: (id: number) => write([...new Set([...read(), id])]),
  remove: (id: number) => write(read().filter((x) => x !== id)),
  toggle(id: number) {
    if (this.isTracked(id)) this.remove(id)
    else this.add(id)
  },
  subscribe(callback: () => void) {
    window.addEventListener(EVENT, callback)
    window.addEventListener('storage', callback)
    return () => {
      window.removeEventListener(EVENT, callback)
      window.removeEventListener('storage', callback)
    }
  },
}