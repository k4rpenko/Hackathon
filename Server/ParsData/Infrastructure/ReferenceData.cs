using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Options;

namespace ParsData.Infrastructure;

public sealed record RefAirport(string Ident, string Type, string Name, string? Municipality, string? Iata,
    string? Country, double Lat, double Lon, bool Scheduled);

public sealed record RefAirline(string Name, string? Iata, string? Icao, string? Country);

/// <summary>
/// Довідники з відкритих даних: OurAirports (аеропорти, public domain) і OpenFlights (авіакомпанії, ODbL).
/// Завантажуються раз на добу; використовуються парсерами Airports/Airlines і для "назва міста -> IATA".
/// </summary>
public sealed class ReferenceData(IHttpClientFactory http, IOptions<ParserOptions> opt, ILogger<ReferenceData> log)
{
    readonly SemaphoreSlim _lock = new(1, 1);
    DateTimeOffset _loaded = DateTimeOffset.MinValue;
    List<RefAirport> _airports = [];
    List<RefAirline> _airlines = [];
    ILookup<string, RefAirport> _byCity = Enumerable.Empty<RefAirport>().ToLookup(_ => "");

    public IReadOnlyList<RefAirport> Airports => _airports;
    public IReadOnlyList<RefAirline> Airlines => _airlines;

    public async Task EnsureAsync(CancellationToken ct, bool force = false)
    {
        if (!force && _airports.Count > 0 && DateTimeOffset.UtcNow - _loaded < TimeSpan.FromHours(24)) return;
        await _lock.WaitAsync(ct);
        try
        {
            if (!force && _airports.Count > 0 && DateTimeOffset.UtcNow - _loaded < TimeSpan.FromHours(24)) return;

            var c = http.CreateClient("default");
            c.Timeout = TimeSpan.FromMinutes(3);
            var o = opt.Value;

            var airportsCsv = await c.GetStringAsync(o.OurAirportsCsvUrl, ct);
            var airlinesDat = await c.GetStringAsync(o.OpenFlightsAirlinesUrl, ct);

            _airports = ParseAirports(airportsCsv);
            _airlines = ParseAirlines(airlinesDat);
            _byCity = _airports
                .Where(a => a.Iata != null && a.Scheduled && a.Municipality != null)
                .ToLookup(a => Text.Fold(a.Municipality));
            _loaded = DateTimeOffset.UtcNow;
            log.LogInformation("Довідники: {A} аеропортів, {L} авіакомпаній", _airports.Count, _airlines.Count);
        }
        finally { _lock.Release(); }
    }

    /// <summary>"LONDON-STANSTED" / "PRAGUE" / "PALMA DE MALLORCA" -> IATA (STN / PRG / PMI).</summary>
    public string? ResolveIata(string boardName)
    {
        var key = Text.Fold(boardName);
        if (key.Length == 0) return null;
        var parts = key.Split('-', 2, StringSplitOptions.TrimEntries);
        var city = parts[0];
        var qual = parts.Length > 1 ? parts[1] : null;

        List<RefAirport> cands = _byCity[city].ToList();
        if (cands.Count == 0)
            cands = _airports.Where(a => a.Iata != null && a.Scheduled && Text.Fold(a.Name).Contains(city)).ToList();
        if (cands.Count == 0 && key.Contains('-'))
            cands = _airports.Where(a => a.Iata != null && a.Scheduled && Text.Fold(a.Name).Contains(key)).ToList();
        if (cands.Count == 0) return null;

        if (qual is not null)
        {
            var q = cands.Where(a => Text.Fold(a.Name).Contains(qual) || Text.Fold(a.Municipality).Contains(qual)).ToList();
            if (q.Count > 0) cands = q;
        }

        static int Rank(string t) => t switch { "large_airport" => 0, "medium_airport" => 1, _ => 2 };
        return cands.OrderBy(a => Rank(a.Type)).ThenBy(a => a.Name).First().Iata;
    }

    static string? N(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    static List<RefAirport> ParseAirports(string text)
    {
        var cfg = new CsvConfiguration(CultureInfo.InvariantCulture) { BadDataFound = null, MissingFieldFound = null, HeaderValidated = null };
        using var csv = new CsvReader(new StringReader(text), cfg);
        csv.Read(); csv.ReadHeader();
        var list = new List<RefAirport>(80_000);
        while (csv.Read())
        {
            double.TryParse(csv.GetField("latitude_deg"), NumberStyles.Float, CultureInfo.InvariantCulture, out var lat);
            double.TryParse(csv.GetField("longitude_deg"), NumberStyles.Float, CultureInfo.InvariantCulture, out var lon);
            list.Add(new RefAirport(
                csv.GetField("ident") ?? "", csv.GetField("type") ?? "", csv.GetField("name") ?? "",
                N(csv.GetField("municipality")), N(csv.GetField("iata_code")), N(csv.GetField("iso_country")),
                lat, lon, csv.GetField("scheduled_service") == "yes"));
        }
        return list;
    }

    static string? Clean(string? s)
    {
        s = s?.Trim();
        return string.IsNullOrEmpty(s) || s is "\\N" or "-" or "N/A" or "n/a" ? null : s;
    }

    static List<RefAirline> ParseAirlines(string text)
    {
        var cfg = new CsvConfiguration(CultureInfo.InvariantCulture)
        { HasHeaderRecord = false, BadDataFound = null, MissingFieldFound = null };
        using var csv = new CsvReader(new StringReader(text), cfg);
        var list = new List<RefAirline>(6_000);
        while (csv.Read())
        {
            var name = Clean(csv.GetField(1));
            var iata = Clean(csv.GetField(3));
            var icao = Clean(csv.GetField(4));
            var active = csv.GetField(7) == "Y";
            if (!active || name is null) continue;
            if (iata is { Length: not 2 }) iata = null;
            if (icao is { Length: not 3 }) icao = null;
            if (iata is null && icao is null) continue;
            list.Add(new RefAirline(name, iata, icao, Clean(csv.GetField(6))));
        }
        return list;
    }
}
