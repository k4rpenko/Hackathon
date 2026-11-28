namespace Core.DTO;

public sealed class FlightSearchFilterDto
{
    public string Airport { get; set; } = "BTS";
    public string? Search { get; set; }
    public string? Stage { get; set; }
    public DateOnly? Date { get; set; }
    public string? Status { get; set; }
    public string? Airline { get; set; }
    public string? Destination { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
