using Core.Enums;

namespace Core.Entities;

public sealed class FlightDB
{
    public long Id { get; set; }
    public required string FlightNumber { get; set; }
    public required string OperatingCarrier { get; set; }
    public long? OperatingAirlineId { get; set; }
    public AirportCode AirportCode { get; set; }
    public PassengerStage Stage { get; set; }
    public required string OtherAirportIataCode { get; set; }
    public DateOnly ServiceDateLocal { get; set; }
    public DateTimeOffset ScheduledAtUtc { get; set; }
    public required string ScheduleSourceKey { get; set; }
    public DateTimeOffset ScheduleCheckedAtUtc { get; set; }
}
