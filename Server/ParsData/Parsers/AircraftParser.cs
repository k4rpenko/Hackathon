using System.Text.Json;
using System.Text.RegularExpressions;
using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ParsData.Db;
using ParsData.Infrastructure;

namespace ParsData.Parsers;

/// <summary>
/// Таблиця Aircraft + прив'язка літака до рейсу (FlightObservations.AircraftId / ReportedAircraftTypeCode).
/// 1) adsb.lol: живі ADS-B позивні, реєстрація (r), тип (t) навколо BTS і KSC;
/// 2) позивний -> номер рейсу (ICAO->IATA авіакомпанії; fallback adsbdb /callsign);
/// 3) adsbdb: виробник, власник/оператор за hex (не частіше 7 днів на літак).
/// Серійний номер і рік випуску у вільних джерелах недоступні -> лишаються NULL (чесно, не вигадуємо).
/// </summary>
public sealed partial class AircraftParser(
    IDbContextFactory<ParsDbContext> dbf, IHttpClientFactory http, IOptions<ParserOptions> opt, ILogger<AircraftParser> log) : IParser
{
    public string Name => "aircraft";
    public int Order => 1;
    public TimeSpan Interval => TimeSpan.FromSeconds(opt.Value.Intervals.AircraftSeconds);

    readonly Dictionary<string, (string? Iata, DateTimeOffset At)> _callsignCache = new();
    const int MaxEnrichPerRun = 6;

    sealed record Ac(string Hex, string Callsign, string Reg, string? Type, bool LowOrGround);

    public async Task RunAsync(CancellationToken ct)
    {
        var o = opt.Value;
        var client = http.CreateClient("default");
        var seen = new List<Ac>();

        foreach (var ap in AirportCatalog.All)
        {
            try
            {
                var url = $"{o.AdsbLolBase.TrimEnd('/')}/v2/point/{ap.Lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}/{ap.Lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}/{o.AircraftRadiusNm}";
                var json = await client.GetStringAsync(url, ct);
                seen.AddRange(ParseAdsb(json));
                await Task.Delay(1100, ct); // ліміт API: 1 запит/сек
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex) { log.LogWarning(ex, "[aircraft] adsb.lol {A} недоступний", ap.Iata); }
        }
        if (seen.Count == 0) return;
        seen = seen.GroupBy(a => a.Hex).Select(g => g.First()).ToList();

        await using var db = await dbf.CreateDbContextAsync(ct);
        var now = DateTimeOffset.UtcNow;
        var airlines = await db.Airlines.AsNoTracking().ToListAsync(ct);
        var icaoToIata = airlines.Where(a => a.IcaoCode != null && a.IataCode != null)
            .GroupBy(a => a.IcaoCode!).ToDictionary(g => g.Key, g => g.First().IataCode!);
        var airlineByIcao = airlines.Where(a => a.IcaoCode != null).GroupBy(a => a.IcaoCode!).ToDictionary(g => g.Key, g => g.First().Id);

        var window = (From: now.AddHours(-12), To: now.AddHours(12));
        var flights = await db.Flights.Where(f => f.ScheduledAtUtc >= window.From && f.ScheduledAtUtc <= window.To).ToListAsync(ct);
        var flightIds = flights.Select(f => f.Id).ToList();
        var obs = await db.FlightObservations.Where(x => flightIds.Contains(x.FlightId)).ToListAsync(ct);
        var latestObs = obs.GroupBy(x => (x.FlightId, x.SourceKey)).Select(g => g.OrderByDescending(x => x.Id).First()).ToList();
        var aircraftByReg = await db.Aircraft.ToDictionaryAsync(a => a.Registration, ct);

        int budget = MaxEnrichPerRun, matched = 0, upserted = 0;
        foreach (var ac in seen)
        {
            var flightNo = ToFlightNumber(ac.Callsign, icaoToIata);
            var hits = flightNo is null ? new List<Core.Entities.FlightDB>() : flights.Where(f => f.FlightNumber == flightNo).ToList();
            if (hits.Count == 0 && ac.Callsign.Length > 0 && !LooksLikeGa(ac.Callsign))
            {
                var iataCs = await CallsignToIataAsync(client, ac.Callsign, ct);
                if (iataCs is not null) hits = flights.Where(f => f.FlightNumber == iataCs).ToList();
            }
            if (hits.Count == 0 && !ac.LowOrGround) continue; // не наш літак і не біля аеропорту

            aircraftByReg.TryGetValue(ac.Reg, out var row);
            var needEnrich = row is null || now - row.CheckedAtUtc > TimeSpan.FromDays(7);
            AdsbDbInfo? info = null;
            if (needEnrich && budget > 0) { budget--; info = await EnrichAsync(client, ac.Hex, ct); }

            if (row is null)
            {
                row = new AircraftDB { Registration = ac.Reg, SourceKey = info is null ? SourceCatalog.AdsbLol : SourceCatalog.AdsbDb, CheckedAtUtc = now };
                db.Aircraft.Add(row);
                aircraftByReg[ac.Reg] = row;
            }
            row.IcaoTypeCode = info?.IcaoType ?? ac.Type ?? row.IcaoTypeCode;
            if (info is not null)
            {
                row.Manufacturer = info.Manufacturer ?? row.Manufacturer;
                row.Model = info.Type ?? row.Model;
                row.OwnerName = info.Owner ?? row.OwnerName;
                if (info.OperatorIcao != null && airlineByIcao.TryGetValue(info.OperatorIcao, out var aid)) row.OperatorAirlineId = aid;
                row.SourceKey = SourceCatalog.AdsbDb;
                row.CheckedAtUtc = now;
            }
            else if (row.Id == 0) row.CheckedAtUtc = now;
            upserted++;

            if (hits.Count > 0)
            {
                await db.SaveChangesAsync(ct); // гарантуємо Id літака
                foreach (var f in hits)
                    foreach (var ob in latestObs.Where(x => x.FlightId == f.Id))
                    {
                        ob.AircraftId = row.Id;
                        ob.ReportedAircraftTypeCode = ac.Type ?? row.IcaoTypeCode;
                    }
                matched++;
            }
        }
        await db.SaveChangesAsync(ct);
        log.LogInformation("[aircraft] у зоні {N} літаків, збережено/оновлено {U}, прив'язано до рейсів {M}", seen.Count, upserted, matched);
    }

    static IEnumerable<Ac> ParseAdsb(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("ac", out var arr) || arr.ValueKind != JsonValueKind.Array) yield break;
        var list = new List<Ac>();
        foreach (var e in arr.EnumerateArray())
        {
            string? S(string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()?.Trim() : null;
            var hex = S("hex"); var reg = S("r");
            if (hex is null || reg is null) continue;
            var low = false;
            if (e.TryGetProperty("alt_baro", out var alt))
                low = alt.ValueKind == JsonValueKind.String || (alt.ValueKind == JsonValueKind.Number && alt.GetDouble() < 8000);
            list.Add(new Ac(hex, S("flight") ?? "", reg, S("t"), low));
        }
        foreach (var a in list) yield return a;
    }

    static string? ToFlightNumber(string callsign, Dictionary<string, string> icaoToIata)
    {
        var m = IcaoCs().Match(callsign);
        if (!m.Success) return null;
        return icaoToIata.TryGetValue(m.Groups["a"].Value, out var iata) ? iata + m.Groups["n"].Value.TrimStart('0') : null;
    }

    static bool LooksLikeGa(string cs) => !Regex.IsMatch(cs, @"^[A-Z]{3}\d");

    async Task<string?> CallsignToIataAsync(HttpClient c, string callsign, CancellationToken ct)
    {
        if (_callsignCache.TryGetValue(callsign, out var hit) && DateTimeOffset.UtcNow - hit.At < TimeSpan.FromHours(6)) return hit.Iata;
        string? iata = null;
        try
        {
            using var resp = await c.GetAsync($"{opt.Value.AdsbDbBase.TrimEnd('/')}/v0/callsign/{Uri.EscapeDataString(callsign)}", ct);
            if (resp.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
                if (doc.RootElement.TryGetProperty("response", out var r) && r.ValueKind == JsonValueKind.Object &&
                    r.TryGetProperty("flightroute", out var fr) && fr.ValueKind == JsonValueKind.Object &&
                    fr.TryGetProperty("callsign_iata", out var ci) && ci.ValueKind == JsonValueKind.String)
                    iata = ci.GetString();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { log.LogDebug(ex, "adsbdb callsign {C}", callsign); }
        _callsignCache[callsign] = (iata, DateTimeOffset.UtcNow);
        return iata;
    }

    sealed record AdsbDbInfo(string? Type, string? IcaoType, string? Manufacturer, string? Owner, string? OperatorIcao);

    async Task<AdsbDbInfo?> EnrichAsync(HttpClient c, string hex, CancellationToken ct)
    {
        try
        {
            using var resp = await c.GetAsync($"{opt.Value.AdsbDbBase.TrimEnd('/')}/v0/aircraft/{hex}", ct);
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            if (!doc.RootElement.TryGetProperty("response", out var r) || r.ValueKind != JsonValueKind.Object ||
                !r.TryGetProperty("aircraft", out var a) || a.ValueKind != JsonValueKind.Object) return null;
            string? S(string n) => a.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            return new AdsbDbInfo(S("type"), S("icao_type"), S("manufacturer"), S("registered_owner"), S("registered_owner_operator_flag_code"));
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { log.LogDebug(ex, "adsbdb aircraft {H}", hex); return null; }
    }

    [GeneratedRegex(@"^(?<a>[A-Z]{3})(?<n>\d{1,4})[A-Z]?$")]
    private static partial Regex IcaoCs();
}
