using Core.Enums;

namespace Core.Entities;

public sealed class TransitDepartureDB
{
    public AirportCode AirportCode { get; set; }
    public required string Route { get; set; }
    public required string Stop { get; set; }
    public required string Direction { get; set; }
    public DateOnly ServiceDateLocal { get; set; }
    public TimeOnly DepartureTimeLocal { get; set; }
    public required string SourceKey { get; set; }
    public DateOnly CheckedOn { get; set; }
}
