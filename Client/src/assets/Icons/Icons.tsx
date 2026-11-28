import styles from './Icons.module.css'

export function Icons() {
    return <div className={styles.icons}>
              <a
                aria-label="Instagram"
                className={styles.icon}
                href="https://www.instagram.com/magentaexperiencecenterba/"
                target="_blank"
                rel="noopener noreferrer"
                style={{ "--icon-url": "url('/instagram-icon.svg')" } as React.CSSProperties}
              >
                <span />
              </a>

              <a
                aria-label="LinkedIn"
                className={styles.icon}
                href="https://www.linkedin.com/company/magenta-experience-center-bratislava/"
                target="_blank"
                rel="noopener noreferrer"
                style={{ "--icon-url": "url('/linkedin-icon.svg')" } as React.CSSProperties}
              >
                <span />
              </a>

              <a
                aria-label="Telekom"
                className={styles.icon}
                href="https://www.telekom.sk/"
                target="_blank"
                rel="noopener noreferrer"
                style={{ "--icon-url": "url('/T-icon.svg')" } as React.CSSProperties}
              >
                <span />
              </a>
            </div>
}
