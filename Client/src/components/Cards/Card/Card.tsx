import React from 'react';
import styles from './Card.module.css'; 

export interface CardProps {
  name: string;
  status: string;
  info: string;
}

export const Card: React.FC<CardProps> = ({ name, status, info }) => {
  return (
    <div className={styles.card}>
      <h3 className={styles.name}>{name}</h3>
      <p className={styles.status}>{status}</p>
      <p className={styles.info}>{info}</p>
    </div>
  );
};