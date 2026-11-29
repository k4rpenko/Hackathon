import { useState } from 'react'
import styles from './Blocks.module.css'

export type Brand = 'dpb' | 'dpmk' | 'bolt' | 'booking'

const BRANDS: Record<Brand, { name: string; src: string }> = {
  dpb: { name: 'Dopravný podnik Bratislava', src: 'https://seeklogo.com/images/D/dopravny-podnik-bratislava-logo-CCA22927BD-seeklogo.com.png' },
  dpmk: { name: 'Dopravný podnik mesta Košice', src: 'https://www.dpmk.sk/themes/dpmk/logo-og.png' },
  bolt: { name: 'Bolt', src: 'https://upload.wikimedia.org/wikipedia/commons/6/68/Bolt_Technology_logo.svg' },
  booking: { name: 'Booking.com', src: 'https://upload.wikimedia.org/wikipedia/commons/b/be/Booking.com_logo.svg' },
}

export function BrandLogo({ brand, compact = false }: { brand: Brand; compact?: boolean }) {
  const [failed, setFailed] = useState(false)
  const item = BRANDS[brand]
  return (
    <span className={`${styles.brand} ${styles[`brand_${brand}`]} ${compact ? styles.brandCompact : ''}`} title={item.name}>
      {failed
        ? <span className={styles.brandFallback}>{brand === 'dpb' ? 'DPB' : brand === 'dpmk' ? 'DPMK' : item.name}</span>
        : <img src={item.src} alt={item.name} loading="lazy" decoding="async" onError={() => setFailed(true)} />}
    </span>
  )
}
