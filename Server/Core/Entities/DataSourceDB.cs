namespace Core.Entities;

public sealed class DataSourceDB
{
    public required string Key { get; set; }
    public required string Publisher { get; set; }
    public required string Title { get; set; }
    public required string Url { get; set; }
    public required string Section { get; set; }
}
