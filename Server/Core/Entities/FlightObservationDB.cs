using Core.Enums;

namespace Core.Entities;

public sealed class FlightObservationDB
{
    public long Id { get; set; }
    public long FlightId { get; set; }
    public long? AircraftId { get; set; }
    public string? ReportedAircraftTypeCode { get; set; }
    public required string SourceKey { get; set; }
    public FlightStatus Status { get; set; }
    public string? RawStatus { get; set; }
    public string? Gate { get; set; }
    public DateTimeOffset? ScheduledAtUtc { get; set; }
    public DateTimeOffset? EstimatedAtUtc { get; set; }
    public DateTimeOffset? ActualAtUtc { get; set; }
    public DateTimeOffset? SourceUpdatedAtUtc { get; set; }
    public DateTimeOffset RetrievedAtUtc { get; set; }
    public DateTimeOffset RefreshAfterUtc { get; set; }
}
