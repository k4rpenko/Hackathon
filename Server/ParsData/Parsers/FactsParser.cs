using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ParsData.Db;
using ParsData.Infrastructure;

namespace ParsData.Parsers;

/// <summary>Таблиця AirportFacts (статичні факти з офіційних сторінок + перевірка, що джерело досі живе).</summary>
public sealed class FactsParser(
    IDbContextFactory<ParsDbContext> dbf, IHttpClientFactory http, IOptions<ParserOptions> opt, ILogger<FactsParser> log) : IParser
{
    public string Name => "facts";
    public int Order => 1;
    public TimeSpan Interval => TimeSpan.FromSeconds(opt.Value.Intervals.FactsSeconds);

    static readonly DateOnly SeedDate = new(2026, 11, 28); // коли факти були звірені вручну з сайтами

    public async Task RunAsync(CancellationToken ct)
    {
        var today = Tz.TodayLocal;
        var client = http.CreateClient("default");
        var alive = new Dictionary<string, bool>();

        await using var db = await dbf.CreateDbContextAsync(ct);
        var existing = await db.AirportFacts.ToDictionaryAsync(f => f.Key, ct);

        foreach (var seed in FactCatalog.All)
        {
            var url = SourceCatalog.ByKey[seed.SourceKey].Url;
            if (!alive.TryGetValue(url, out var ok))
            {
                ok = await IsAliveAsync(client, url, ct);
                alive[url] = ok;
                if (!ok) log.LogWarning("[facts] джерело {Url} не відповідає — відповідні факти не оновлюють CheckedOn", url);
            }
            var json = Json.Serialize(seed.Value);
            foreach (var (key, stage) in seed.Expand())
                FactStore.Upsert(db, existing, key, seed.Airport, stage, seed.SourceKey, json, ok, seed.ReviewDays, today, SeedDate);
        }
        await db.SaveChangesAsync(ct);
    }

    static async Task<bool> IsAliveAsync(HttpClient c, string url, CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await c.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { return false; }
    }
}
