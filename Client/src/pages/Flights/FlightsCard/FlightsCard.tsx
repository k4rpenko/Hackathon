import React from "react";
import styles from "./FlightsCard.module.css";

export interface Flight {
  id: number;
  flightNumber: string;
  carrier: string;
  from: string;       
  to: string;          
  scheduled: string;    
  status: string;     
  gate?: string;
  boardingTime?: string;
}

export const FlightCard: React.FC<Flight> = ({
  flightNumber,
  carrier,
  from,
  to,
  scheduled,
  status,
  gate,
  boardingTime,
}) => {
  return (
    <div className={styles.card}>
      <h3 className={styles.title}>
        {flightNumber} <span className={styles.carrier}>({carrier})</span>
      </h3>

      <p className={styles.route}>
        {from} → {to}
      </p>

      <p className={styles.scheduled}>Scheduled: {scheduled}</p>

      <p className={styles.status}>{status}</p>

      {gate && <p className={styles.gate}>Gate: {gate}</p>}
      {boardingTime && (
        <p className={styles.boarding}>Boarding: {boardingTime}</p>
      )}
    </div>
  );
};