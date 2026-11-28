using Core.Enums;

namespace ParsData.Infrastructure;

public sealed record AirportInfo(
    AirportCode Code, string Iata, string Icao, double Lat, double Lon, string Name, string City)
{
    public string Slug => Iata.ToLowerInvariant();
}

public static class AirportCatalog
{
    public static readonly AirportInfo[] All =
    [
        new(AirportCode.BTS, "BTS", "LZIB", 48.17000, 17.21278, "Bratislava M. R. Štefánik Airport", "Bratislava"),
        new(AirportCode.KSC, "KSC", "LZKZ", 48.66306, 21.24111, "Košice International Airport", "Košice"),
    ];

    public static AirportInfo Get(AirportCode code) => All.First(a => a.Code == code);
}
