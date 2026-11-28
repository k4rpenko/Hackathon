import { Cards } from '../../../components/Cards/Cards';
import styles from './Hero.module.css'
import vector2 from '/src/assets/Vector2.svg';  
import vector3 from '/src/assets/Vector3.svg';

export function Hero() {
    return <div className={styles.hero}>
        <div className="container">
            <div className={styles.live}>
                <div className={styles.liveImg}></div>
                <div className={styles.liveText}>
                    LIVE PASSENGER UTILITY PORTAL
                </div>
            </div>
            <h2 className={styles.heroTitle}>Your Flight Companion: Bratislava (BTS) → Košice (KSC)</h2>
            <div className={styles.block}>

                <div className={styles.blockContainer}>
                    <div className={styles.blockIMG}>
                        <img src={vector2} alt="" />
                    </div>

                    <div className={styles.info}>

                        <div className={styles.infoName}>
                            Flight FR 1234
                        </div>

                        <div className={styles.infoTo}>
                            BTS → KSC
                        </div>

                        <div className={styles.infoDate}>
                            Today
                        </div>

                    </div>

                    <button className={styles.blockMore}>
                        <img src={vector3} alt="" />
                    </button>

                    <a href='#' className={styles.blockInfo}>Update</a>
                </div>

            </div>

            <Cards/>

        </div>
    </div>
}
