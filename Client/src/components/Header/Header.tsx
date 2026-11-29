import { Link } from "react-router-dom";
import styles from './Header.module.css'
import { Nav } from "../Nav/Nav";
import { Icons } from "../../assets/Icons/Icons";
import { AirportSelector } from "../AirportSelector/AirportSelector";

export function Header() {
    return <header className={styles.header}>
      <div className="container">
        <div className={styles.headerBody}>
            <Link className={styles.headerTitle} to="/"><span>MAGENTA</span> <span className={styles.leftTitle}>AIRPORT</span></Link>

            <AirportSelector compact />
            <Nav/>

            <Icons/>
          </div>
      </div>
    </header>
}
