import React from "react";
import styles from "./FlightsCard.module.css";
import type { FlightDto } from "../../../data/dto";
import { formatDay, formatTime, routeOf, statusMeta } from "../../../utils/format";

interface FlightCardProps {
  flight: FlightDto;
  tracked: boolean;
  onToggleTrack: (id: number) => void;
}

export const FlightCard: React.FC<FlightCardProps> = ({ flight, tracked, onToggleTrack }) => {
  const { from, to } = routeOf(flight);
  const status = statusMeta(flight.status);

  return (
    <div className={styles.card}>
      <div className={styles.top}>
        <h3 className={styles.title}>
          {flight.flightNumber}
          {flight.airline && <span className={styles.carrier}>({flight.airline})</span>}
        </h3>
        <span className={styles.stage}>{flight.stage === "Departure" ? "DEP" : "ARR"}</span>
      </div>

      <p className={styles.route}>
        {from} → {to}
      </p>

      <p className={styles.scheduled}>
        {flight.stage === "Departure" ? "Departs" : "Arrives"}: {formatDay(flight.scheduledAtUtc)}{" "}
        {formatTime(flight.scheduledAtUtc)}
      </p>

      <p className={`${styles.status} ${styles[status.tone]}`}>{status.label}</p>

      <p className={styles.gate}>Gate: {flight.gate ?? "TBA"}</p>

      <button
        className={`${styles.track} ${tracked ? styles.tracked : ""}`}
        onClick={() => onToggleTrack(flight.id)}
      >
        {tracked ? "✓ In My Ticket" : "+ Track flight"}
      </button>
    </div>
  );
};