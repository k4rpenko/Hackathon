import React from "react";
import styles from "./TicketList.module.css";

export interface Ticket {
  id: number;
  passenger: string;
  flightNumber: string;
  carrier: string;
  from: string;
  to: string;
  scheduled: string;
  seat: string;
  status: string;
  gate?: string;
  boardingTime?: string;
}

export const TicketList: React.FC<Ticket> = ({
  passenger,
  flightNumber,
  carrier,
  from,
  to,
  scheduled,
  seat,
  status,
  gate,
  boardingTime,
}) => {
  return (
    <div className={styles.card}>
      <h3 className={styles.title}>
        {flightNumber} <span className={styles.carrier}>({carrier})</span>
      </h3>

      <p className={styles.passenger}>{passenger}</p>

      <p className={styles.route}>
        {from} → {to}
      </p>

      <p className={styles.scheduled}>Scheduled: {scheduled}</p>

      <p className={styles.seat}>Seat: {seat}</p>

      <p className={styles.status}>{status}</p>

      {gate && <p className={styles.gate}>Gate: {gate}</p>}
      {boardingTime && (
        <p className={styles.boarding}>Boarding: {boardingTime}</p>
      )}
    </div>
  );
};
