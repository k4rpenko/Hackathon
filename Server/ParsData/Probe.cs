using Core.Enums;
using Microsoft.Extensions.Options;
using ParsData.Boards;
using ParsData.Infrastructure;

namespace ParsData;

/// <summary>
/// Швидка перевірка парсерів БЕЗ бази даних (запустіть перед демо — сайти можуть змінити розмітку):
///   dotnet run -- probe avionio BTS dep
///   dotnet run -- probe avionio KSC arr
///   dotnet run -- probe bts dep
///   dotnet run -- probe iata "LONDON-STANSTED"
/// </summary>
public static class Probe
{
    public static async Task RunAsync(IServiceProvider sp, string[] a)
    {
        var what = a.Length > 1 ? a[1] : "";
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        IReadOnlyList<BoardRow> rows;

        switch (what)
        {
            case "avionio":
                var ap = AirportCatalog.All.First(x => x.Iata.Equals(a.ElementAtOrDefault(2) ?? "BTS", StringComparison.OrdinalIgnoreCase));
                var st = (a.ElementAtOrDefault(3) ?? "dep").StartsWith("arr") ? PassengerStage.Arrival : PassengerStage.Departure;
                rows = await sp.GetRequiredService<AvionioBoard>().FetchAsync(ap, st, cts.Token);
                break;
            case "bts":
                var st2 = (a.ElementAtOrDefault(2) ?? "dep").StartsWith("arr") ? PassengerStage.Arrival : PassengerStage.Departure;
                rows = await sp.GetRequiredService<BtsBoard>().FetchAsync(st2, cts.Token);
                break;
            case "iata":
                var refs = sp.GetRequiredService<ReferenceData>();
                await refs.EnsureAsync(cts.Token);
                Console.WriteLine($"{a.ElementAtOrDefault(2)} -> {refs.ResolveIata(a.ElementAtOrDefault(2) ?? "") ?? "(не знайдено)"}");
                return;
            default:
                Console.WriteLine("Використання: probe avionio <BTS|KSC> <dep|arr> | probe bts <dep|arr> | probe iata <назва>");
                return;
        }

        Console.WriteLine($"Розпізнано рядків: {rows.Count}");
        foreach (var r in rows.Take(20))
            Console.WriteLine($"{r.Airport} {r.Stage,-9} {r.FlightNumber,-7} {r.Carrier,-18} {r.OtherIata ?? "???"} {r.OtherName,-18} " +
                              $"sched(UTC)={r.ScheduledUtc:MM-dd HH:mm} status={r.Status} raw='{r.RawStatus}' est={r.EstimatedUtc:HH:mm} act={r.ActualUtc:HH:mm}");
        if (rows.Count == 0) Console.WriteLine("⚠ 0 рядків: сайт, найімовірніше, змінив розмітку або віддав заглушку — перегляньте HTML.");
    }
}
