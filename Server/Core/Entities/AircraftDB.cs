namespace Core.Entities;

public sealed class AircraftDB
{
    public long Id { get; set; }
    public required string Registration { get; set; }
    public string? Manufacturer { get; set; }
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public int? ManufactureYear { get; set; }
    public string? OwnerName { get; set; }
    public string? IcaoTypeCode { get; set; }
    public long? OperatorAirlineId { get; set; }
    public required string SourceKey { get; set; }
    public DateTimeOffset CheckedAtUtc { get; set; }
}
