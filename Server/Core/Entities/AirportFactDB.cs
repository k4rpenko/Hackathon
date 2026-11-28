using Core.Enums;

namespace Core.Entities;

public sealed class AirportFactDB
{
    public required string Key { get; set; }
    public required string SourceKey { get; set; }
    public AirportCode? AirportCode { get; set; }
    public PassengerStage Stage { get; set; }
    public required string ValueJson { get; set; }
    public DateOnly CheckedOn { get; set; }
    public DateOnly ReviewAfter { get; set; }
}
