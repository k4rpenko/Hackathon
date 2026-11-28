using System.Text.Json;
using Core.Entities;
using Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ParsData.Db;
using ParsData.Infrastructure;

namespace ParsData.Parsers;

/// <summary>
/// Динамічні факти в AirportFacts: фактична погода (METAR) для LZIB і LZKZ з NOAA Aviation Weather Center.
/// Опитуємо щохвилини; METAR виходить ~раз на 30 хв, тому реальний час спостереження лежить у ValueJson.observedAtUtc
/// (ReviewAfter має гранулярність "дата" — свіжість на рівні хвилин рахуйте з observedAtUtc).
/// </summary>
public sealed class WeatherParser(
    IDbContextFactory<ParsDbContext> dbf, IHttpClientFactory http, IOptions<ParserOptions> opt, ILogger<WeatherParser> log) : IParser
{
    public string Name => "weather-metar";
    public int Order => 1;
    public TimeSpan Interval => TimeSpan.FromSeconds(opt.Value.Intervals.WeatherSeconds);

    public async Task RunAsync(CancellationToken ct)
    {
        var ids = string.Join(",", AirportCatalog.All.Select(a => a.Icao));
        var text = await http.CreateClient("default").GetStringAsync($"{opt.Value.MetarUrl}?ids={ids}&format=json", ct);
        if (string.IsNullOrWhiteSpace(text)) { log.LogWarning("[weather] порожня відповідь AWC"); return; }

        using var doc = JsonDocument.Parse(text);
        var today = Tz.TodayLocal;
        await using var db = await dbf.CreateDbContextAsync(ct);
        var existing = await db.AirportFacts.Where(f => f.Key.Contains(".weather.metar")).ToDictionaryAsync(f => f.Key, ct);

        foreach (var el in doc.RootElement.EnumerateArray())
        {
            var icao = el.TryGetProperty("icaoId", out var i) ? i.GetString() : null;
            var ap = AirportCatalog.All.FirstOrDefault(a => a.Icao == icao);
            if (ap is null) continue;

            object? G(string n) => el.TryGetProperty(n, out var v) && v.ValueKind != JsonValueKind.Null ? v.Clone() : null;
            DateTimeOffset? observed = el.TryGetProperty("obsTime", out var o) && o.TryGetInt64(out var ep)
                ? DateTimeOffset.FromUnixTimeSeconds(ep) : null;

            var json = Json.Serialize(new
            {
                title = "Current weather (METAR)",
                icao,
                rawMetar = G("rawOb"),
                observedAtUtc = observed,
                temperatureC = G("temp"),
                dewpointC = G("dewp"),
                windDirDeg = G("wdir"),
                windSpeedKt = G("wspd"),
                gustKt = G("wgst"),
                visibility = G("visib"),
                altimeterHpa = G("altim"),
                flightCategory = G("fltCat")
            });

            foreach (var (stage, suffix) in new[] { (PassengerStage.Departure, "dep"), (PassengerStage.Arrival, "arr") })
                FactStore.Upsert(db, existing, $"{ap.Slug}.weather.metar.{suffix}", ap.Code, stage, SourceCatalog.Metar, json,
                    verified: true, reviewDays: 0, today, today);
        }
        await db.SaveChangesAsync(ct);
    }
}
