import React from 'react';
import styles from './Card.module.css';
import type { Tone } from '../../../utils/format';


export interface CardProps {
  name: string;
  status: string;
  info: string;
  tone?: Tone;
  loading?: boolean;
}

export const Card: React.FC<CardProps> = ({ name, status, info, tone = 'muted', loading }) => {
  return (
    <div className={styles.card}>
      <h3 className={styles.name}>
        {name}
        <span className={`${styles.dot} ${styles[tone]}`} />
      </h3>
      {loading ? (
        <>
          <p className={`${styles.status} ${styles.placeholder}`}>Loading…</p>
          <p className={styles.info}>&nbsp;</p>
        </>
      ) : (
        <>
          <p className={`${styles.status} ${styles[`text_${tone}`]}`}>{status}</p>
          <p className={styles.info}>{info}</p>
        </>
      )}
    </div>
  );
};