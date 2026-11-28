using System.Diagnostics;

namespace ParsData.Infrastructure;

/// <summary>Запускає кожен парсер у своєму циклі зі своїм інтервалом. Помилка одного не ламає інших.</summary>
public sealed class ParserRunner(IEnumerable<IParser> parsers, ILogger<ParserRunner> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var all = parsers.OrderBy(p => p.Order).ToList();

        // 1) довідники — послідовно, щоб FK-подібні зв'язки (airlines, sources) існували до рейсів
        foreach (var p in all.Where(p => p.Order == 0))
            await RunOnce(p, ct);

        // 2) решта — паралельно, кожен у своєму таймері
        await Task.WhenAll(all.Select(p => Loop(p, skipFirst: p.Order == 0, ct)));
    }

    async Task Loop(IParser p, bool skipFirst, CancellationToken ct)
    {
        try
        {
            if (!skipFirst) await RunOnce(p, ct);
            using var timer = new PeriodicTimer(p.Interval);
            while (await timer.WaitForNextTickAsync(ct))
                await RunOnce(p, ct);
        }
        catch (OperationCanceledException) { /* shutdown */ }
    }

    async Task RunOnce(IParser p, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            await p.RunAsync(ct);
            log.LogInformation("[{Parser}] ok за {Ms} мс", p.Name, sw.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            log.LogError(ex, "[{Parser}] помилка (наступна спроба за розкладом)", p.Name);
        }
    }
}
