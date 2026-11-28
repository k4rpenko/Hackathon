using Core.Enums;

namespace Core.Entities;

public sealed class AirportDB
{
    public AirportCode Code { get; set; }
    public required string Name { get; set; }
    public required string City { get; set; }
    public required string TimeZoneId { get; set; }
}
