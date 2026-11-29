import { useSyncExternalStore } from 'react'
import { trackingService } from '../services/tracking.service'

export function useTrackedIds(): number[] {
  return useSyncExternalStore(trackingService.subscribe, () => trackingService.getIds())
}