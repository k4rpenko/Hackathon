using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ParsData.Db;
using ParsData.Infrastructure;

namespace ParsData.Parsers;

/// <summary>Таблиця DataSources — "картки джерел", на які посилаються всі інші таблиці (SourceKey).</summary>
public sealed class DataSourcesParser(IDbContextFactory<ParsDbContext> dbf, IOptions<ParserOptions> opt) : IParser
{
    public string Name => "data-sources";
    public int Order => 0;
    public TimeSpan Interval => TimeSpan.FromSeconds(opt.Value.Intervals.ReferenceSeconds);

    public async Task RunAsync(CancellationToken ct)
    {
        await using var db = await dbf.CreateDbContextAsync(ct);
        var existing = await db.DataSources.ToDictionaryAsync(s => s.Key, ct);
        foreach (var s in SourceCatalog.All)
        {
            if (existing.TryGetValue(s.Key, out var e))
            {
                e.Publisher = s.Publisher; e.Title = s.Title; e.Url = s.Url; e.Section = s.Section;
            }
            else db.DataSources.Add(new DataSourceDB { Key = s.Key, Publisher = s.Publisher, Title = s.Title, Url = s.Url, Section = s.Section });
        }
        await db.SaveChangesAsync(ct);
    }
}

/// <summary>Таблиця Airports (BTS, KSC) з OurAirports (public domain).</summary>
public sealed class AirportsParser(IDbContextFactory<ParsDbContext> dbf, ReferenceData refs, IOptions<ParserOptions> opt) : IParser
{
    public string Name => "airports";
    public int Order => 0;
    public TimeSpan Interval => TimeSpan.FromSeconds(opt.Value.Intervals.ReferenceSeconds);

    public async Task RunAsync(CancellationToken ct)
    {
        try { await refs.EnsureAsync(ct); } catch { /* офлайн-fallback нижче */ }
        await using var db = await dbf.CreateDbContextAsync(ct);
        foreach (var ap in AirportCatalog.All)
        {
            var r = refs.Airports.FirstOrDefault(a => a.Ident == ap.Icao);
            var name = r?.Name is { Length: > 0 } n ? n : ap.Name;
            var city = r?.Municipality ?? ap.City;
            var row = await db.Airports.FindAsync([ap.Code], ct);
            if (row is null)
                db.Airports.Add(new AirportDB { Code = ap.Code, Name = name, City = city, TimeZoneId = "Europe/Bratislava" });
            else { row.Name = name; row.City = city; row.TimeZoneId = "Europe/Bratislava"; }
        }
        await db.SaveChangesAsync(ct);
    }
}

/// <summary>Таблиця Airlines з OpenFlights (активні, з IATA і/або ICAO). Нові перевізники з табло додає FlightWriter.</summary>
public sealed class AirlinesParser(IDbContextFactory<ParsDbContext> dbf, ReferenceData refs, IOptions<ParserOptions> opt) : IParser
{
    public string Name => "airlines";
    public int Order => 0;
    public TimeSpan Interval => TimeSpan.FromSeconds(opt.Value.Intervals.ReferenceSeconds);

    public async Task RunAsync(CancellationToken ct)
    {
        await refs.EnsureAsync(ct);
        await using var db = await dbf.CreateDbContextAsync(ct);
        var today = Tz.TodayLocal;
        var existing = await db.Airlines.ToListAsync(ct);
        var byIcao = existing.Where(a => a.IcaoCode != null).GroupBy(a => a.IcaoCode!).ToDictionary(g => g.Key, g => g.First());
        var byIataName = existing.Where(a => a.IcaoCode == null && a.IataCode != null)
            .GroupBy(a => a.IataCode + "|" + Text.Fold(a.Name)).ToDictionary(g => g.Key, g => g.First());

        foreach (var r in refs.Airlines)
        {
            AirlineDB? row = null;
            var nameKey = r.Iata + "|" + Text.Fold(r.Name);
            if (r.Icao != null) byIcao.TryGetValue(r.Icao, out row);
            else byIataName.TryGetValue(nameKey, out row);

            if (row is null)
            {
                row = new AirlineDB { Name = r.Name, IataCode = r.Iata, IcaoCode = r.Icao, SourceKey = SourceCatalog.OpenFlights, CheckedOn = today };
                db.Airlines.Add(row);
                if (r.Icao != null) byIcao[r.Icao] = row; else byIataName[nameKey] = row;
            }
            else
            {
                if (row.Name != r.Name) row.Name = r.Name;
                if (row.IataCode != r.Iata) row.IataCode = r.Iata;
                if (row.CheckedOn != today) row.CheckedOn = today;
            }
        }
        await db.SaveChangesAsync(ct);
    }
}
