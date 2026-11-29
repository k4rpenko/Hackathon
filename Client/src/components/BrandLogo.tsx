import { useState } from 'react'
import styles from './BrandLogo.module.css'

/** Images are rendered in the UI (never as source links). Brand assets are
 * served by the corresponding airport / transit operator or Wikimedia Commons.
 * The text fallback is deliberately visible when an image cannot be loaded.
 */
export type BrandId =
  | 'bts' | 'ksc' | 'dpb' | 'dpmk'
  | 'zssk' | 'regiojet' | 'flixbus' | 'slovaklines'
  | 'bolt' | 'booking'

type AirportCode = 'BTS' | 'KSC'

const LOGOS: Record<BrandId, { name: string; short: string; url: string }> = {
  bts: {
    name: 'Bratislava Airport', short: 'BTS',
    url: 'https://images.seeklogo.com/logo-png/37/1/bts-aero-bratislava-airport-logo-png_seeklogo-376551.png',
  },
  ksc: {
    name: 'Košice International Airport', short: 'KSC',
    url: 'https://www.airportkosice.sk/sites/default/files/2017-08/logo_0.png',
  },
  dpb: {
    name: 'Dopravný podnik Bratislava', short: 'DPB',
    url: 'https://seeklogo.com/images/D/dopravny-podnik-bratislava-logo-CCA22927BD-seeklogo.com.png',
  },
  dpmk: {
    name: 'Dopravný podnik mesta Košice', short: 'DPMK',
    url: 'https://www.dpmk.sk/themes/dpmk/logo-og.png',
  },
  zssk: {
    name: 'Železničná spoločnosť Slovensko', short: 'ZSSK',
    url: 'https://upload.wikimedia.org/wikipedia/commons/1/19/%C5%BDelezni%C4%8Dn%C3%A1_spolo%C4%8Dnos%C5%A5_Slovensko_logo.svg',
  },
  regiojet: {
    name: 'RegioJet', short: 'RegioJet',
    url: 'https://upload.wikimedia.org/wikipedia/commons/6/60/Regiojet_logo.svg',
  },
  flixbus: {
    name: 'FlixBus', short: 'FlixBus',
    url: 'https://commons.wikimedia.org/wiki/Special:FilePath/Flixbus_201x_logo.svg',
  },
  slovaklines: {
    name: 'Slovak Lines', short: 'Slovak Lines',
    url: 'https://www.slovaklines.sk/wp-content/uploads/2022/05/slovak-lines-logo.svg',
  },
  bolt: {
    name: 'Bolt', short: 'Bolt',
    url: 'https://upload.wikimedia.org/wikipedia/commons/6/68/Bolt_Technology_logo.svg',
  },
  booking: {
    name: 'Booking.com', short: 'Booking',
    url: 'https://upload.wikimedia.org/wikipedia/commons/b/be/Booking.com_logo.svg',
  },
}

export const airportBrand = (airport: string): BrandId =>
  airport.toUpperCase() === 'KSC' ? 'ksc' : 'bts'

export const cityTransportBrand = (airport: string): BrandId =>
  airport.toUpperCase() === 'KSC' ? 'dpmk' : 'dpb'

export function BrandLogo({
  brand, size = 'mark',
}: { brand: BrandId; size?: 'mark' | 'wordmark' | 'mini' }) {
  const [broken, setBroken] = useState(false)
  const asset = LOGOS[brand]
  return (
    <span className={`${styles.logo} ${styles[size]}`} title={asset.name}>
      {!broken ? (
        <img
          alt={asset.name}
          src={asset.url}
          decoding="async"
          loading="lazy"
          onError={() => setBroken(true)}
        />
      ) : (
        <span className={styles.fallback} role="img" aria-label={`${asset.name} logo unavailable`}>
          {asset.short}
        </span>
      )}
    </span>
  )
}

export function BrandGroup({
  brands, size = 'mark',
}: { brands: readonly BrandId[]; size?: 'mark' | 'wordmark' | 'mini' }) {
  return (
    <span className={styles.group}>
      {brands.map((brand) => <BrandLogo key={brand} brand={brand} size={size} />)}
    </span>
  )
}

export type { AirportCode }
