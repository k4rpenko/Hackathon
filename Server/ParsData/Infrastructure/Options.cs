using Core.Enums;

namespace ParsData.Infrastructure;

public sealed class ParserOptions
{
    public bool EnsureSchema { get; set; }
    public string UserAgent { get; set; } = "AirportGuideHackathon/1.0";
    public IntervalOptions Intervals { get; set; } = new();

    public string AvionioBase { get; set; } = "https://www.avionio.com";
    public string BtsDeparturesUrl { get; set; } = "";
    public string BtsArrivalsUrl { get; set; } = "";
    public string KscLiveUrl { get; set; } = "https://www.airportkosice.sk/en";
    public string KscScheduleUrl { get; set; } = "https://www.airportkosice.sk/en/for-passengers/flight-schedule";
    public string OurAirportsCsvUrl { get; set; } = "";
    public string OpenFlightsAirlinesUrl { get; set; } = "";
    public string AdsbLolBase { get; set; } = "https://api.adsb.lol";
    public string AdsbDbBase { get; set; } = "https://api.adsbdb.com";
    public string MetarUrl { get; set; } = "https://aviationweather.gov/api/data/metar";
    public int AircraftRadiusNm { get; set; } = 25;
    public int TransitDays { get; set; } = 2;
    public List<GtfsFeedOptions> Gtfs { get; set; } = [];
}

public sealed class IntervalOptions
{
    public int FlightsSeconds { get; set; } = 60;
    public int AircraftSeconds { get; set; } = 60;
    public int WeatherSeconds { get; set; } = 60;
    public int FactsSeconds { get; set; } = 3600;
    public int TransitSeconds { get; set; } = 3600;
    public int ReferenceSeconds { get; set; } = 86400;
}

public sealed class GtfsFeedOptions
{
    public AirportCode Airport { get; set; }
    public string SourceKey { get; set; } = "";
    public string Url { get; set; } = "";
    public string? LocalCsv { get; set; }
    public string[] StopNameContains { get; set; } = [];
}
