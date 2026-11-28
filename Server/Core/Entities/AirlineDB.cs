namespace Core.Entities;

public sealed class AirlineDB
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public string? IataCode { get; set; }
    public string? IcaoCode { get; set; }
    public required string SourceKey { get; set; }
    public DateOnly CheckedOn { get; set; }
}
