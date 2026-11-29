using Core.Enums;
using Microsoft.Extensions.Options;
using ParsData.Boards;
using ParsData.Infrastructure;

namespace ParsData.Parsers;

/// <summary>
/// Таблиці Flights + FlightObservations. Раз на хвилину тягне:
///  • Avionio (BTS+KSC, приліт+виліт) — IATA напрямку, статуси;
///  • офіційне табло bts.aero (BTS) — друге незалежне джерело для "рушія довіри" (порівняння/конфлікти).
/// Кожне джерело в окремому try/catch: якщо одне впало — дані з нього просто старішають
/// (RefreshAfterUtc мине) і UI покаже жовтий/червоний бейдж замість вигаданого значення.
/// </summary>
public sealed class FlightsParser(
    AvionioBoard avionio, BtsBoard bts, KscBoard ksc, FlightWriter writer,
    IOptions<ParserOptions> opt, ILogger<FlightsParser> log) : IParser
{
    public string Name => "flights";
    public int Order => 1;
    public TimeSpan Interval => TimeSpan.FromSeconds(opt.Value.Intervals.FlightsSeconds);

    public async Task RunAsync(CancellationToken ct)
    {
        var jobs = new List<(string Label, bool Authority, Task<IReadOnlyList<BoardRow>> Task)>();
        foreach (var ap in AirportCatalog.All)
            foreach (var st in new[] { PassengerStage.Departure, PassengerStage.Arrival })
                jobs.Add(($"avionio {ap.Iata} {st}", false, avionio.FetchAsync(ap, st, ct)));
        jobs.Add(("bts.aero Departure", true, bts.FetchAsync(PassengerStage.Departure, ct)));
        jobs.Add(("bts.aero Arrival", true, bts.FetchAsync(PassengerStage.Arrival, ct)));
        foreach (var stage in new[] { PassengerStage.Departure, PassengerStage.Arrival })
        {
            jobs.Add(($"airportkosice.live {stage}", true, ksc.FetchLiveAsync(stage, ct)));
            jobs.Add(($"airportkosice.schedule {stage}", false, ksc.FetchScheduleAsync(stage, ct)));
        }

        foreach (var j in jobs) // завантаження йшло паралельно, запис — послідовно (без гонок за ключі)
        {
            try
            {
                var rows = await j.Task;
                var s = await writer.WriteAsync(rows, j.Authority, ct);
                log.LogInformation("[flights] {Src}: рядків {N}, нових рейсів {F}, нових спостережень {O}, без змін {R}",
                    j.Label, rows.Count, s.NewFlights, s.NewObservations, s.Refreshed);
                if (rows.Count == 0)
                    log.LogWarning("[flights] {Src}: 0 рядків — перевірте розмітку: dotnet run -- probe ...", j.Label);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                log.LogWarning(ex, "[flights] {Src} недоступне — дані з нього старіють (бейдж у UI)", j.Label);
            }
        }
    }
}
