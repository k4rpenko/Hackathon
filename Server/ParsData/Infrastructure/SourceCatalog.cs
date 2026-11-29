using Core.Entities;

namespace ParsData.Infrastructure;

/// <summary>Єдине місце, де описані "картки джерел" (DataSources) — їх же використовує перевірка свіжості фактів.</summary>
public static class SourceCatalog
{
    public const string Avionio = "avionio.board";
    public const string BtsBoard = "bts.aero.flights";
    public const string KscLive = "airportkosice.live";
    public const string KscSchedule = "airportkosice.schedule";
    public const string AdsbLol = "adsb.lol.live";
    public const string AdsbDb = "adsbdb.aircraft";
    public const string OurAirports = "ourairports.airports";
    public const string OpenFlights = "openflights.airlines";
    public const string Metar = "noaa.awc.metar";

    public static readonly DataSourceDB[] All =
    [
        new() { Key = BtsBoard, Publisher = "Letisko M. R. Štefánika – Airport Bratislava, a.s.", Title = "Arrivals / Departures (official flight board)", Url = "https://www.bts.aero/en/flights/arrivals-departures/", Section = "Current departures / arrivals" },
        new() { Key = KscLive, Publisher = "Letisko Košice – Airport Košice, a.s.", Title = "Official live departures / arrivals board", Url = "https://www.airportkosice.sk/en", Section = "Departures / Arrivals" },
        new() { Key = KscSchedule, Publisher = "Letisko Košice – Airport Košice, a.s.", Title = "Official flight schedule (planned times)", Url = "https://www.airportkosice.sk/en/for-passengers/flight-schedule", Section = "Flight schedule" },
        new() { Key = Avionio, Publisher = "Avionio.com", Title = "Live departures & arrivals boards (BTS, KSC)", Url = "https://www.avionio.com/en/airports-by-country/sk", Section = "Slovakia airports" },
        new() { Key = AdsbLol, Publisher = "adsb.lol community ADS-B network", Title = "Live aircraft positions API (non-commercial)", Url = "https://api.adsb.lol/docs", Section = "v2/point" },
        new() { Key = AdsbDb, Publisher = "adsbdb.com", Title = "Aircraft & callsign route database", Url = "https://www.adsbdb.com/", Section = "v0/aircraft, v0/callsign" },
        new() { Key = OurAirports, Publisher = "OurAirports", Title = "Airports open data (public domain)", Url = "https://ourairports.com/data/", Section = "airports.csv" },
        new() { Key = OpenFlights, Publisher = "OpenFlights", Title = "Airlines database (ODbL)", Url = "https://openflights.org/data.html", Section = "airlines.dat" },
        new() { Key = "dpb.gtfs", Publisher = "Dopravný podnik Bratislava, a.s.", Title = "GTFS static feed (CC-BY-4.0)", Url = "https://www.transit.land/feeds/f-u2s1vm0ergtc~bratislava", Section = "Routes 61, N61 – stop Letisko" },
        new() { Key = "dpmk.timetable", Publisher = "Dopravný podnik mesta Košice (DPMK) / imhd.sk", Title = "Bus line 23 timetable (manual import)", Url = "https://airportkosice.sk/en/for-passengers/transport-to-the-airport", Section = "Line 23 – stop Letisko" },
        new() { Key = Metar, Publisher = "NOAA Aviation Weather Center", Title = "METAR observations API", Url = "https://aviationweather.gov/data/api/", Section = "LZIB, LZKZ" },
        new() { Key = "kosice.airport.faq", Publisher = "Letisko Košice – Airport Košice, a.s.", Title = "Frequently asked questions", Url = "https://www.airportkosice.sk/en/passengers/frequently-asked-questions", Section = "Opening hours, arrival time, medicines, parking, pets, delays" },
        new() { Key = "kosice.airport.transport", Publisher = "Letisko Košice – Airport Košice, a.s.", Title = "Transport to the airport", Url = "https://airportkosice.sk/en/for-passengers/transport-to-the-airport", Section = "Bus 23" },
        new() { Key = "bts.airport.transport.from", Publisher = "Letisko M. R. Štefánika – Airport Bratislava, a.s.", Title = "Transport from the airport", Url = "https://www.bts.aero/en/parking-and-transport/transport-from-the-airport/", Section = "Public transport – bus 61" },
        new() { Key = "bts.airport.transport.to", Publisher = "Letisko M. R. Štefánika – Airport Bratislava, a.s.", Title = "Transport to the airport", Url = "https://www.bts.aero/en/parking-and-transport/transport-to-the-airport/", Section = "Public transport – tickets, bus stop" },
        new() { Key = "bts.airport.about", Publisher = "Letisko M. R. Štefánika – Airport Bratislava, a.s.", Title = "About the airport", Url = "https://www.bts.aero/en/airport/about-us/company-profile/about-airport/", Section = "Terminals" },
        new() { Key = "imhd.sk.ba.airport", Publisher = "imhd.sk (Bratislava public transport portal)", Title = "Getting to the Airport", Url = "https://imhd.sk/ba/doc/en/18932/Getting-to-the-Airport", Section = "Routes 61, N61" },
        new() { Key = "eu.reg261", Publisher = "European Parliament and Council", Title = "Regulation (EC) No 261/2004 – air passenger rights", Url = "https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:32004R0261", Section = "Art. 5–9: cancellation, delay, assistance, compensation" },
    ];

    public static readonly Dictionary<string, DataSourceDB> ByKey = All.ToDictionary(s => s.Key);
}
