import { Icons } from '../../assets/Icons/Icons';
import styles from './Footer.module.css'
import { Link } from "react-router-dom";

export function Footer() {
    return <footer className={styles.footer}>
        <div className='container'>

            <div className={styles.footerBody}>
                <Link className={styles.footerTitle} to="/"><span>MAGENTA</span> AIRPORT</Link>

                <div>@2026</div>

                <Icons/>
            </div>

        </div>
    </footer>
}
