using Core.Entities;
using Core.Enums;

namespace GateGuide.Assistant;

/// <summary>
/// Decides whether a departure is delayed, rescheduled or cancelled. Pure logic, so it is easy to test.
/// Honest uncertainty: stale or conflicting data still yields a result, but with Confirmed = false.
/// </summary>
internal static class DisruptionDetector
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bratislava");

    private static DateOnly LocalDay(DateTimeOffset value) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, Zone).DateTime);

    /// <summary>Estimated time at least this much later than scheduled counts as "rescheduled".</summary>
    internal const int RescheduledThresholdMinutes = 30;

    internal static DisruptionInfo? Detect(FlightDB flight, FlightObservationDB? latest,
        IReadOnlyCollection<FlightObservationDB> freshStatuses, bool statusConflict, DateTimeOffset now)
    {
        if (flight.Stage != PassengerStage.Departure || latest is null)
            return null;

        int? minutes = latest.EstimatedAtUtc is { } estimated
            ? (int)Math.Round((estimated - flight.ScheduledAtUtc).TotalMinutes)
            : null;

        if (statusConflict)
            return freshStatuses.Any(o => o.Status is FlightStatus.Delayed or FlightStatus.Cancelled)
                ? new("possible", false, minutes is > 0 ? minutes : null)
                : null;

        var confirmed = latest.RefreshAfterUtc > now;
        // A new time on the next local day means the passenger may need a place to sleep.
        var nextDay = latest.EstimatedAtUtc is { } eta && LocalDay(eta) > LocalDay(flight.ScheduledAtUtc);
        return latest.Status switch
        {
            FlightStatus.Cancelled => new("cancelled", confirmed, null),
            FlightStatus.Delayed => new(nextDay ? "next_day" : "delayed", confirmed, minutes is > 0 ? minutes : null),
            FlightStatus.Departed or FlightStatus.Landed or FlightStatus.Diverted => null,
            _ when minutes >= RescheduledThresholdMinutes => new(nextDay ? "next_day" : "rescheduled", confirmed, minutes),
            _ => null
        };
    }
}
