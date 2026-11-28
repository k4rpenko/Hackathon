using Core.Entities;
using Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ParsData.Db;
using ParsData.Infrastructure;

namespace ParsData.Boards;

public readonly record struct WriteStats(int NewFlights, int NewObservations, int Refreshed);

/// <summary>
/// Пише Flights (розклад) і FlightObservations (стан від конкретного джерела).
/// Спостереження додається ЛИШЕ коли щось змінилось; якщо ні — оновлюємо RetrievedAt/RefreshAfter
/// (так таблиця не роздувається, а "свіжість" джерела залишається точною).
/// </summary>
public sealed class FlightWriter(IDbContextFactory<ParsDbContext> dbf, IOptions<ParserOptions> opt, ILogger<FlightWriter> log)
{
    public async Task<WriteStats> WriteAsync(IReadOnlyList<BoardRow> rows, bool isScheduleAuthority, CancellationToken ct)
    {
        if (rows.Count == 0) return default;
        await using var db = await dbf.CreateDbContextAsync(ct);
        var now = DateTimeOffset.UtcNow;
        var today = Tz.TodayLocal;
        var refreshAfter = now + TimeSpan.FromSeconds(Math.Max(60, opt.Value.Intervals.FlightsSeconds) * 2);
        var sourceKey = rows[0].SourceKey;

        // 0) авіакомпанії, яких ще немає в довіднику (Avionio/BTS знають назву перевізника)
        var airlines = await db.Airlines.ToListAsync(ct);
        var missing = rows
            .Select(r => (Iata: r.FlightNumber[..2], r.Carrier))
            .Distinct()
            .Where(x => !airlines.Any(a => a.IataCode == x.Iata))
            .GroupBy(x => x.Iata)
            .Select(g => g.First());
        foreach (var m in missing)
            db.Airlines.Add(new AirlineDB { Name = m.Carrier, IataCode = m.Iata, SourceKey = sourceKey, CheckedOn = today });
        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
            airlines = await db.Airlines.ToListAsync(ct);
        }

        // 1) рейси
        var minDate = rows.Min(r => r.ServiceDateLocal);
        var maxDate = rows.Max(r => r.ServiceDateLocal);
        var codes = rows.Select(r => r.Airport).Distinct().ToList();
        var existing = await db.Flights
            .Where(f => codes.Contains(f.AirportCode) && f.ServiceDateLocal >= minDate && f.ServiceDateLocal <= maxDate)
            .ToListAsync(ct);
        var byKey = existing.GroupBy(f => FKey(f.AirportCode, f.Stage, f.FlightNumber, f.ServiceDateLocal))
                            .ToDictionary(g => g.Key, g => g.First());

        var newFlights = 0;
        var pairs = new List<(BoardRow Row, FlightDB Flight)>();
        foreach (var r in rows)
        {
            var key = FKey(r.Airport, r.Stage, r.FlightNumber, r.ServiceDateLocal);
            if (!byKey.TryGetValue(key, out var f))
            {
                if (r.OtherIata is null)
                {
                    log.LogDebug("Пропущено {F}: невідомий IATA для '{N}'", r.FlightNumber, r.OtherName);
                    continue;
                }
                f = new FlightDB
                {
                    FlightNumber = r.FlightNumber,
                    OperatingCarrier = r.Carrier,
                    OperatingAirlineId = ResolveAirline(airlines, r),
                    AirportCode = r.Airport,
                    Stage = r.Stage,
                    OtherAirportIataCode = r.OtherIata,
                    ServiceDateLocal = r.ServiceDateLocal,
                    ScheduledAtUtc = r.ScheduledUtc,
                    ScheduleSourceKey = r.SourceKey,
                    ScheduleCheckedAtUtc = now
                };
                db.Flights.Add(f);
                byKey[key] = f;
                newFlights++;
            }
            else if (f.ScheduledAtUtc == r.ScheduledUtc)
            {
                f.ScheduleCheckedAtUtc = now; // розклад підтверджено ще раз
            }
            else if (isScheduleAuthority)
            {
                f.ScheduledAtUtc = r.ScheduledUtc;
                f.ScheduleSourceKey = r.SourceKey;
                f.ScheduleCheckedAtUtc = now;
            }
            pairs.Add((r, f));
        }

        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex)
        {
            // гонка двох джерел за один і той самий новий рейс — наступний цикл це виправить
            log.LogWarning(ex, "Конфлікт вставки рейсів, повтор у наступному циклі");
            return default;
        }

        // 2) спостереження
        var ids = pairs.Select(p => p.Flight.Id).Distinct().ToList();
        var latest = (await db.FlightObservations
                .Where(o => ids.Contains(o.FlightId) && o.SourceKey == sourceKey)
                .ToListAsync(ct))
            .GroupBy(o => o.FlightId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(o => o.Id).First());

        int newObs = 0, refreshed = 0;
        foreach (var (r, f) in pairs)
        {
            if (latest.TryGetValue(f.Id, out var o) && Same(o, r))
            {
                o.RetrievedAtUtc = now;
                o.RefreshAfterUtc = refreshAfter;
                refreshed++;
                continue;
            }
            db.FlightObservations.Add(new FlightObservationDB
            {
                FlightId = f.Id,
                SourceKey = r.SourceKey,
                Status = r.Status,
                RawStatus = r.RawStatus,
                Gate = r.Gate,
                ScheduledAtUtc = r.ScheduledUtc,
                EstimatedAtUtc = r.EstimatedUtc,
                ActualAtUtc = r.ActualUtc,
                SourceUpdatedAtUtc = null, // джерела не віддають власну мітку оновлення
                RetrievedAtUtc = now,
                RefreshAfterUtc = refreshAfter,
                AircraftId = latest.TryGetValue(f.Id, out var prev) ? prev.AircraftId : null,
                ReportedAircraftTypeCode = prev?.ReportedAircraftTypeCode
            });
            newObs++;
        }
        await db.SaveChangesAsync(ct);
        return new WriteStats(newFlights, newObs, refreshed);
    }

    static bool Same(FlightObservationDB o, BoardRow r) =>
        o.Status == r.Status && o.RawStatus == r.RawStatus && o.Gate == r.Gate &&
        o.ScheduledAtUtc == r.ScheduledUtc && o.EstimatedAtUtc == r.EstimatedUtc && o.ActualAtUtc == r.ActualUtc;

    static string FKey(AirportCode a, PassengerStage s, string no, DateOnly d) => $"{(int)a}|{(int)s}|{no}|{d:yyyyMMdd}";

    static long? ResolveAirline(List<AirlineDB> airlines, BoardRow r)
    {
        var iata = r.FlightNumber[..2];
        var cands = airlines.Where(a => a.IataCode == iata).ToList();
        if (cands.Count == 0) return null;
        var name = Text.Fold(r.Carrier);
        var best = cands.FirstOrDefault(a => { var n = Text.Fold(a.Name); return n.Contains(name) || name.Contains(n); }) ?? cands[0];
        return best.Id;
    }
}
