import React from "react";
import styles from "./TicketList.module.css";
import type { FlightDto } from "../../../data/dto";
import { formatDay, formatTime, routeOf, statusMeta } from "../../../utils/format";

interface TicketListProps {
  flight: FlightDto;
  passenger?: string | null;
  onRemove: (id: number) => void;
}

export const TicketList: React.FC<TicketListProps> = ({ flight, passenger, onRemove }) => {
  const { from, to } = routeOf(flight);
  const status = statusMeta(flight.status);

  return (
    <div className={styles.card}>
      <h3 className={styles.title}>
        {flight.flightNumber}
        {flight.airline && <span className={styles.carrier}>({flight.airline})</span>}
      </h3>

      {passenger && <p className={styles.passenger}>{passenger}</p>}

      <p className={styles.route}>
        {from} → {to}
      </p>

      <p className={styles.scheduled}>
        {flight.stage === "Departure" ? "Departs" : "Arrives"}: {formatDay(flight.scheduledAtUtc)}{" "}
        {formatTime(flight.scheduledAtUtc)}
      </p>

      <p className={styles.gate}>Gate: {flight.gate ?? "TBA"}</p>

      <p className={`${styles.status} ${styles[status.tone]}`}>{status.label}</p>

      <button className={styles.remove} onClick={() => onRemove(flight.id)}>
        Remove
      </button>
    </div>
  );
};