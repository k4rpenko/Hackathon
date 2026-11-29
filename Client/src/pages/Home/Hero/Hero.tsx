import { Cards } from '../../../components/Cards/Cards';
import type { CardProps } from '../../../components/Cards/Card/Card';
import type { FlightDto } from '../../../data/dto';
import { formatDay, formatTime, routeOf } from '../../../utils/format';
import styles from './Hero.module.css'
import vector2 from '/src/assets/Vector2.svg';

interface HeroProps {
    flights: FlightDto[];
    selected: FlightDto | null;
    destinationName: string | null;
    loading: boolean;
    cards: CardProps[];
    onSelect: (id: number) => void;
    onRefresh: () => void;
}

export function Hero({ flights, selected, destinationName, loading, cards, onSelect, onRefresh }: HeroProps) {
    const to = selected?.otherAirportIataCode;

    return <div className={styles.hero}>
        <div className="container">
            <div className={styles.live}>
                <div className={styles.liveImg}></div>
                <div className={styles.liveText}>
                    LIVE PASSENGER UTILITY PORTAL
                </div>
            </div>
            <h2 className={styles.heroTitle}>
                Your Flight Companion: Bratislava (BTS)
                {to ? ` → ${destinationName ? `${destinationName} ` : ''}(${to})` : ''}
            </h2>
            <div className={styles.block}>

                <div className={styles.blockContainer}>
                    <div className={styles.blockIMG}>
                        <img src={vector2} alt="" />
                    </div>

                    {flights.length > 0 ? (
                        <select
                            className={styles.select}
                            value={selected?.id ?? ''}
                            onChange={(e) => onSelect(Number(e.target.value))}
                        >
                            {flights.map((f) => {
                                const r = routeOf(f);
                                return (
                                    <option key={f.id} value={f.id}>
                                        Flight {f.flightNumber}  •  {r.from} → {r.to}  •  {formatDay(f.scheduledAtUtc)} {formatTime(f.scheduledAtUtc)}
                                    </option>
                                );
                            })}
                        </select>
                    ) : (
                        <div className={styles.info}>
                            {loading ? 'Loading flights…' : 'No upcoming flights'}
                        </div>
                    )}

                    <button className={styles.blockInfo} onClick={onRefresh} disabled={loading}>
                        {loading ? 'Updating…' : 'Update'}
                    </button>
                </div>

            </div>

            <Cards items={cards} />

        </div>
    </div>
}